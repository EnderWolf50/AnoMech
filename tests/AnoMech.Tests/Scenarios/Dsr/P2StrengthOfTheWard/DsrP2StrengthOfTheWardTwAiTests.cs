using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P2StrengthOfTheWard;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Taiwan's Tuufless strat. The MT group takes the safe end from west to north-east, the ST group the
// other. With Thordan north: blue markers west, south and east, the other three north, and the tanks
// taking the tether of the knight across from where they end.
public class DsrP2StrengthOfTheWardTwAiTests
{
    private const float SpiralThrust = 18.3f;
    private const float MercyBait = 23.4f;
    private const float MercyHits = 25.0f;
    private const float SkywardLeap = 34.7f;
    private const float Towers = 38.1f;

    private static readonly PartyRole[] NotTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    private static readonly (float X, float Z)[] BlueSpots = [(-19.6f, 1.6f), (0f, 20.2f), (19.6f, 1.6f)];
    private static readonly (float X, float Z)[] BlueTowers = [(-12f, 0f), (0f, 12f), (12f, 0f)];
    private static readonly (float X, float Z)[] NorthTowers = [(-8.5f, -8.5f), (0f, -12f), (8.5f, -8.5f)];

    // Which compass point the MT group goes to on each line.
    [TestCase(0, 0)]
    [TestCase(1, 1)]
    [TestCase(2, 6)]
    [TestCase(3, 7)]
    public void EachGroupTakesItsEnd(int line, int mainTankEnd)
    {
        var at = Run(o => o.SafeLine = Direction.All[line], Direction.All[mainTankEnd]);
        Assert.Multiple(() =>
        {
            Expect(at[SpiralThrust], [MainTank, RegenHealer, PhysRangedDps, MeleeDpsA], (0f, -19.6f), (0f, -13.4f), (-5.7f, -18.8f), (5.7f, -18.8f));
            Expect(at[SpiralThrust], [OffTank, ShieldHealer, CasterDps, MeleeDpsB], (0f, 19.6f), (0f, 13.4f), (5.7f, 18.8f), (-5.7f, 18.8f));
            Expect(at[MercyBait], [MainTank, RegenHealer, PhysRangedDps, MeleeDpsA], (0f, -3f), (0f, -3f), (0f, -3f), (0f, -3f));
            Expect(at[MercyBait], [OffTank, ShieldHealer, CasterDps, MeleeDpsB], (0f, 3f), (0f, 3f), (0f, 3f), (0f, 3f));
            Expect(at[MercyHits], [MainTank, OffTank], (3f, 0f), (-3f, 0f));
        });
    }

    // Guerrique on every point against every line, whoever dashes from where.
    [Test]
    public void NobodyIsCaughtByTheRings([Range(0, 3)] int line, [Range(0, 7)] int guerrique)
        => Run(o =>
        {
            o.SafeLine = Direction.All[line];
            o.Guerrique = Direction.All[guerrique];
        }, Direction.N);

    [Test]
    public void SkywardLeapAndTowerSpots([Range(0, 7)] int thordan, [Values(1, 2, 3)] int seed)
    {
        PartyRole[] blue = [ShieldHealer, MeleeDpsA, CasterDps];
        PartyRole[] rest = [RegenHealer, MeleeDpsB, PhysRangedDps];
        var at = Run(o =>
        {
            o.Thordan = Direction.All[thordan];
            foreach (var role in blue) o.Marker[role] = StrengthMarker.Blue;
        }, Direction.All[thordan], seed);
        Assert.Multiple(() =>
        {
            Expect(at[SkywardLeap], [MainTank, OffTank], (4.8f, -18.9f), (-4.8f, -18.9f));
            Expect(at[SkywardLeap], rest, (0f, -19.8f), (0f, -19.8f), (0f, -19.8f));
            ExpectOneOnEach(at[SkywardLeap], blue, BlueSpots);
            ExpectOneOnEach(at[Towers], blue, BlueTowers);
            ExpectOneOnEach(at[Towers], rest, NorthTowers);
        });
    }

    // Nobody has a fixed spot among the three, so the bots take what the player leaves.
    [Test]
    public void BotsLeaveABlueMarkedPlayerTheSpotTheyWalkTo([Range(0, 2)] int spot, [Values(1, 2, 3)] int seed)
        => Run(o =>
        {
            o.Thordan = Direction.N;
            o.Marker[RegenHealer] = StrengthMarker.Blue;
        }, Direction.N, seed, RegenHealer, [At(26.5f, BlueSpots[spot]), At(35.4f, BlueTowers[spot])]);

    [Test]
    public void BotsLeaveAnUnmarkedPlayerTheTowerTheyStandIn([Range(0, 2)] int tower, [Values(1, 2, 3)] int seed)
        => Run(o =>
        {
            o.Thordan = Direction.N;
            o.Marker[RegenHealer] = StrengthMarker.None;
        }, Direction.N, seed, RegenHealer, [At(27.6f, NorthTowers[tower]), At(29.8f, (0f, -19.8f)), At(35.6f, NorthTowers[tower])]);

    // The off tank takes the west knight's tether where the main tank took the east one's.
    [Test]
    public void BotTankTakesTheTetherThePlayerLeaves([Values(1, 2, 3)] int seed)
    {
        var at = Run(o => o.Thordan = Direction.N, Direction.N, seed, MainTank,
            [At(29.0f, (8f, 3.1f)), At(31.2f, (-4.8f, -18.9f))]);
        Expect(at[SkywardLeap], [MainTank, OffTank], (-4.8f, -18.9f), (4.8f, -18.9f));
    }

    [Test]
    public void ThePickedMarkerIsDealt([ValueSource(nameof(NotTanks))] PartyRole role, [Values] StrengthMarker marker, [Values(1, 2, 3, 4)] int seed)
    {
        var overrides = new DsrP2StrengthOfTheWardStateOverrides();
        overrides.Marker.Mine = marker;
        overrides.Marker[role] = marker;
        var state = new DsrP2StrengthOfTheWardState(new Rng(seed), role, overrides);
        Assert.Multiple(() =>
        {
            Assert.That(state.IsBlueMarked(role), Is.EqualTo(marker == StrengthMarker.Blue));
            Assert.That(state.BlueMarked.Distinct().Count(), Is.EqualTo(3));
            Assert.That(state.BlueMarked.Concat(state.Tethered).Append(state.DragonsRage).Any(DsrP2StrengthOfTheWardState.IsTank), Is.False);
            Assert.That(state.Tethered.Append(state.DragonsRage).Any(state.IsBlueMarked), Is.False);
        });
    }

    private static Takeover At(float time, (float X, float Z) to) => new(time, new Vector2(to.X, to.Z));

    private static void Expect(Dictionary<PartyRole, Vector3> at, PartyRole[] roles, params (float X, float Z)[] spots)
    {
        foreach (var (role, spot) in roles.Zip(spots))
            Assert.That(Flat(at[role], spot), Is.LessThan(0.6f), $"{role} at {at[role]}, not {spot}");
    }

    private static void ExpectOneOnEach(Dictionary<PartyRole, Vector3> at, PartyRole[] roles, (float X, float Z)[] spots)
    {
        foreach (var spot in spots)
            Assert.That(roles.Count(role => Flat(at[role], spot) < 0.6f), Is.EqualTo(1), $"one of {string.Join(", ", roles)} at {spot}");
    }

    // Positions turned so `north` is north.
    private static Dictionary<float, Dictionary<PartyRole, Vector3>> Run(Action<DsrP2StrengthOfTheWardStateOverrides> tweak, Direction north,
        int seed = 1, PartyRole? player = null, IReadOnlyList<Takeover>? takeovers = null)
    {
        var at = new Dictionary<float, Dictionary<PartyRole, Vector3>>();
        var run = ScenarioRun.Execute(typeof(DsrP2StrengthOfTheWardScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o => tweak((DsrP2StrengthOfTheWardStateOverrides)o),
            Takeovers = takeovers ?? [],
            Probe = p =>
            {
                foreach (var time in new[] { SpiralThrust, MercyBait, MercyHits, SkywardLeap, Towers })
                    if (p.Crossed(time))
                        at[time] = PerRole.All.ToDictionary(r => r, r => new Direction(-north.RadiansFromNorth).Apply(p.Member(r)!.Position));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return at;
    }

    private static float Flat(Vector3 v, (float X, float Z) spot) => new Vector2(v.X - spot.X, v.Z - spot.Z).Length();
}
