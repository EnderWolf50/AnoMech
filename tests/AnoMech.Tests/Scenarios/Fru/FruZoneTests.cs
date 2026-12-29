using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru;

namespace AnoMech.Tests.Scenarios.Fru;

public class FruZoneTests
{
    [TestCase("TW", new[] { "JP · Mana" })]
    [TestCase("JP", new[] { "Inner Circle", "JP · Mana" })]
    [TestCase("NA", new[] { "Inner Circle", "JP · Mana" })]
    [TestCase(null, new[] { "Inner Circle", "JP · Mana" })]
    public void TaiwanOffersOnlyJpMana(string? region, string[] expected)
    {
        IZone zone = FruZone.Instance;
        Assert.That(zone.OfferedWaymarks(region).Select(i => zone.WaymarkPresets[i].Name), Is.EqualTo(expected));
    }
}
