using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P1Pantokrator;

public sealed class TopP1PantokratorScenario : IScenario
{
    public string Name => "Pantokrator";
    public IPhase Phase => TopZone.P1;

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly TopP1PantokratorSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats { get; } = [new TopP1PantokratorTwAi()];

    private const float DebuffsOut = 10f;

    private static readonly ushort[] InLineStatuses = [StatusId.FirstInLine, StatusId.SecondInLine, StatusId.ThirdInLine, StatusId.FourthInLine];

    private TopP1PantokratorState state = null!;
    private SimWorld world = null!;
    private SimEnemy? beetle;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new TopP1PantokratorState(world.Rng, world.Party, settingsWindow.Overrides);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP1PantokratorState>)AiStrats[idx]).Run(state, world);

        RunBeetle();
        RunFlames();
        RunBallisticImpacts();
        for (var round = 1; round <= 4; round++) RunMissilesAndStacks(round);
        RunWaveCannons();
        RunDiffuseWaveCannons();
    }

    public void OnActionResolved(ActionResolved resolved) => FailOnAvoidableHit(resolved);

    private void RunBeetle()
    {
        world.Events.Add(0.1f, () => beetle = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.OmegaBeetle, NameId: BNpcNameId.OmegaBeetle, Level: Level, Targetable: true, Placement: new Placement(Vector3.Zero, MathF.PI))));
        world.Events.Add(0.1f, () => beetle?.SetTarget(world.Party.Get(PartyRole.MainTank), follow: false));
        world.Events.Add(5f, () => beetle?.Cast(ActionId.Pantokrator, animationLock: 2.1f));
        // UNVERIFIED: when the line comes and how long it stays.
        world.Events.Add(5.1f, () => beetle?.BattleTalk(BattleTalkId.Pantokrator, 6000));
        world.Events.Add(10.46f, () => beetle?.SetModelState(5));
        world.Events.Add(10.46f, () => beetle?.SetAnimationState(0, 1));
    }

    private void RunFlames()
    {
        for (var i = 0; i < 14; i++)
        {
            var wave = i;
            world.Events.Add(12.1f + 2f * wave, () =>
            {
                var facing = MathF.PI - state.FlameBearing(wave) * MathF.PI / 180f;
                var flames = wave == 0 ? Actions.FirstFlameThrower : Actions.FlameThrower;
                beetle?.CastFromHelper(flames, at: new Placement(Vector3.Zero, facing));
                beetle?.CastFromHelper(flames, at: new Placement(Vector3.Zero, facing + MathF.PI));
            });
        }
    }

    private void RunBallisticImpacts()
    {
        for (var wave = 0; wave < 10; wave++)
            world.Events.Add(19.6f + 2f * wave, () =>
            {
                foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()))
                    beetle?.CastFromHelper(Actions.BallisticImpact, member.Position);
            });
    }

    private void RunMissilesAndStacks(int round)
    {
        var duration = 6f + 6f * round;
        world.Events.Add(DebuffsOut, () =>
        {
            foreach (var member in state.WithNumber(round).Select(world.Party.Get))
            {
                member?.AddStatus(InLineStatuses[round - 1]);
                member?.AddStatus(StatusId.GuidedMissileKyriosIncoming[round - 1], duration);
            }
            foreach (var member in state.StackTargets(round).Select(world.Party.Get))
                member?.AddStatus(StatusId.CondensedWaveCannonKyriosIncoming[round - 1], duration);
        });
        world.Events.Add(DebuffsOut + duration, () =>
        {
            FireAt(state.WithNumber(round), Actions.GuidedMissileKyrios);
            FireAt(state.StackTargets(round), Actions.CondensedWaveCannonKyrios);
            foreach (var role in state.WithNumber(round)) world.Party.Get(role)?.RemoveStatus(InLineStatuses[round - 1]);
        });
    }

    private void RunWaveCannons()
    {
        foreach (var (targets, marked) in state.WaveCannonTargets.Chunk(3).Zip([43.68f, 52.72f]))
        {
            world.Events.Add(marked, () =>
            {
                foreach (var role in targets) world.Party.Get(role)?.AttachLockonVfx(LockonId.WaveCannonKyrios);
            });
            world.Events.Add(marked + 5.11f, () => FireAt(targets, Actions.WaveCannonKyrios));
        }
    }

    private void RunDiffuseWaveCannons()
    {
        foreach (var time in new[] { 48.79f, 50.87f, 52.95f, 55.02f, 57.1f })
            world.Events.Add(time, () =>
            {
                var farthest = world.Party.ActiveMembers().Where(member => member.IsAlive())
                    .OrderByDescending(member => member.Position.LengthSquared()).Take(2).ToList();
                foreach (var target in farthest) beetle?.CastFromHelper(Actions.DiffuseWaveCannonKyrios, target);
            });
    }

    // UNVERIFIED: that nothing goes off on the dead.
    private void FireAt(IEnumerable<PartyRole> targets, EnemyAction action)
    {
        foreach (var target in targets.Select(world.Party.Get))
            if (target?.IsAlive() == true) beetle?.CastFromHelper(action, target);
    }

    // Survivable, but the Damage Down makes it a mistake.
    private void FailOnAvoidableHit(ActionResolved resolved)
    {
        if (resolved.Hits.Count == 0 || resolved.Action.ActionId is not (ActionId.FlameThrower or ActionId.FlameThrower_7B0D or ActionId.BallisticImpact)) return;
        var hit = string.Join(", ", resolved.Hits.OfType<ISimPartyMember>().Select(member => SettingsGrid.RoleLabel(member.Role)));
        world.Fail(Loc.F("{0} hit {1}", Natives.Data.ActionName(resolved.Action.ActionId), hit));
    }
}
