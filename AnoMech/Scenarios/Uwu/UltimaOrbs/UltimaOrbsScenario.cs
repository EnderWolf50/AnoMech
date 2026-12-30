using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.UltimaOrbs;

public sealed class UltimaOrbsScenario : IScenario
{
    public string Name => "Ultima and Aetheric Boom";
    public IPhase Phase => UwuZone.Ultima;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UltimaOrbsTwAi()];

    private const float OrbsAppear = 19.8f;
    private const float OrbTouchRadius = 1.5f;
    private const float OrbArming = 0.8f;
    private const float FusedHalfGap = 1f;
    private const float AutoAttackEvery = 3.02f;
    private const float LastAutoAttack = 33f;

    private SimWorld world = null!;
    private SimParty party = null!;
    private UwuUtils utils = null!;

    private SimEnemy? ultima;
    private readonly List<SimEnemy> unpoppedOrbs = [];

    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        var instanceUtils = new UwuUtils(instanceWorld);
        instanceWorld.Events.Add(1f, () =>
        {
            instanceUtils.UpdateArena(1);
            instanceUtils.UpdateArena(2);
            instanceUtils.UpdateArena(4);
        });
    }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        utils = new UwuUtils(world);
        unpoppedOrbs.Clear();
        var state = new UltimaOrbsState();

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UltimaOrbsState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, () => utils.SpawnArenaFloor());
        world.Events.Add(0f, SpawnUltima);
        world.Events.Add(0f, () => party.LimitBreak.Set(3f));
        world.Events.Add(2.46f, () => ultima?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(4.5f, () => ultima?.SetTargetable(true));
        world.Events.Add(4.5f, () => UltimaTargetsMainTank(follow: false));
        world.Events.Add(4.6f, () => ultima?.Cast(Actions.Ultima));
        world.Events.Add(15.8f, () => ultima?.Cast(Actions.AethericBoom));
        world.Events.Add(22f, () => UltimaTargetsMainTank(follow: true));
        AutoAttacks();

        foreach (var pair in state.OrbPairs)
            world.Events.Add(OrbsAppear, () => SpawnOrbs(pair));
    }

    // Surviving Ultima fills a bar, unless someone is down.
    public void OnActionResolved(ActionResolved resolved)
    {
        if (resolved.Action.ActionId == ActionId.Ultima && resolved.Killed.Count == 0 && party.AllMembers().All(m => m.IsAlive()))
            party.LimitBreak.Set(1f);
    }

    public void Tick(float delta, float elapsed)
    {
        foreach (var orb in unpoppedOrbs.ToList())
            if (party.Find.InsideCircle(orb.Position, OrbTouchRadius).Count > 0)
                PopOrb(orb);
    }

    private void UltimaTargetsMainTank(bool follow) => ultima?.SetTarget(party.Get(PartyRole.MainTank), follow);

    private void AutoAttacks()
    {
        byte variation = 0;
        for (var time = 10.9f; time < LastAutoAttack; time += AutoAttackEvery)
            world.Events.Add(time, () =>
            {
                if (ultima is not { AnimationLock: false }) return;
                ultima.Cast(Actions.UltimaAttack, party.Get(PartyRole.MainTank), animationVariation: variation);
                variation = (byte)((variation + 1) % 3);
            });
    }

    private void SpawnUltima()
        => ultima = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.UltimaWeapon,
            NameId: BNpcNameId.UltimaWeapon,
            LayoutId: BNpcLayoutId.UltimaWeapon,
            Level: UwuUtils.Level,
            Targetable: false,
            EnemyList: EnemyListMode.OnlyWhenVisible,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(Vector3.Zero, 0f),
            InitialModeAttributeFlags: 0x11,
            Statuses: UwuUtils.WokenAtSpawn(isUltima: true),
            AnimationState: UwuUtils.AwakenedAnimationState));

    // UNVERIFIED: the tether's id, and that an orb whose twin is gone goes off alone when they would have met.
    private void SpawnOrbs(UltimaOrbsState.OrbPair pair)
    {
        var midpoint = new Vector3(pair.Midpoint.X, 0f, pair.Midpoint.Y);
        var alongTheEdge = Vector3.Normalize(new Vector3(-midpoint.Z, 0f, midpoint.X));
        var orbs = new List<SimEnemy>();
        foreach (var side in new[] { alongTheEdge, -alongTheEdge })
        {
            if (SpawnOrb(midpoint + side * pair.HalfGap) is not { } orb) return;
            orb.MoveTo(midpoint + side * FusedHalfGap, (pair.HalfGap - FusedHalfGap) / pair.FusesAfter);
            orbs.Add(orb);
        }

        world.Events.Add(0.3f, () => world.Tether(orbs[0], orbs[1], TetherId.Aetheroplasm, pair.FusesAfter));
        world.Events.Add(OrbArming, () => unpoppedOrbs.AddRange(orbs));
        world.Events.Add(pair.FusesAfter, () =>
        {
            if (orbs.All(unpoppedOrbs.Contains)) Fuse(orbs);
            else orbs.ForEach(PopOrb);
        });
    }

    private SimEnemy? SpawnOrb(Vector3 position) =>
        world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Ultimaplasm,
            NameId: BNpcNameId.Ultimaplasm,
            Level: UwuUtils.Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.Visible,
            Placement: new Placement(position, 0f),
            DisplayFlags: 0x40008));

    private void PopOrb(SimEnemy orb)
    {
        if (!unpoppedOrbs.Remove(orb)) return;
        orb.StopMoving();
        orb.Cast(Actions.UltimaplasmBurst);
    }

    private void Fuse(List<SimEnemy> orbs)
    {
        foreach (var orb in orbs)
        {
            unpoppedOrbs.Remove(orb);
            orb.StopMoving();
        }
        orbs[0].Cast(Actions.FusionBurst);
        orbs[1].Despawn();
    }
}
