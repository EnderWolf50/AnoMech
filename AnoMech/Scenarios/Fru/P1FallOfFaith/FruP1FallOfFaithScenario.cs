using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P1FallOfFaith.FruP1FallOfFaithState;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P1FallOfFaith;

public sealed class FruP1FallOfFaithScenario : IScenario
{
    public string Name => "Fall of Faith";
    public IPhase Phase => FruZone.P1;

    public IReadOnlyList<IScenarioAi> AiStrats => [new FruP1FallOfFaithTwAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly FruP1FallOfFaithSettingsWindow settingsWindow = new();

    private const int FettersParam = 0xC8;

    // In tether order; the first is the boss itself.
    private static readonly Direction[] ImageSpots = [Direction.NW, Direction.N, Direction.NE];

    private SimWorld world = null!;
    private FruP1FallOfFaithState state = null!;
    private readonly SimEnemy?[] casters = new SimEnemy?[Tethers];
    private readonly SimTether?[] tethers = new SimTether?[Tethers];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new FruP1FallOfFaithState(world.Rng, world.Party, settingsWindow.Overrides);
        Array.Clear(casters);
        Array.Clear(tethers);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<FruP1FallOfFaithState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnActors);
        world.Events.Add(0.5f, () => casters[0]?.SetTarget(world.Party.Get(PartyRole.MainTank), follow: false));
        for (var i = 0; i < Tethers; i++)
        {
            var tether = i;
            if (tether > 0)
                world.Events.Add(ImageAppearsAt(tether), () => casters[tether]?.PlayActionTimeline(ActionTimelineId.WarpEnd));
            world.Events.Add(TetherAt(tether), () => TetherPlayer(tether));
            world.Events.Add(TetherCastAt(tether), () => casters[tether]?.Cast(state.Fire[tether] ? ActionId.FallOfFaithFire : ActionId.FallOfFaithLightning));
            world.Events.Add(FettersAt(tether), () => Fetter(tether));
            world.Events.Add(FettersAt(tether) + 0.52f, () => casters[tether]?.SetModelState(28));
            world.Events.Add(ChargeAt(tether), () => Charge(tether));
            world.Events.Add(HitAt(tether), () => Hit(tether));
            world.Events.Add(HitAt(tether) + 0.12f, () => casters[tether]?.SetModelState(0));
            if (!state.Fire[tether])
                world.Events.Add(LightningConesAt(tether), () => LightningCones(tether));
            if (tether > 0)
                world.Events.Add(HitAt(tether) + 1.72f, () => casters[tether]?.PlayActionTimeline(ActionTimelineId.WarpStart));
        }
    }

    private void SpawnActors()
    {
        casters[0] = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Fatebreaker,
            NameId: BNpcNameId.Fatebreaker,
            Level: Level,
            Targetable: true,
            EnemyList: EnemyListMode.Always,
            Placement: new Placement(Vector3.Zero, MathF.PI),
            LayoutId: LayoutId.Fatebreaker));
        for (var i = 0; i < ImageSpots.Length; i++)
            casters[i + 1] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.FatebreakersImage,
                NameId: BNpcNameId.FatebreakersImage,
                Level: Level,
                EnemyList: EnemyListMode.OnlyWhenVisible,
                Visibility: SpawnVisibility.HiddenUntilShown,
                Placement: new Placement(ImageSpots[i].Apply(new Vector3(0f, 0f, -Geometry.ArenaRadius)), 0f).Face(Vector3.Zero),
                LayoutId: LayoutId.FatebreakersImage));
    }

    // Null once the tethered player is down: the rest of that tether's mechanic never comes.
    private SimCharacter? Tethered(int tether)
        => state.Tethered.Get(tether) is { } member && member.IsAlive() ? member : null;

    private void TetherPlayer(int tether)
    {
        if (Tethered(tether) is not { } member) return;
        tethers[tether] = world.Tether(casters[tether], member, state.Fire[tether] ? TetherId.FallOfFaithFire : TetherId.FallOfFaithLightning);
        member.AddStatus(StatusId.Prey, 14f);
    }

    private void Fetter(int tether)
    {
        tethers[tether]?.Despawn();
        if (Tethered(tether) is not { } member) return;
        casters[tether]?.Cast(ActionId.FloatingFetters, member, animationLock: 2.1f);
        member.AddStatusParam(StatusId.FloatingFetters, FettersParam, FettersDuration);
    }

    private void Charge(int tether)
    {
        if (Tethered(tether) is { } member)
            casters[tether]?.Cast(state.Fire[tether] ? ActionId.SolemnChargeFire : ActionId.SolemnChargeLightning, member, animationLock: 3.1f);
    }

    private void Hit(int tether)
    {
        if (Tethered(tether) is not { } member) return;
        member.RemoveStatus(StatusId.Prey);
        if (!state.Fire[tether]) casters[tether]?.CastFromHelper(Actions.Sinsmite, member);
        else if (NearestTo(member, 1).FirstOrDefault() is { } nearest)
            // Aimed by facing: with a target, the client draws the cone from the target.
            casters[tether]?.CastFromHelper(Actions.Sinblaze, at: member.Placement().Face(nearest.Position));
    }

    private void LightningCones(int tether)
    {
        if (Tethered(tether) is not { } member) return;
        foreach (var target in NearestTo(member, 3))
            casters[tether]?.CastFromHelper(Actions.BowShock, target, at: member.Placement());
    }

    private List<SimCharacter> NearestTo(SimCharacter member, int count)
        => world.Party.ActiveMembers().Where(m => m != member)
            .OrderBy(m => m.Placement().DistanceSq(member)).Take(count).ToList();
}
