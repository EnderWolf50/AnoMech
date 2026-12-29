using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru;

namespace AnoMech.Tests.Scenarios.Fru;

public class FruZoneTests
{
    [TestCase("TW", "JP · Mana")]
    [TestCase("JP", "Inner Circle")]
    [TestCase("NA", "Inner Circle")]
    [TestCase(null, "Inner Circle")]
    public void DefaultWaymarksFollowTheRegion(string? region, string expected)
    {
        IZone zone = FruZone.Instance;
        Assert.That(zone.WaymarkPresets[zone.DefaultWaymark(region)].Name, Is.EqualTo(expected));
    }
}
