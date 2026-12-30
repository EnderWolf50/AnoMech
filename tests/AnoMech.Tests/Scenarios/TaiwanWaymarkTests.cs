using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Ucob;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Tests.Scenarios;

public class TaiwanWaymarkTests
{
    private static IEnumerable<TestCaseData> Zones()
    {
        yield return new TestCaseData(UcobZone.Instance, new[] { "Aether Markers", "New Minto" }).SetArgDisplayNames("UCOB");
        yield return new TestCaseData(UwuZone.Instance, new[] { "Standard", "Naur", "New Minto" }).SetArgDisplayNames("UWU");
        yield return new TestCaseData(DsrZone.Instance, new[] { "NAUR", "Tuufless" }).SetArgDisplayNames("DSR");
        yield return new TestCaseData(TopZone.Instance, new[] { "Ring", "Taiwan Ring" }).SetArgDisplayNames("TOP");
    }

    [TestCaseSource(nameof(Zones))]
    public void TaiwanGetsItsOwnLayoutAloneAndTheRestStartOnUpstreams(IZone zone, string[] all)
    {
        Assert.Multiple(() =>
        {
            Assert.That(Offered(zone, "TW"), Is.EqualTo(new[] { all[^1] }));
            Assert.That(Offered(zone, "NA"), Is.EqualTo(all));
            Assert.That(Offered(zone, null), Is.EqualTo(all));
        });
    }

    private static IEnumerable<string> Offered(IZone zone, string? region)
        => zone.OfferedWaymarks(region).Select(i => zone.WaymarkPresets[i].Name);
}
