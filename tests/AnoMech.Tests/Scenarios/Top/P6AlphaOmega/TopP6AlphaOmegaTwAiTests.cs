using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P6AlphaOmega;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Moogle's Alpha Omega. A B C D are the cardinals clockwise from north, 1 2 3 4 the corners from
// north-east. Times are the phase's, whatever the start.
public class TopP6AlphaOmegaTwAiTests
{
    private const float A = 0f, One = 45f, B = 90f, Two = 135f, C = 180f, Three = 225f, D = 270f, Four = 315f;

    private static readonly Dictionary<PartyRole, float> Clock = new()
    {
        [MainTank] = A, [CasterDps] = One, [OffTank] = B, [MeleeDpsB] = Two, [ShieldHealer] = C, [MeleeDpsA] = Three, [RegenHealer] = D, [PhysRangedDps] = Four,
    };

    private static readonly int Taiwan = new TopP6AlphaOmegaScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is TopP6AlphaOmegaTwAi)
        .index;

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new TopP6AlphaOmegaScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "TW" }));

    [Test]
    public void EveryStartClearsFromEverySeat([Values] AlphaOmegaStart start, [Values] PartyRole player)
    {
        var run = ScenarioRun.Execute(typeof(TopP6AlphaOmegaScenario), Taiwan, 7 * (int)start + (int)player,
            new ScenarioRunOptions { PlayerRole = player, Overrides = o => ((TopP6AlphaOmegaStateOverrides)o).Start = start });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheOffTankBaitsTheFarFlashGaleOutsideTheTargetRing([Values(18.1f, 21.2f, 52.2f, 55.3f, 95.1f, 98.2f, 128.9f, 132f)] float hit)
    {
        var at = Run([hit])[hit];
        var byDistance = PerRole.All.OrderBy(role => at[role].Length()).ToArray();
        Assert.That(byDistance[^1], Is.EqualTo(OffTank));
        Assert.That(at[OffTank].Length(), Is.GreaterThan(14f));
        Assert.That(at[MainTank].Y, Is.LessThan(-5f));
    }

    // -- Cosmo Arrow and Cosmo Dive --

    [Test]
    public void TheFirstArrowsAreDodgedTogetherAtThree([Values] bool inFirst)
    {
        foreach (var (time, at) in Run([29f, 31f, 33f, 35f, 37f, 39f], o => o.ArrowsInFirst[0] = inFirst))
            foreach (var role in PerRole.All)
                Assert.That(Apart(Bearing(at[role]), Three), Is.LessThan(8f), $"{role} at {time}");
    }

    [Test]
    public void TheFirstDiveHasTheMainTankNorthTheOffTankEastAndTheRestAtThree()
    {
        var at = Run([44.7f])[44.7f];
        Assert.That(Apart(Bearing(at[MainTank]), A), Is.LessThan(5f));
        Assert.That(Apart(Bearing(at[OffTank]), B), Is.LessThan(15f));
        foreach (var role in PerRole.All.Except([MainTank, OffTank])) Assert.That(Apart(Bearing(at[role]), Three), Is.LessThan(8f), $"{role}");
    }

    [Test]
    public void TheSecondArrowsAreDodgedByTheOwnLetterAndTheDpsOnTheirCorner([Values] bool inFirst)
    {
        foreach (var (time, at) in Run([106f, 108f, 110f, 112f, 114f], o => o.ArrowsInFirst[1] = inFirst))
            foreach (var role in PerRole.All)
                Assert.That(Apart(Bearing(at[role]), Clock[role]), Is.LessThan(role.IsDps() ? 3f : 47f), $"{role} at {time}");
    }

    [Test]
    public void TheSecondArrowsStartTheTanksAndHealersOnTheCornerCounterclockwiseOfTheirLetter([Values] bool inFirst)
    {
        var at = Run([108f], o => o.ArrowsInFirst[1] = inFirst)[108f];
        foreach (var role in PerRole.All.Where(r => !r.IsDps()))
            Assert.That(Apart(Bearing(at[role]), Clock[role] - 45f), Is.LessThan(8f), $"{role}");
    }

    // -- Unlimited Wave Cannon --

    [Test]
    public void ThePuddlesAreWalkedAlongTheExaflaresFromAMarkerAndAHalfBehindTheFirst([Range(0, 7)] int first, [Values] bool clockwise)
    {
        var turn = clockwise ? 1f : -1f;
        float[] puddles = [.. Enumerable.Range(0, 12).Select(i => (i < 6 ? 55.70f : 132.37f) + 10.02f + 2.005f * (i % 6))];
        const float beforeTheDive = 158.5f;
        var at = Run([.. puddles, beforeTheDive], o =>
        {
            o.ExaflareStarts[0] = o.ExaflareStarts[1] = Direction.All[first];
            o.ExaflaresClockwise[0] = o.ExaflaresClockwise[1] = clockwise;
        });
        (float Radius, float Along)[] walk = [(0f, 0f), (7f, -67.5f), (15.5f, -52.5f), (16.5f, -22.5f), (16f, 12.5f), (15f, 52.5f)];
        Assert.Multiple(() =>
        {
            for (var i = 0; i < puddles.Length; i++)
            {
                var (radius, along) = walk[i % 6];
                var spot = Spot(radius, first * 45f + turn * along);
                foreach (var role in PerRole.All) Assert.That(Vector2.Distance(at[puddles[i]][role], spot), Is.LessThan(1.5f), $"{role} at puddle {i}");
            }
            var dive = at[beforeTheDive];
            var party = Bearing(dive[RegenHealer]);
            Assert.That(Apart(party, first * 45f + turn * 97.5f), Is.LessThan(5f));
            foreach (var role in PerRole.All.Except([MainTank, OffTank])) Assert.That(Apart(Bearing(dive[role]), party), Is.LessThan(8f), $"{role}");
            Assert.That(Signed(Bearing(dive[MainTank]) - party), Is.EqualTo(135f).Within(5f), "the main tank left of the party as it faces Alpha Omega");
            Assert.That(Signed(Bearing(dive[OffTank]) - party), Is.EqualTo(-125f).Within(5f), "the off tank right");
        });
    }

    // -- Wave Cannon --

    [Test]
    public void TheProteansAreTakenOnTheClock([Values(81.8f, 83.8f, 115.6f, 117.6f)] float hit, [Values] bool inFirst)
    {
        var at = Run([hit], o => o.ArrowsInFirst[1] = inFirst)[hit];
        foreach (var role in PerRole.All) Assert.That(Apart(Bearing(at[role]), Clock[role]), Is.LessThan(12f), $"{role}");
    }

    [TestCase(90.1f, MainTank, OffTank)]
    [TestCase(123.9f, OffTank, MainTank)]
    public void TheWildChargeIsSharedAtCBehindOneTankThenTheOther(float hit, PartyRole front, PartyRole second)
    {
        var at = Run([hit])[hit];
        foreach (var role in PerRole.All) Assert.That(Apart(Bearing(at[role]), C), Is.LessThan(8f), $"{role}");
        Assert.That(PerRole.All.OrderBy(role => at[role].Length()).Take(2), Is.EqualTo(new[] { front, second }));
    }

    // -- Cosmo Meteor --

    [Test]
    public void TheMeteorSpreadsSwapTheMainTankAndTheRangedAndBringTheShieldHealerIn()
    {
        var at = Run([182.8f, 183.8f, 188.8f, 189.8f]);
        var spots = new Dictionary<PartyRole, float>(Clock) { [MainTank] = Four, [PhysRangedDps] = A };
        foreach (var (time, positions) in at)
            foreach (var role in PerRole.All)
            {
                if (role == ShieldHealer && time > 186f) Assert.That(positions[role].Length(), Is.LessThan(1f));
                else Assert.That(Vector2.Distance(positions[role], Spot(15f, spots[role])), Is.LessThan(1f), $"{role} at {time}");
            }
    }

    [TestCase(C, new[] { PhysRangedDps, OffTank, RegenHealer }, new[] { A, B, D })]
    [TestCase(C, new[] { PhysRangedDps, MeleeDpsA, MainTank }, new[] { A, D, B })]
    [TestCase(C, new[] { PhysRangedDps, CasterDps, MeleeDpsB }, new[] { A, D, B })]
    [TestCase(A, new[] { CasterDps, MeleeDpsA, MainTank }, new[] { B, C, D })]
    [TestCase(A, new[] { OffTank, ShieldHealer, RegenHealer }, new[] { B, C, D })]
    [TestCase(A, new[] { CasterDps, OffTank, MeleeDpsB }, new[] { B, C, D })]
    public void FlaresGoToTheFreeLettersInOrder(float stack, PartyRole[] flares, float[] letters)
    {
        var at = Run([200.8f], o =>
        {
            foreach (var role in flares) o.MeteorDuty[role] = MeteorDuty.Flare;
        })[200.8f];
        for (var i = 0; i < flares.Length; i++) Assert.That(Apart(Bearing(at[flares[i]]), letters[i]), Is.LessThan(5f), $"{flares[i]}");
        foreach (var role in PerRole.All.Except(flares)) Assert.That(Apart(Bearing(at[role]), stack), Is.LessThan(8f), $"{role}");
    }

    // -- Limit breaks --

    [TestCase(AlphaOmegaStart.Beginning, MainTank, 8f, ActionId.CosmoMemory)]
    [TestCase(AlphaOmegaStart.MagicNumber, MainTank, 209f, ActionId.MagicNumber)]
    [TestCase(AlphaOmegaStart.MagicNumber, OffTank, 224.9f, ActionId.MagicNumber)]
    public void WithoutThisTanksLimitBreakEveryoneDies(AlphaOmegaStart start, PartyRole tank, float time, uint action)
        => Negative<TopP6AlphaOmegaScenario>(tank, Taiwan).Overrides<TopP6AlphaOmegaStateOverrides>(o => o.Start = start)
            .WithMitigationChecks().FreezeAt(time - TopP6AlphaOmegaState.TimeOf(start)).ShouldKill(action, PerRole.All);

    [TestCase(RegenHealer, 215f)]
    [TestCase(ShieldHealer, 231f)]
    public void WithoutThisHealersLimitBreakMagicNumberRunsOut(PartyRole healer, float time)
        => Negative<TopP6AlphaOmegaScenario>(healer, Taiwan).Overrides<TopP6AlphaOmegaStateOverrides>(o => o.Start = AlphaOmegaStart.MagicNumber)
            .WithMitigationChecks().FreezeAt(time - 203.5f).ShouldDieOfStatus(StatusId.MagicNumber, PerRole.All);

    private static Vector2 Spot(float radius, float bearing)
        => radius * new Vector2(MathF.Sin(bearing * MathF.PI / 180f), -MathF.Cos(bearing * MathF.PI / 180f));

    private static float Bearing(Vector2 p) => MathF.Atan2(p.X, -p.Y) * 180f / MathF.PI;

    private static float Signed(float degrees) => (degrees % 360f + 540f) % 360f - 180f;

    private static float Apart(float a, float b) => MathF.Abs(Signed(a - b));

    private static Dictionary<float, Dictionary<PartyRole, Vector2>> Run(float[] times, Action<TopP6AlphaOmegaStateOverrides>? tweak = null)
    {
        var captured = new Dictionary<float, Dictionary<PartyRole, Vector2>>();
        var run = ScenarioRun.Execute(typeof(TopP6AlphaOmegaScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            StopAt = times.Max() + 1f,
            Overrides = o => tweak?.Invoke((TopP6AlphaOmegaStateOverrides)o),
            Probe = p =>
            {
                foreach (var time in times)
                    if (p.Crossed(time))
                        captured[time] = PerRole.All.ToDictionary(r => r, r => new Vector2(p.Member(r)!.Position.X, p.Member(r)!.Position.Z));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return captured;
    }
}
