using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using Actions = AnoMech.Scenarios.Dsr.DsrActions;

namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard;

// DSR P2 from Sanctity of the Ward to the second eight towers: Ser Zephirin's four Sacred Severs on
// the one and two swords while both paladins' Shining Blades leave Brightspheres around the arena,
// under Thordan's gaze and the eye's; then the meteors: a Hiemal Storm on each pair between Heavens'
// Stake's fires, eight towers, seven Holy Comets from each marked player, and eight more towers
// through Faith Unmoving's knockback.
public sealed class DsrP2SanctityOfTheWardScenario : IScenario
{
    public string Name => "Sanctity of the Ward";
    public IPhase Phase => DsrZone.P2;
    // UNVERIFIED: counted from the phase's start.
    public float BgmSecondsAtStart => 94.5f;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP2SanctityOfTheWardTwAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP2SanctityOfTheWardSettingsWindow settingsWindow = new();

    private const float KnightRingRadius = 8f;
    private const float ZephirinRadius = 15f;
    public const float ThordanRadius = 25f;
    public const float EyeRadius = 40f;
    private const float StakeRadius = 12f;
    private const float CometReach = 5f;
    private const float PuddleReach = 7f;
    // UNVERIFIED: a leap to the near side is at most 15y or so, one across the arena 30y and more.
    private const float SeverSafeFrom = 20f;

    private SimWorld world = null!;
    private DsrP2SanctityOfTheWardState state = null!;
    private readonly List<(Vector3 Spot, ushort StatusId)> puddles = new();
    private readonly List<Vector3> comets = new();
    private readonly HashSet<SimCharacter> beingKnockedBack = new();
    private SimEnemy? thordan, hermenost, grinnaux, noudenet, janlenoux, adelphel, charibert, zephirin, haumeric;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP2SanctityOfTheWardState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        puddles.Clear();
        comets.Clear();
        beingKnockedBack.Clear();
        thordan = null;
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP2SanctityOfTheWardState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, () => world.Map.DirectorUpdate(DirectorCheckpoint, 0x0, 0x2F));
        world.Events.Add(0.00f, SpawnKnights);
        if (!state.MeteorsOnly) RunSwords();
        RunMeteors(state.MeteorsStartAt);
    }

    private void RunSwords()
    {
        world.Events.Add(0.00f, SpawnThordan);
        world.Events.Add(0.84f, KnightsAppear);
        world.Events.Add(2.00f, () => thordan?.Cast(ActionId.SanctityOfTheWard, animationLock: 2.1f));
        world.Events.Add(9.08f, () => thordan?.SetTargetable(false));
        world.Events.Add(9.12f, () => Warp([thordan, .. Knights()], ActionTimelineId.WarpStart));
        world.Events.Add(10.25f, LandForTheSwords);
        world.Events.Add(10.31f, () => world.Map.AddEffect(MapEffect.EyeOpens, (byte)state.Eye.Index()));
        world.Events.Add(10.41f, () => Arrive(adelphel, janlenoux, zephirin));
        world.Events.Add(11.48f, () => Living(state.OneSword)?.AttachLockonVfx(LockonId.OneSword));
        world.Events.Add(11.48f, () => Living(state.TwoSwords)?.AttachLockonVfx(LockonId.TwoSwords));
        world.Events.Add(12.59f, () => Warp([thordan], ActionTimelineId.WarpEnd));
        world.Events.Add(14.64f, () => thordan?.Cast(ActionId.DragonsGaze, animationLock: 2.1f));
        world.Events.Add(19.59f, () => SacredSever(state.OneSword));
        world.Events.Add(19.67f, () => Charge(0, 0f, [0.38f, 0.83f, 0.83f], [2.36f, 2.68f, 3.03f]));
        world.Events.Add(19.72f, () => world.Map.AddEffect(MapEffect.EyeGlares, (byte)state.Eye.Index()));
        world.Events.Add(19.76f, Gazes);
        world.Events.Add(20.66f, () => world.Map.AddEffect(MapEffect.EyeCloses, (byte)state.Eye.Index()));
        world.Events.Add(21.23f, () => Charge(1, 1f / 3f, [0.42f, 0.88f, 0.88f], [2.41f, 2.73f, 3.08f]));
        world.Events.Add(21.36f, () => SacredSever(state.TwoSwords));
        world.Events.Add(22.79f, () => Charge(2, 1f / 3f, [0.51f, 0.51f, 0.89f], [2.42f, 2.73f, 3.09f]));
        world.Events.Add(23.15f, () => SacredSever(state.OneSword));
        world.Events.Add(24.36f, () => Array.ForEach([adelphel, janlenoux], Leave));
        world.Events.Add(24.94f, () => SacredSever(state.TwoSwords));
        world.Events.Add(25.74f, () => Warp([thordan], ActionTimelineId.WarpStart));
        world.Events.Add(26.50f, () => Leave(zephirin));
    }

    private void RunMeteors(float start)
    {
        world.Events.Add(start + 0.60f, LandForTheMeteors);
        world.Events.Add(start + 0.70f, () => Arrive(charibert, hermenost, haumeric, noudenet));
        world.Events.Add(start + 4.94f, MarkMeteors);
        world.Events.Add(start + 4.98f, () => hermenost?.Cast(ActionId.FirstSanctityConviction, animationLock: 2.1f));
        world.Events.Add(start + 4.98f, FirstTowers);
        world.Events.Add(start + 5.03f, () => noudenet?.Cast(ActionId.HolyComet, animationLock: 2.1f));
        world.Events.Add(start + 5.07f, () => charibert?.Cast(ActionId.HeavensStake, animationLock: 2.1f));
        world.Events.Add(start + 5.07f, HeavensStake);
        world.Events.Add(start + 5.12f, () => haumeric?.Cast(ActionId.HiemalStorm, animationLock: 2.1f));
        world.Events.Add(start + 12.61f, LeaveHeavensStakeFires);
        world.Events.Add(start + 12.70f, HiemalStorm);
        world.Events.Add(start + 14.13f, () => Leave(charibert));
        world.Events.Add(start + 14.13f, () => Arrive(grinnaux));
        world.Events.Add(start + 14.22f, () => Leave(haumeric));
        foreach (var drop in new[] { 17.33f, 18.76f, 20.19f, 21.61f, 23.03f, 24.46f, 25.89f })
            world.Events.Add(start + drop, DropHolyComets);
        world.Events.Add(start + 19.08f, () => Leave(noudenet));
        world.Events.Add(start + 19.35f, () => hermenost?.Cast(ActionId.SecondSanctityConviction, animationLock: 2.1f));
        world.Events.Add(start + 19.35f, SecondTowers);
        world.Events.Add(start + 23.36f, () => grinnaux?.Cast(Actions.FaithUnmovingP2));
        world.Events.Add(start + 27.06f, () => beingKnockedBack.UnionWith(world.Party.ActiveMembers().Where(m => !EnemyActionContext.IsKnockbackImmune(m))));
        world.Events.Add(start + 28.60f, beingKnockedBack.Clear);
        world.Events.Add(start + 29.52f, () => Leave(grinnaux));
        world.Events.Add(start + 33.57f, () => Leave(hermenost));
    }

    public void RunInstanceEvents(SimWorld instanceWorld) => instanceWorld.Party.LimitBreak.Set(2f);

    public void OnActionResolved(ActionResolved resolved)
    {
        Towers.ResolveTower(world, resolved, ActionId.FirstSanctityTower, Actions.EternalConviction, minSoakers: 1);
        Towers.ResolveTower(world, resolved, ActionId.SecondSanctityTower, Actions.EternalConviction, minSoakers: 1);
        LeaveIceWhereHiemalStormLanded(resolved);
    }

    public void Tick(float delta, float elapsed) => HurtWhoeverStandsInAPuddle();

    private void SpawnThordan()
        => thordan = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KingThordanP2,
            NameId: BNpcNameId.KingThordan,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, 0f),
            Appearance: Appearance.KingThordanP2));

    private void SpawnKnights()
    {
        hermenost = SpawnHidden(BNpcBaseId.SerHermenost, BNpcNameId.SerHermenost, 0, Appearance.SerHermenost, Direction.N);
        grinnaux = SpawnHidden(BNpcBaseId.SerGrinnaux, BNpcNameId.SerGrinnaux, LayoutId.SerGrinnaux, Appearance.SerGrinnaux, Direction.NE);
        noudenet = SpawnHidden(BNpcBaseId.SerNoudenet, BNpcNameId.SerNoudenet, LayoutId.SerNoudenet, Appearance.SerNoudenet, Direction.E);
        janlenoux = SpawnHidden(BNpcBaseId.SerJanlenoux, BNpcNameId.SerJanlenoux, 0, Appearance.SerJanlenoux, Direction.SE);
        adelphel = SpawnHidden(BNpcBaseId.SerAdelphel, BNpcNameId.SerAdelphel, 0, Appearance.SerAdelphel, Direction.S);
        charibert = SpawnHidden(BNpcBaseId.SerCharibert, BNpcNameId.SerCharibert, LayoutId.SerCharibert, Appearance.SerCharibert, Direction.SW);
        zephirin = SpawnHidden(BNpcBaseId.SerZephirin, BNpcNameId.SerZephirin, LayoutId.SerZephirin, Appearance.SerZephirin, Direction.W);
        haumeric = SpawnHidden(BNpcBaseId.SerHaumeric, BNpcNameId.SerHaumeric, 0, Appearance.SerHaumeric, Direction.NW);
    }

    private SimEnemy? SpawnHidden(uint bnpcBaseId, uint nameId, uint layoutId, NpcAppearance appearance, Direction point)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: bnpcBaseId,
            NameId: nameId,
            Level: Level,
            EnemyList: EnemyListMode.Manual,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: FacingTheCentre(point, KnightRingRadius),
            LayoutId: layoutId,
            Appearance: appearance));

    private static Placement FacingTheCentre(Direction point, float radius) => point.Apply(new Placement(new Vector3(0f, 0f, -radius), 0f));

    private SimEnemy?[] Knights() => [hermenost, grinnaux, noudenet, janlenoux, adelphel, charibert, zephirin, haumeric];

    private void KnightsAppear()
    {
        foreach (var knight in Knights()) knight?.PlayActionTimeline(TimelineId.KnightAppears);
    }

    private static void Warp(SimEnemy?[] actors, ushort timeline)
    {
        foreach (var actor in actors) actor?.PlayActionTimeline(timeline);
    }

    private static void Arrive(params SimEnemy?[] knights)
    {
        Warp(knights, ActionTimelineId.WarpEnd);
        foreach (var knight in knights) knight?.SetVisibleInEnemyList(true);
    }

    private static void Leave(SimEnemy? knight)
    {
        knight?.SetVisibleInEnemyList(false);
        knight?.PlayActionTimeline(TimelineId.KnightLeaves);
    }

    private SimCharacter? Living(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive() ? member : null;

    private void LandForTheSwords()
    {
        thordan?.TeleportTo(FacingTheCentre(state.Thordan, ThordanRadius));
        zephirin?.TeleportTo(FacingTheCentre(state.Zephirin, ZephirinRadius));
        adelphel?.TeleportTo(new Placement(state.ChargePath(adelphel: true)[0], 0f));
        janlenoux?.TeleportTo(new Placement(state.ChargePath(adelphel: false)[0], MathF.PI));
    }

    private void SacredSever(PartyRole marked)
    {
        if (Living(marked) is not { } target || zephirin is not { } knight) return;
        var leap = Vector3.Distance(knight.Position, target.Position);
        knight.TeleportTo(new Placement(target.Position with { Y = 0f }, knight.Rotation));
        knight.Cast(leap < SeverSafeFrom ? Actions.SacredSeverTooClose : Actions.SacredSever, target);
    }

    // Three Brightspheres from `firstOrb` of the way to the end, each appearing and bursting so long
    // after the charge.
    private void Charge(int leg, float firstOrb, float[] appear, float[] burst)
    {
        foreach (var (knight, path) in new[] { (adelphel, state.ChargePath(adelphel: true)), (janlenoux, state.ChargePath(adelphel: false)) })
        {
            var (from, to) = (path[leg], path[leg + 1]);
            var landing = new Placement(from, 0f).Face(to) with { Position = to };
            knight?.SetPosition(new Placement(from, landing.Rotation));
            knight?.Cast(Actions.ShiningBlade, to);
            world.Events.Add(0.35f, () => knight?.TeleportTo(landing));
            for (var i = 0; i < 3; i++)
            {
                var spot = Vector3.Lerp(from, to, firstOrb + (1f - firstOrb) * i / 2f);
                var burstsAfterAppearing = burst[i] - appear[i];
                world.Events.Add(appear[i], () => DropBrightsphere(spot, burstsAfterAppearing));
            }
        }
    }

    private void DropBrightsphere(Vector3 spot, float burstsAfter)
    {
        if (world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.Brightsphere,
                NameId: BNpcNameId.Brightsphere,
                Level: Level,
                EnemyList: EnemyListMode.Never,
                Placement: new Placement(spot, 0f))) is not { } orb) return;
        world.Events.Add(burstsAfter - 1f, () => orb.Cast(Actions.BrightFlare));
        world.Events.Add(burstsAfter + 1.2f, orb.Despawn);
    }

    private void Gazes()
    {
        thordan?.CastFromHelper(Actions.DragonsGazeHit);
        thordan?.CastFromHelper(Actions.DragonsGlory, at: state.Eye.Apply(new Placement(new Vector3(0f, 6.5f, -EyeRadius), 0f)));
    }

    private void LandForTheMeteors()
    {
        charibert?.TeleportTo(FacingTheCentre(Direction.N, 6f));
        noudenet?.TeleportTo(FacingTheCentre(Direction.E, 6f));
        hermenost?.TeleportTo(FacingTheCentre(Direction.S, 6f));
        haumeric?.TeleportTo(FacingTheCentre(Direction.W, 6f));
        grinnaux?.TeleportTo(new Placement(Vector3.Zero, 0f));
    }

    private void MarkMeteors()
    {
        foreach (var role in state.Meteors)
        {
            Living(role)?.AttachLockonVfx(LockonId.Meteor);
            Living(role)?.AddStatus(StatusId.Prey, 23f);
        }
    }

    private void FirstTowers()
    {
        foreach (var hour in state.OuterTowers)
            CastTower(Actions.FirstSanctityTower, Compass.AtBearing(hour * MathF.PI / 6f, DsrP2SanctityOfTheWardState.OuterTowerRadius));
        foreach (var point in state.InnerTowers)
            CastTower(Actions.FirstSanctityTower, point.Apply(new Vector3(0f, 0f, -DsrP2SanctityOfTheWardState.InnerTowerRadius)));
    }

    private void SecondTowers()
    {
        foreach (var point in Direction.All)
            CastTower(Actions.SecondSanctityTower, point.Apply(new Vector3(0f, 0f, -DsrP2SanctityOfTheWardState.OuterTowerRadius)));
    }

    private void CastTower(EnemyAction action, Vector3 spot) => hermenost?.CastFromHelper(action, spot, at: new Placement(spot, 0f));

    private static IEnumerable<Vector3> StakeSpots() => Direction.Intercardinal.Select(point => point.Apply(new Vector3(0f, 0f, -StakeRadius)));

    private void HeavensStake()
    {
        foreach (var spot in StakeSpots()) charibert?.CastFromHelper(Actions.HeavensStakeCircle, spot, at: new Placement(spot, 0f));
        charibert?.CastFromHelper(Actions.HeavensStakeDonut, at: new Placement(Vector3.Zero, 0f));
    }

    private void LeaveHeavensStakeFires()
    {
        foreach (var spot in StakeSpots()) SpawnPuddle(EObjId.HeavensStakeFire, spot, StatusId.Burns, 2.62f, 16.56f);
    }

    private void HiemalStorm()
    {
        foreach (var role in Enum.GetValues<PartyRole>().Where(role => DsrP2SanctityOfTheWardState.IsSupport(role) != state.HiemalStormOnDps))
            if (Living(role) is { } target)
                haumeric?.CastFromHelper(Actions.HiemalStormHit, target);
    }

    private void LeaveIceWhereHiemalStormLanded(ActionResolved resolved)
    {
        if (resolved.Action.ActionId != ActionId.HiemalStormHit) return;
        var spot = resolved.Origin.Position;
        world.Events.Add(0.36f, () => SpawnPuddle(EObjId.HiemalStormIce, spot, StatusId.Frostbite, 2.55f, 16.21f));
    }

    private void SpawnPuddle(uint eobjId, Vector3 spot, ushort statusId, float hurtsAfter, float fadesAfter)
    {
        if (world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = eobjId,
                Placement = new Placement(spot, 0f),
                EventId = DirectorEventId,
                TargetableStatus = 5,
            }) is not { } puddle) return;
        world.Events.Add(hurtsAfter, () =>
        {
            puddles.Add((spot, statusId));
            puddle.EObjSetState(1, 0);
        });
        world.Events.Add(fadesAfter, () =>
        {
            puddles.Remove((spot, statusId));
            puddle.EObjSetState(0, 0);
            world.Events.Add(0.6f, puddle.Despawn);
        });
    }

    // Faith Unmoving throws players across the fires unharmed.
    private void HurtWhoeverStandsInAPuddle()
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive() && !beingKnockedBack.Contains(m)).ToList())
            if (puddles.Where(p => Vector3.Distance(p.Spot, member.Position) <= PuddleReach).Select(p => (ushort?)p.StatusId).FirstOrDefault() is { } statusId)
            {
                member.AddStatus(statusId, 60f);
                member.DieOfStatus(statusId, Loc.T("stood in the fire or ice Heavens' Stake and Hiemal Storm left behind"));
            }
    }

    private void DropHolyComets()
    {
        foreach (var role in state.Meteors)
        {
            if (Living(role) is not { } marked) continue;
            var spot = marked.Position with { Y = 0f };
            var tooClose = comets.Any(other => Vector3.Distance(other, spot) < CometReach);
            comets.Add(spot);
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: BNpcBaseId.HolyComet,
                    NameId: BNpcNameId.HolyComet,
                    Level: Level,
                    EnemyList: EnemyListMode.Never,
                    Placement: new Placement(spot, 0f))) is not { } comet) continue;
            world.Events.Add(1.04f, () => comet.Cast(Actions.HolyCometHit));
            if (tooClose) world.Events.Add(3.1f, () => comet.Cast(Actions.HolyImpact));
        }
    }
}
