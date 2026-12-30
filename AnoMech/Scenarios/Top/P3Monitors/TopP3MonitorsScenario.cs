using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P3Monitors;

// From the end of Hello World to P3's kill. The enrage starts and is cut short, as in a kill.
public sealed class TopP3MonitorsScenario : IScenario
{
    private static readonly Placement Centre = new(Vector3.Zero, MathF.PI);

    public string Name => "Monitors";
    public IPhase Phase => TopZone.P3;
    public float BgmSecondsAtStart => 139.2f;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly TopP3MonitorsSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP3MonitorsAi(), new TopP3MonitorsTwFixedAi(), new TopP3MonitorsTwMirrorAi()];

    private SimWorld world = null!;
    private TopP3MonitorsState state = null!;
    private SimEnemy? omega;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new TopP3MonitorsState(world.Rng, world.Party, settingsWindow.Overrides);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP3MonitorsState>)AiStrats[idx]).Run(state, world);

        Run_Omega();
        Run_Monitors();
    }

    private void Run_Omega()
    {
        var mainTank = world.Party.Get(PartyRole.MainTank);
        world.Events.Add(0.1f, () => omega = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.OmegaFinal, NameId: BNpcNameId.OmegaFinal, Level: Level, Targetable: true, Placement: Centre)));
        world.Events.Add(1.80f, () => omega?.SetTarget(mainTank, follow: false));
        world.Events.Add(1.80f, () => omega?.KeepFacing(mainTank));
        world.Events.Add(2.04f, () => AutoAttack(mainTank));
        world.Events.Add(5.06f, () => AutoAttack(mainTank));
        world.Events.Add(8.09f, () => AutoAttack(mainTank));
        world.Events.Add(8.71f, () => omega?.Cast(ActionId.P4Teleport, Vector3.Zero, animationLock: 1.1f));
        world.Events.Add(10.00f, () => omega?.KeepFacing(null));
        world.Events.Add(10.00f, () => omega?.SetPosition(Centre));
        world.Events.Add(10.00f, () => omega?.Cast(state.OmegaSide == MonitorSide.Left ? ActionId.FinalOmegaMonitorLeft : ActionId.FinalOmegaMonitorRight, animationLock: 3.1f));
        world.Events.Add(20.07f, () => omega?.Follow(mainTank));
        world.Events.Add(24.07f, () => AutoAttack(mainTank));
        world.Events.Add(25.90f, () => omega?.Follow());
        world.Events.Add(26.10f, () => omega?.Cast(ActionId.IonEfflux));
        world.Events.Add(32.66f, () => omega?.CancelCast(CastCancelReason.Cancelled));
        world.Events.Add(32.66f, () => omega?.SetTargetable(false));
        world.Events.Add(32.66f, () => omega?.BattleTalk(BattleTalkId.CriticalDamageDetected, 5000));
        world.Events.Add(32.75f, () => omega?.Cast(ActionId.P3End, animationLock: 7.1f));
        world.Events.Add(33.55f, () => omega?.SetModelState(0x04));
        world.Events.Add(34.67f, () => world.Map.AddEffect(packetFlags: 0x00020001U, index: 0x14));
    }

    private void Run_Monitors()
    {
        world.Events.Add(9.91f, () => ForEachMonitor((member, side) => member.AddStatus(StatusOf(side))));
        world.Events.Add(19.98f, () => ForEachMonitor((member, side) => member.RemoveStatus(StatusOf(side))));
        world.Events.Add(20.07f, FireMonitors);
    }

    private void AutoAttack(SimCharacter? target)
        => omega?.Cast(ActionId.AutoAttackP3, target, animationLock: 0.1f, animationVariation: (byte)world.Rng.NextInt(3));

    // Omega's monitor takes everyone on its side, a player's two of those on its side; either tops up
    // to two from the other side.
    private void FireMonitors()
    {
        if (omega is null) return;
        var onOmegasSide = world.Party.ActiveMembers().Count(member => state.OmegaSide == MonitorSide.Left ? member.Position.X < 0f : member.Position.X > 0f);
        var targets = world.Party.Find.OnSideN(world.Rng, Centre, SideSign(state.OmegaSide), count: Math.Max(2, onOmegasSide)).ToList();
        ForEachMonitor((member, side) => targets.AddRange(world.Party.Find.OnSideN(world.Rng, member.Placement(), SideSign(side), count: 2, exclude: member)));
        foreach (var target in targets)
            omega.CastFromHelper(Actions.OversampledWaveCannon, target, at: new Placement(target.Position, 0f));
    }

    private void ForEachMonitor(Action<SimCharacter, MonitorSide> action)
    {
        foreach (var (role, side) in state.Monitors)
            if (world.Party.Get(role) is { } member && member.IsAlive())
                action(member, side);
    }

    private static ushort StatusOf(MonitorSide side) => side == MonitorSide.Left ? StatusId.PlayerMonitorLeft : StatusId.PlayerMonitorRight;

    // As CharacterFind.OnSideN takes it.
    private static int SideSign(MonitorSide side) => side == MonitorSide.Left ? 1 : -1;
}
