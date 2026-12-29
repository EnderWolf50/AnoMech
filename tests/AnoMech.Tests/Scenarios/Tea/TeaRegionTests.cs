using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.I1LimitCut;
using AnoMech.Scenarios.Tea.P3Wormhole;
using AnoMech.Scenarios.Tea.P4FateCalibrationAlpha;
using AnoMech.Scenarios.Tea.P4FateCalibrationBeta;
using AnoMech.Scenarios.Tea.P4FinalWord;

namespace AnoMech.Tests.Scenarios.Tea;

public class TeaRegionTests
{
    private static IEnumerable<TestCaseData> Strats()
    {
        yield return new TestCaseData(new TeaI1LimitCutScenario(), new[] { "NA: 1256", "TW: 1211" }).SetArgDisplayNames("I1");
        yield return new TestCaseData(new TeaP3WormholeScenario(), new[] { "NA: NAUR", "TW: 3 and 4 fixed (Nukemaru)" }).SetArgDisplayNames("P3");
        yield return new TestCaseData(new TeaP4FinalWordScenario(), new[] { "TW: Caviar" }).SetArgDisplayNames("P4 Final Word");
        yield return new TestCaseData(new TeaP4FateCalibrationAlphaScenario(), new[] { "JP: Tuufless", "TW: Caviar" }).SetArgDisplayNames("P4 alpha");
        yield return new TestCaseData(new TeaP4FateCalibrationBetaScenario(), new[] { "JP: Tuufless", "TW: Caviar" }).SetArgDisplayNames("P4 beta");
    }

    // A strat without a region disappears from the menu once another has one; the first region is the default.
    [TestCaseSource(nameof(Strats))]
    public void EveryStratHasARegionAndTaiwanComesLast(IScenario scenario, string[] expected)
        => Assert.That(scenario.AiStrats.Select(ai => $"{ai.Group}: {ai.Name}"), Is.EqualTo(expected));

    [TestCase("TW", new[] { "PF Trines", "Caviar" })]
    [TestCase("JP", new[] { "PF Trines" })]
    [TestCase("NA", new[] { "PF Trines" })]
    [TestCase(null, new[] { "PF Trines" })]
    public void CaviarWaymarksAreOfferedOnlyInTaiwan(string? region, string[] expected)
        => Assert.That(TeaZone.Instance.WaymarkPresets.Where(w => w.ShownIn(region)).Select(w => w.Name), Is.EqualTo(expected));

    [TestCase("TW", "Caviar")]
    [TestCase("JP", "PF Trines")]
    [TestCase("NA", "PF Trines")]
    [TestCase(null, "PF Trines")]
    public void DefaultWaymarksFollowTheRegion(string? region, string expected)
    {
        IZone zone = TeaZone.Instance;
        Assert.That(zone.WaymarkPresets[zone.DefaultWaymark(region)].Name, Is.EqualTo(expected));
    }
}
