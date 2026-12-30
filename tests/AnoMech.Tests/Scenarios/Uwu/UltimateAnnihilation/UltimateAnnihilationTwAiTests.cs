using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.UltimateAnnihilation;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// New Minto, 3-1-1-1: MT, OT and D1 on the first orb, MT alone on the rest; OT kept a Thermal Low, MT did not.
public class UltimateAnnihilationTwAiTests
{
    private const float FlamingCrushLands = 20.2f;
    private const float FirstMesohighLands = 22.45f;
    private const float FeatherRainTargets = 24.5f;
    private const float SecondOrbArms = 27.5f;
    private const float DashSnaps = 31.6f;
    private const float CrossSnaps = 33.7f;
    private const float EyeSnaps = 37.1f;
    private const float SecondMesohighLands = 39.9f;
    private static readonly float[] Times =
        [FlamingCrushLands, FirstMesohighLands, FeatherRainTargets, SecondOrbArms, DashSnaps, CrossSnaps, EyeSnaps, SecondMesohighLands];

    private static readonly int Taiwan = new UltimateAnnihilationScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is UltimateAnnihilationTwAi)
        .index;

    private static NegativeRun<UltimateAnnihilationScenario> Annihilation(PartyRole player, Action<UltimateAnnihilationStateOverrides>? tweak = null)
        => Negative<UltimateAnnihilationScenario>(player, Taiwan)
            .Overrides<UltimateAnnihilationStateOverrides>(o =>
            {
                o.IfritCorner = IfritCorner.SouthEast;
                tweak?.Invoke(o);
            });

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new UltimateAnnihilationScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "TW" }));

    [Test]
    public void EverySeatStandsWhereTheGuideHasIt([Values(RegenHealer, ShieldHealer)] PartyRole searing, [Values(IfritCorner.SouthEast, IfritCorner.SouthWest)] IfritCorner corner)
    {
        var at = new Dictionary<float, Dictionary<PartyRole, Vector3>>();
        var run = ScenarioRun.Execute(typeof(UltimateAnnihilationScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = searing,
            Overrides = o =>
            {
                var overrides = (UltimateAnnihilationStateOverrides)o;
                overrides.SearingWindOnPlayer = true;
                overrides.IfritCorner = corner;
            },
            Probe = p =>
            {
                foreach (var time in Times)
                    if (p.Crossed(time))
                        at[time] = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position);
            },
        });
        var otherHealer = searing == RegenHealer ? ShieldHealer : RegenHealer;
        var towardIfrit = corner == IfritCorner.SouthWest ? -1f : 1f;
        PartyRole[] six = [OffTank, otherHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.Multiple(() =>
        {
            Expect(FlamingCrushLands, new(-4.1f, -6.9f), PerRole.All);
            Expect(FirstMesohighLands, new(-2f, 1.5f), PhysRangedDps);
            Expect(FirstMesohighLands, new(-12.2f, -6.8f), RegenHealer, ShieldHealer, MeleeDpsB, CasterDps);
            Expect(FeatherRainTargets, new(6.4f, -11.6f), MainTank, OffTank, MeleeDpsA);
            Expect(FeatherRainTargets, new(7.4f, -1.2f), PhysRangedDps);
            Expect(SecondOrbArms, new(2f, -4f), MainTank);
            Expect(SecondOrbArms, new(0f, -17.2f), OffTank, otherHealer, MeleeDpsA, MeleeDpsB, CasterDps);
            Expect(DashSnaps, new(0f, -17.2f), six);
            Expect(DashSnaps, new(3.5f * towardIfrit, 17.4f), searing);
            Expect(CrossSnaps, new(-8f, -11.5f), six);
            Expect(CrossSnaps, new(7.7f, -12.7f), MainTank);
            Expect(CrossSnaps, new(9f * towardIfrit, 12.4f), searing);
            Expect(EyeSnaps, new(-5.3f, -8.9f), six);
            Expect(EyeSnaps, new(4.7f, -9.7f), MainTank);
            Expect(SecondMesohighLands, new(0f, 17.4f), searing);
            Expect(SecondMesohighLands, new(2f, -4f), MainTank);
        });

        void Expect(float time, Vector2 spot, params PartyRole[] roles)
        {
            foreach (var role in roles)
                Assert.That(Vector3.Distance(at[time][role], new Vector3(spot.X, 0f, spot.Y)), Is.LessThan(1.6f), $"{role} at {time}: {at[time][role]}");
        }
    }

    [Test]
    public void ThreeSoakTheFirstOrbAndMainTankAloneTheRest([Values(0, 1, 2, 3)] int orb)
    {
        PartyRole[] soakers = orb == 0 ? [MainTank, OffTank, MeleeDpsA] : [MainTank];
        var from = new[] { 20.8f, 26.78f, 32.82f, 38.83f }[orb];
        var hit = new HashSet<PartyRole>();
        var run = ScenarioRun.Execute(typeof(UltimateAnnihilationScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            Probe = p =>
            {
                if (p.Time < from || p.Time > from + 6f) return;
                hit.UnionWith(PerRole.All.Where(r => p.Member(r)!.HasStatus(StatusId.AetheroplasmVuln)));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(hit, Is.EquivalentTo(soakers));
    }

    [TestCase(OffTank)]
    [TestCase(MeleeDpsA)]
    public void TheFirstOrbWithTwoInItFails(PartyRole absent)
        => Annihilation(absent)
            .TeleportAt(20.7f, to: new(8, -12))
            .ShouldFail();

    [Test]
    public void OffTankKeptAThermalLowSoTheMesohighIsSurvivable()
    {
        var run = ScenarioRun.Execute(typeof(UltimateAnnihilationScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = OffTank,
            Takeovers = [new Takeover(39.7f, new(0, 18.5f))],
            StopAt = 41.3f,
        });
        Assert.That(run.Passed, Is.True, run.ToString);
    }

    [Test]
    public void MainTankSpentHisThermalLowSoTheMesohighKills()
        => Annihilation(MainTank)
            .TeleportAt(39.7f, to: new(0, 18.5f))
            .ShouldKill(ActionId.Mesohigh, MainTank);

    [Test]
    public void StandingInTheAwakenedCrossDies()
        => Annihilation(MeleeDpsB)
            .TeleportAt(33.5f, to: new(0, -14))
            .ShouldKill(ActionId.CrimsonCycloneAwaken, MeleeDpsB);
}
