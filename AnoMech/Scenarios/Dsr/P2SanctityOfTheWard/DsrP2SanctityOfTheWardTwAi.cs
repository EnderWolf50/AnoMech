using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard;

public sealed class DsrP2SanctityOfTheWardTwAi : IScenarioAi<DsrP2SanctityOfTheWardState>
{
    public string Name => "Tuufless: MT H1 M1 R1 with sword 1 across Zephirin, the rest with sword 2 on Zephirin's side; meteors N/S run clockwise, inner tower clockwise of your ice";
    public string Group => "TW";

    private const float Degrees = MathF.PI / 180f;
    private const float WallRadius = 20.1f;
    private const float PairRadius = 10.5f;
    private const float KnockbackStartRadiusTowardIce = 2.5f;
    private const float KnockbackStartRadiusTowardFire = 3.9f;
    private const float InnerTowerSpotRadius = 4f;
    private const float TowardTheCentreLine = 5f * Degrees;
    private const float WidestCometSpacing = 24f * Degrees;
    private const float RoomBeforeTheOtherMeteorsFirstComet = 17f * Degrees;
    private static readonly float[] CometDrops = [17.33f, 18.76f, 20.19f, 21.61f, 23.03f, 24.46f, 25.89f];

    private static readonly IReadOnlyDictionary<PartyRole, int> HomeCardinal = new Dictionary<PartyRole, int>
    {
        [PartyRole.MainTank] = Compass.N, [PartyRole.PhysRangedDps] = Compass.N,
        [PartyRole.OffTank] = Compass.S, [PartyRole.CasterDps] = Compass.S,
        [PartyRole.RegenHealer] = Compass.W, [PartyRole.MeleeDpsA] = Compass.W,
        [PartyRole.ShieldHealer] = Compass.E, [PartyRole.MeleeDpsB] = Compass.E,
    };

    private DsrP2SanctityOfTheWardState state = null!;
    private SimWorld world = null!;
    private IReadOnlyDictionary<PartyRole, int> cardinals = HomeCardinal;
    private IReadOnlyDictionary<PartyRole, int> outerTowers = new Dictionary<PartyRole, int>();

    public void Run(DsrP2SanctityOfTheWardState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        cardinals = CardinalsWithMeteorsNorthAndSouth();
        outerTowers = OuterTowers();
        var ai = new AiManager(world);
        if (!state.MeteorsOnly) RunSwords(ai);
        RunMeteors(ai, state.MeteorsStartAt);
    }

    private void RunSwords(AiManager ai)
    {
        ai.Move(0.5f, () => ByRole(AroundThordan));
        ai.Move(10.9f, () => ByRole(role => SwordGroupSpot(IsBaseGroupOne(role), FirstStop)), jitter: 0.1f);
        ai.Move(12.2f, () => ByRole(role => SwordGroupSpot(IsGroupOne(role), FirstStop)), jitter: 0.1f);
        world.Events.Add(19.2f, FaceAwayFromBothGazes);
        ai.Move(GroupsFaceTheFirstBurst ? 22.8f : 24.1f, () => ByRole(role => SwordGroupSpot(IsGroupOne(role), SecondStop)), jitter: 0.1f);
    }

    private void RunMeteors(AiManager ai, float start)
    {
        ai.Move(start + 1.3f, () => ByRole(role => PairSpot(role, HomeCardinal)));
        ai.Move(start + 5.4f, () => ByRole(role => PairSpot(role, cardinals)));
        ai.Move(start + 12.85f, () => ByRole(FirstTowerSpot), jitter: 0.1f);
        ai.Move(start + 14.0f, () => ByRole(FirstTowerSpot), jitter: 0.1f);
        for (var comet = 1; comet < CometDrops.Length; comet++)
        {
            var next = comet;
            ai.Move(start + CometDrops[comet - 1] + 0.05f, () => ByRole(role => IsMeteor(role) ? CometSpot(role, next) : null), jitter: 0f);
        }
        ai.Move(start + 17.2f, () => ByRole(role => IsInside(role) ? KnockbackSpot(role) : null));
        for (var step = 0; step < 6; step++)
        {
            ai.Move(start + 17.2f + 0.7f * step, () => ByRole(role => IsInside(role) || IsMeteor(role) ? null : AlongTheWallToTheSecondTower(role)), jitter: 0f);
            ai.Move(start + 25.95f + 0.7f * step, () => ByRole(role => IsMeteor(role) ? AlongTheWallToTheSecondTower(role) : null), jitter: 0f);
        }
        ai.Kbi(start + 24.2f, outerTowers.Keys.ToList());
    }

    private static Vector3? AroundThordan(PartyRole role) =>
        role == PartyRole.MainTank ? new Vector3(0f, 0f, 5f) : Compass.AtBearing(((int)role - 4) * 15f * Degrees, 5f);

    private static PartyRole RolePartner(PartyRole role) => (PartyRole)((int)role ^ 1);

    private static bool IsBaseGroupOne(PartyRole role) =>
        role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;

    private bool IsGroupOne(PartyRole role)
    {
        if (role == state.OneSword || RolePartner(role) == state.TwoSwords) return true;
        if (role == state.TwoSwords || RolePartner(role) == state.OneSword) return false;
        return IsBaseGroupOne(role);
    }

    private bool GroupsFaceTheFirstBurst => (state.Zephirin.Index() is Compass.SE or Compass.NW) == state.Clockwise;

    private float FirstStop => GroupsFaceTheFirstBurst ? 15f : 12f;

    private const float SecondStop = 33f;

    private Vector3? SwordGroupSpot(bool groupOne, float degreesFromZephirinsLine)
    {
        var line = groupOne ? state.Zephirin.Flip() : state.Zephirin;
        return Compass.AtBearing(line.RadiansFromNorth + degreesFromZephirinsLine * Degrees * (state.Clockwise ? 1f : -1f), WallRadius);
    }

    private void FaceAwayFromBothGazes()
    {
        var gazes = new[]
        {
            state.Thordan.Apply(new Vector3(0f, 0f, -DsrP2SanctityOfTheWardScenario.ThordanRadius)),
            state.Eye.Apply(new Vector3(0f, 0f, -DsrP2SanctityOfTheWardScenario.EyeRadius)),
        };
        foreach (var bot in world.Party.ActiveMembers().Where(world.Party.IsBotDriven).ToList())
        {
            bot.StopMoving();
            var facing = Enumerable.Range(0, 72).Select(step => step * MathF.PI / 36f)
                .MaxBy(angle => gazes.Min(gaze => AngleFrom(bot.Position, angle, gaze)));
            bot.Face(bot.Position + new Vector3(MathF.Sin(facing), 0f, MathF.Cos(facing)));
        }
    }

    private static float AngleFrom(Vector3 from, float facing, Vector3 target) =>
        MathF.Abs(ShortestTurn(facing, MathF.Atan2(target.X - from.X, target.Z - from.Z)));

    private static float ShortestTurn(float from, float to) => MathF.IEEERemainder(to - from, 2f * MathF.PI);

    private bool IsMeteor(PartyRole role) => state.Meteors.Contains(role);

    private bool IsMeteorRole(PartyRole role) =>
        DsrP2SanctityOfTheWardState.IsSupport(role) == DsrP2SanctityOfTheWardState.IsSupport(state.Meteors[0]);

    private IReadOnlyDictionary<PartyRole, int> CardinalsWithMeteorsNorthAndSouth()
    {
        var at = HomeCardinal.ToDictionary(e => e.Key, e => e.Value);
        var misplaced = state.Meteors.Where(role => at[role] is Compass.E or Compass.W).ToList();
        var placed = state.Meteors.Except(misplaced).ToList();
        foreach (var role in misplaced)
        {
            var to = placed.Count > 0 ? at[placed[0]] == Compass.N ? Compass.S : Compass.N
                : at[role] == Compass.W ? Compass.N : Compass.S;
            var displaced = at.Keys.Single(other => at[other] == to && IsMeteorRole(other));
            (at[role], at[displaced]) = (to, at[role]);
        }
        return at;
    }

    private Vector3? PairSpot(PartyRole role, IReadOnlyDictionary<PartyRole, int> at) =>
        Compass.Point(at[role], PairRadius);

    private static readonly int[] CentreThenCounterclockwiseThenClockwise = [0, -1, 1];

    private List<int> OuterTowersOf(int cardinal) => CentreThenCounterclockwiseThenClockwise
        .Select(offset => (cardinal / 2 * 3 + offset + 12) % 12).Where(state.OuterTowers.Contains).ToList();

    private static bool AreCursed(int north, int south) => (north, south) is (1, 5) or (11, 7);

    private IReadOnlyDictionary<PartyRole, int> OuterTowers()
    {
        var (north, south) = OuterTowersOf(Compass.N)
            .SelectMany(n => OuterTowersOf(Compass.S).Select(s => (North: n, South: s)))
            .OrderBy(pair => AreCursed(pair.North, pair.South) ? 1 : 0).First();
        var towers = new Dictionary<PartyRole, int>();
        foreach (var quarter in cardinals.GroupBy(e => e.Value, e => e.Key))
        {
            var outside = OuterTowersOf(quarter.Key);
            var first = quarter.Key switch { Compass.N => north, Compass.S => south, _ => outside[0] };
            towers[quarter.Single(IsMeteorRole)] = first;
            foreach (var second in outside.Where(hour => hour != first)) towers[quarter.Single(role => !IsMeteorRole(role))] = second;
        }
        return towers;
    }

    private bool IsInside(PartyRole role) => !outerTowers.ContainsKey(role);

    private Vector3? FirstTowerSpot(PartyRole role) => IsInside(role)
        ? InnerTowerOf(role).Apply(new Vector3(0f, 0f, -InnerTowerSpotRadius))
        : Compass.AtBearing(OuterTowerBearing(role), WallRadius);

    private float OuterTowerBearing(PartyRole role)
    {
        var hour = outerTowers[role];
        if (!IsMeteor(role)) return hour * 30f * Degrees;
        return hour * 30f * Degrees + hour switch { 1 or 7 => -TowardTheCentreLine, 5 or 11 => TowardTheCentreLine, _ => 0f };
    }

    private Direction InnerTowerOf(PartyRole role)
    {
        if (InnerTowerClockwiseOf(role) is { } own) return own;
        var flexing = cardinals.Keys.Where(other => IsInside(other) && InnerTowerClockwiseOf(other) is null).Order().ToList();
        var taken = cardinals.Keys.Where(IsInside).Select(InnerTowerClockwiseOf).OfType<Direction>().Select(tower => tower.Index()).ToList();
        var left = state.InnerTowers.Where(tower => !taken.Contains(tower.Index())).OrderBy(tower => tower.Index()).ToList();
        var closest = new[] { left, Enumerable.Reverse(left).ToList() }.MinBy(order => flexing.Zip(order).Sum(pair => DistanceTo(pair.First, pair.Second)))!;
        return closest[flexing.IndexOf(role)];
    }

    private float DistanceTo(PartyRole role, Direction innerTower) => world.Party.Get(role) is { } member
        ? Vector3.Distance(member.Position, innerTower.Apply(new Vector3(0f, 0f, -InnerTowerSpotRadius)))
        : 0f;

    private Direction? InnerTowerClockwiseOf(PartyRole role) =>
        state.InnerTowers.FirstOrDefault(tower => tower.Index() == cardinals[role] + 1);

    private float SecondTowerBearing(PartyRole role)
    {
        if (IsMeteor(role)) return Compass.Bearing(cardinals[role]) + MathF.PI;
        return Compass.Bearing(cardinals[role] + (IsMeteorRole(role) ? 0 : 1));
    }

    private Vector3? KnockbackSpot(PartyRole role) =>
        Compass.AtBearing(SecondTowerBearing(role), IsMeteorRole(role) ? KnockbackStartRadiusTowardIce : KnockbackStartRadiusTowardFire);

    private Vector3? CometSpot(PartyRole role, int comet)
    {
        var from = OuterTowerBearing(role);
        var other = OuterTowerBearing(state.Meteors.Single(meteor => meteor != role));
        var room = (other - from + 4f * MathF.PI) % (2f * MathF.PI) - RoomBeforeTheOtherMeteorsFirstComet;
        return Compass.AtBearing(from + comet * MathF.Min(WidestCometSpacing, room / (CometDrops.Length - 1)), WallRadius);
    }

    private Vector3? AlongTheWallToTheSecondTower(PartyRole role)
    {
        if (world.Party.Get(role) is not { } member) return null;
        var bearing = Compass.BearingOf(member.Position);
        var turn = ShortestTurn(bearing, SecondTowerBearing(role));
        return Compass.AtBearing(bearing + Math.Clamp(turn, -18f * Degrees, 18f * Degrees), WallRadius);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
