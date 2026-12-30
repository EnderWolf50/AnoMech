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

namespace AnoMech.Scenarios.Dsr.P2StrengthOfTheWard;

// DSR P2 from Strength of the Ward to Ancient Quaga: three knights' Spiral Thrusts leave one line
// safe while Lightning Storm spreads everyone, Heavy Impact's rings walk out from Guerrique over
// Ascalon's Mercy Concealed, then Thordan leaps to the wall: Dimensional Collapse's puddles, Skyward
// Leaps on three blue markers, the tanks taking two Holy Shield Bash tethers, Dragon's Rage on the
// rest, and six Conviction towers.
public sealed class DsrP2StrengthOfTheWardScenario : IScenario
{
    public string Name => "Strength of the Ward";
    public IPhase Phase => DsrZone.P2;
    // UNVERIFIED: counted from the phase's start.
    public float BgmSecondsAtStart => 26.7f;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP2StrengthOfTheWardTwAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP2StrengthOfTheWardSettingsWindow settingsWindow = new();

    private const float KnightRingRadius = 8f;
    public const float WallRadius = 23f;
    public const float GuerriqueRadius = 7f;
    public const float TowerRadius = 12f;
    private const float ChargeLandsShortBy = 5f;

    // As Thordan north.
    public static readonly IReadOnlyList<Direction> TowerBearings =
        [Direction.N, Direction.NE, Direction.E, Direction.S, Direction.W, Direction.NW];

    private SimWorld world = null!;
    private DsrP2StrengthOfTheWardState state = null!;
    private SimEnemy? thordan, paulecrain, ignasse, janlenoux, guerrique, grinnaux, hermenost, adelphel, vellguine;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP2StrengthOfTheWardState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP2StrengthOfTheWardState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, () => world.Map.DirectorUpdate(DirectorCheckpoint, 0x0, 0x25));
        world.Events.Add(0.00f, SpawnActors);
        world.Events.Add(0.89f, KnightsAppear);
        world.Events.Add(2.00f, () => thordan?.Cast(ActionId.StrengthOfTheWard, animationLock: 2.1f));
        world.Events.Add(9.03f, () => thordan?.SetTargetable(false));
        world.Events.Add(9.09f, () => Warp([thordan, .. Knights()], ActionTimelineId.WarpStart));
        world.Events.Add(10.25f, LandForSpiralThrust);
        world.Events.Add(10.33f, () => Warp([thordan, guerrique, .. DashKnights()], ActionTimelineId.WarpEnd));
        world.Events.Add(10.40f, () => ListInEnemyList([guerrique, .. DashKnights()], true));
        world.Events.Add(12.65f, () => guerrique?.Cast(ActionId.HeavyImpact, animationLock: 2.1f));
        world.Events.Add(12.65f, () => guerrique?.CastFromHelper(Actions.HeavyImpactHit));
        world.Events.Add(12.65f, () => thordan?.Cast(ActionId.LightningStorm, animationLock: 2.1f));
        world.Events.Add(12.65f, SpiralThrust);
        world.Events.Add(18.82f, LightningStorm);
        world.Events.Add(19.13f, DashKnightsReachTheFarWall);
        world.Events.Add(20.05f, () => Leave(guerrique));
        world.Events.Add(20.55f, () => HeavyImpactRing(0));
        world.Events.Add(20.64f, LandForSkywardLeap);
        world.Events.Add(20.71f, () => Warp([adelphel, janlenoux, grinnaux, hermenost], ActionTimelineId.WarpEnd));
        world.Events.Add(20.71f, () => ListInEnemyList([adelphel, janlenoux, grinnaux, hermenost], true));
        world.Events.Add(20.72f, () => thordan?.Cast(Actions.AscalonsMercyConcealed));
        world.Events.Add(22.10f, () => Warp(DashKnights(), ActionTimelineId.WarpStart));
        world.Events.Add(22.10f, () => ListInEnemyList(DashKnights(), false));
        world.Events.Add(22.41f, () => HeavyImpactRing(1));
        world.Events.Add(23.42f, AscalonsMercyConcealed);
        world.Events.Add(24.29f, () => HeavyImpactRing(2));
        world.Events.Add(25.66f, MarkSkywardLeaps);
        world.Events.Add(25.75f, () => grinnaux?.Cast(ActionId.DimensionalCollapse, animationLock: 2.1f));
        world.Events.Add(25.75f, DimensionalCollapse);
        world.Events.Add(25.85f, () => ThordanLeaps(state.Thordan.Apply(new Placement(new Vector3(0f, 0f, -WallRadius), 0f))));
        world.Events.Add(26.16f, () => HeavyImpactRing(3));
        world.Events.Add(27.50f, () => hermenost?.Cast(ActionId.Conviction, animationLock: 2.1f));
        world.Events.Add(27.50f, ConvictionTowers);
        world.Events.Add(29.06f, () => thordan?.Cast(ActionId.DragonsRage, animationLock: 2.1f));
        world.Events.Add(30.11f, TetherShieldBashes);
        world.Events.Add(34.67f, DashKnightsOntoTheBlueMarkers);
        world.Events.Add(34.78f, SkywardLeaps);
        world.Events.Add(35.11f, HolyShieldBash);
        world.Events.Add(35.16f, DragonsRage);
        world.Events.Add(36.81f, () => Leave(grinnaux));
        world.Events.Add(36.81f, () => Array.ForEach(DashKnights(), Leave));
        world.Events.Add(37.21f, () => HolyBladedance(knight => knight.Cast(ActionId.HolyBladedance, animationLock: 0.6f)));
        foreach (var hit in new[] { 38.16f, 38.62f, 39.07f, 39.51f, 39.97f, 40.41f })
            world.Events.Add(hit, () => HolyBladedance(knight => knight.CastFromHelper(Actions.HolyBladedanceHit, at: knight.Placement())));
        world.Events.Add(38.19f, () => ThordanLeaps(new Placement(Vector3.Zero, 0f)));
        world.Events.Add(40.11f, () => thordan?.SetTargetable(true));
        world.Events.Add(40.24f, () => thordan?.Cast(Actions.AncientQuaga));
        world.Events.Add(40.78f, () => Array.ForEach([hermenost, adelphel, janlenoux], Leave));
        world.Events.Add(40.78f, () => state.ShieldBashes.ForEach(bash => bash.Tether.Despawn()));
    }

    public void RunInstanceEvents(SimWorld instanceWorld) => instanceWorld.Party.LimitBreak.Set(2f);

    public void OnActionResolved(ActionResolved resolved)
        => Towers.ResolveTower(world, resolved, ActionId.ConvictionTower, Actions.EternalConviction, minSoakers: 1);

    public void Tick(float delta, float elapsed) => TankKeepsTheTetherItTook();

    private void SpawnActors()
    {
        thordan = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KingThordanP2,
            NameId: BNpcNameId.KingThordan,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, 0f),
            Appearance: Appearance.KingThordanP2));
        paulecrain = SpawnHidden(BNpcBaseId.SerPaulecrain, BNpcNameId.SerPaulecrain, LayoutId.SerPaulecrain, Appearance.SerPaulecrain, Direction.N);
        ignasse = SpawnHidden(BNpcBaseId.SerIgnasse, BNpcNameId.SerIgnasse, LayoutId.SerIgnasse, Appearance.SerIgnasse, Direction.NE);
        janlenoux = SpawnHidden(BNpcBaseId.SerJanlenoux, BNpcNameId.SerJanlenoux, 0, Appearance.SerJanlenoux, Direction.E);
        guerrique = SpawnHidden(BNpcBaseId.SerGuerrique, BNpcNameId.SerGuerrique, LayoutId.SerGuerrique, Appearance.SerGuerrique, Direction.SE);
        grinnaux = SpawnHidden(BNpcBaseId.SerGrinnaux, BNpcNameId.SerGrinnaux, LayoutId.SerGrinnaux, Appearance.SerGrinnaux, Direction.S);
        hermenost = SpawnHidden(BNpcBaseId.SerHermenost, BNpcNameId.SerHermenost, 0, Appearance.SerHermenost, Direction.SW);
        adelphel = SpawnHidden(BNpcBaseId.SerAdelphel, BNpcNameId.SerAdelphel, 0, Appearance.SerAdelphel, Direction.W);
        vellguine = SpawnHidden(BNpcBaseId.SerVellguine, BNpcNameId.SerVellguine, LayoutId.SerVellguine, Appearance.SerVellguine, Direction.NW);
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

    private SimEnemy?[] Knights() => [paulecrain, ignasse, janlenoux, guerrique, grinnaux, hermenost, adelphel, vellguine];

    // In the order of the state's Dashes and BlueMarked.
    private SimEnemy?[] DashKnights() => [vellguine, paulecrain, ignasse];

    private void KnightsAppear()
    {
        foreach (var knight in Knights()) knight?.PlayActionTimeline(TimelineId.KnightAppears);
    }

    private static void Warp(SimEnemy?[] actors, ushort timeline)
    {
        foreach (var actor in actors) actor?.PlayActionTimeline(timeline);
    }

    private static void ListInEnemyList(SimEnemy?[] actors, bool listed)
    {
        foreach (var actor in actors) actor?.SetVisibleInEnemyList(listed);
    }

    private static void Leave(SimEnemy? knight)
    {
        knight?.SetVisibleInEnemyList(false);
        knight?.PlayActionTimeline(TimelineId.KnightLeaves);
    }

    private void LandForSpiralThrust()
    {
        foreach (var (knight, from) in DashKnights().Zip(state.Dashes)) knight?.TeleportTo(FacingTheCentre(from, WallRadius));
        guerrique?.TeleportTo(FacingTheCentre(state.Guerrique, GuerriqueRadius));
    }

    private void SpiralThrust()
    {
        foreach (var knight in DashKnights()) knight?.Cast(Actions.SpiralThrust);
    }

    private void DashKnightsReachTheFarWall()
    {
        foreach (var (knight, from) in DashKnights().Zip(state.Dashes)) knight?.TeleportTo(from.Apply(new Placement(new Vector3(0f, 0f, WallRadius), 0f)));
    }

    private void HeavyImpactRing(int ring) => guerrique?.CastFromHelper(Actions.HeavyImpactRings[ring]);

    private IEnumerable<SimCharacter> Alive() => world.Party.ActiveMembers().Where(m => m.IsAlive());

    private SimCharacter? Living(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive() ? member : null;

    private void LightningStorm()
    {
        foreach (var member in Alive().ToList()) thordan?.CastFromHelper(Actions.LightningStormHit, member);
    }

    private void AscalonsMercyConcealed()
    {
        var at = Alive().Select(member => new Placement(Vector3.Zero, 0f).Face(member.Position)).ToList();
        world.Events.Add(0.38f, () =>
        {
            foreach (var cone in at) thordan?.CastFromHelper(Actions.AscalonsMercyConcealedHit, at: cone);
        });
    }

    // As Thordan north, before he leaps there.
    private void LandForSkywardLeap()
    {
        adelphel?.TeleportTo(FacingTheCentre(state.Thordan.RotateRad(MathF.PI * 2f / 3f), 10f));
        janlenoux?.TeleportTo(FacingTheCentre(state.Thordan.RotateRad(MathF.PI * 4f / 3f), 10f));
        grinnaux?.TeleportTo(FacingTheCentre(state.Thordan.Flip(), 15f));
        hermenost?.TeleportTo(FacingTheCentre(state.Thordan.Flip(), WallRadius));
    }

    private void ThordanLeaps(Placement to)
    {
        thordan?.Cast(ActionId.ThordanLeap, to.Position, animationLock: 1.1f);
        world.Events.Add(0.5f, () => thordan?.TeleportTo(to));
    }

    private void MarkSkywardLeaps()
    {
        foreach (var role in state.BlueMarked) Living(role)?.AttachLockonVfx(LockonId.SkywardLeapP2);
    }

    private void DimensionalCollapse()
    {
        foreach (var point in Direction.All)
        {
            var spot = state.Thordan.Apply(point.Apply(new Vector3(0f, 0f, point.Index() % 2 == 0 ? -9f : -18f)));
            grinnaux?.CastFromHelper(Actions.DimensionalCollapseHit, spot, at: new Placement(spot, 0f));
        }
    }

    private void ConvictionTowers()
    {
        foreach (var bearing in TowerBearings)
        {
            var spot = state.Thordan.Apply(bearing.Apply(new Vector3(0f, 0f, -TowerRadius)));
            hermenost?.CastFromHelper(Actions.ConvictionTower, spot, at: new Placement(spot, 0f));
        }
    }

    private void TetherShieldBashes()
    {
        foreach (var (knight, holder) in new[] { adelphel, janlenoux }.Zip(state.Tethered))
            if (knight is not null)
                state.ShieldBashes.Add(new ShieldBash(knight, world.Tether(knight, End.Passable(Living(holder)), TetherId.HolyShieldBash)));
    }

    // UNVERIFIED: that nobody can take it off them again; the tanks cross each other's.
    private void TankKeepsTheTetherItTook()
    {
        foreach (var bash in state.ShieldBashes)
        {
            if (bash.KeptBy is not null || bash.Holder is not { } role || !DsrP2StrengthOfTheWardState.IsTank(role)) continue;
            if (state.ShieldBashes.Any(other => other.KeptBy == role)) continue;
            var tank = bash.Tether.B;
            bash.Tether.Despawn();
            bash.Tether = world.Tether(bash.Knight, tank, TetherId.HolyShieldBash);
            bash.KeptBy = role;
        }
    }

    private void DashKnightsOntoTheBlueMarkers()
    {
        foreach (var (knight, role) in DashKnights().Zip(state.BlueMarked))
            if (Living(role) is { } marked)
                knight?.TeleportTo(new Placement(marked.Position with { Y = 0f }, 0f).Face(Vector3.Zero));
        ListInEnemyList(DashKnights(), true);
    }

    private void SkywardLeaps()
    {
        foreach (var (knight, role) in DashKnights().Zip(state.BlueMarked))
            if (Living(role) is { } marked)
                knight?.Cast(Actions.SkywardLeapP2, marked);
    }

    private void HolyShieldBash()
    {
        foreach (var bash in state.ShieldBashes)
        {
            if (bash.Tether.B is not { } holder) continue;
            var charge = bash.Knight.Placement().Face(holder.Position);
            bash.Knight.Cast(Actions.HolyShieldBash, holder);
            var landing = holder.Position - new Vector3(MathF.Sin(charge.Rotation), 0f, MathF.Cos(charge.Rotation)) * ChargeLandsShortBy;
            world.Events.Add(0.5f, () => bash.Knight.TeleportTo(charge with { Position = landing }));
        }
    }

    private void DragonsRage()
    {
        if (Living(state.DragonsRage) is { } target) thordan?.CastFromHelper(Actions.DragonsRageHit, target);
    }

    private void HolyBladedance(Action<SimEnemy> cast)
    {
        foreach (var bash in state.ShieldBashes)
            if (bash.Tether.B is { } holder && holder.IsAlive())
                cast(bash.Knight);
    }
}
