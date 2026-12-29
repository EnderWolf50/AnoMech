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
        yield return new TestCaseData(new TeaI1LimitCutScenario(), new[] { "TW: 1211", "NA: 1256" }).SetArgDisplayNames("I1");
        yield return new TestCaseData(new TeaP3WormholeScenario(), new[] { "TW: 3 and 4 fixed (Nukemaru)", "NA: NAUR" }).SetArgDisplayNames("P3");
        yield return new TestCaseData(new TeaP4FinalWordScenario(), new[] { "TW: Caviar" }).SetArgDisplayNames("P4 Final Word");
        yield return new TestCaseData(new TeaP4FateCalibrationAlphaScenario(), new[] { "TW: Caviar", "JP: Tuufless" }).SetArgDisplayNames("P4 alpha");
        yield return new TestCaseData(new TeaP4FateCalibrationBetaScenario(), new[] { "TW: Caviar", "JP: Tuufless" }).SetArgDisplayNames("P4 beta");
    }

    // A strat without a region disappears from the menu once another has one; the first region is the default.
    [TestCaseSource(nameof(Strats))]
    public void EveryStratHasARegionAndTaiwanComesFirst(IScenario scenario, string[] expected)
        => Assert.That(scenario.AiStrats.Select(ai => $"{ai.Group}: {ai.Name}"), Is.EqualTo(expected));

    [TestCase("TW")]
    [TestCase("JP")]
    [TestCase("NA")]
    public void EveryRegionStartsOnTheCaviarWaymarks(string region)
    {
        IZone zone = TeaZone.Instance;
        Assert.That(zone.WaymarkPresets[zone.DefaultWaymark(region)].Name, Is.EqualTo("Caviar"));
    }
}
