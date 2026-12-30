using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P3Monitors;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Moogle's fixed spots with Omega firing west. The monitors are MainTank (5.5, -17.8) firing east,
// MeleeDpsA (-15.6, -6.2) firing north and PhysRangedDps (-15.3, 6.3) firing south; the others, from
// north to south, RegenHealer (1.2, -9.4), OffTank (9.2, 0), MeleeDpsB (18.5, 0), CasterDps (1.1, 9)
// and ShieldHealer (1.6, 18.3).
public class TopP3MonitorsScenarioTests
{
    private const int Fixed = 1;

    private static void Arrange(TopP3MonitorsStateOverrides overrides)
    {
        overrides.OmegaSide = MonitorSide.Left;
        overrides.Side[MainTank] = MonitorSide.Left;
        overrides.Side[MeleeDpsA] = MonitorSide.Left;
        overrides.Side[PhysRangedDps] = MonitorSide.Right;
    }

    private static NegativeRun<TopP3MonitorsScenario> Player(PartyRole role)
        => Negative<TopP3MonitorsScenario>(role, Fixed).Overrides<TopP3MonitorsStateOverrides>(Arrange);

    [Test]
    public void SpreadsTooCloseKillEachOther()
        => Player(CasterDps).TeleportAt(19f, to: new(1.2f, 13.5f)).ShouldKill(ActionId.OversampledWaveCannonAoe, CasterDps, ShieldHealer);

    [Test]
    public void AMonitorFacingTheWrongWayHitsSomeoneTwice()
        => Player(MeleeDpsA).TeleportAt(19f, to: new(-15.6f, -6.2f), facing: -MathF.PI / 2f).ShouldKillSomeone(ActionId.OversampledWaveCannonAoe);

    // OffTank leaves its side one short, so that monitor finds its second target among those already hit.
    [Test]
    public void AMonitorWithOneOnItsSideHitsSomeoneElse()
        => Player(OffTank).TeleportAt(19f, to: new(-4f, 0f)).ShouldKillSomeone(ActionId.OversampledWaveCannonAoe);

    [Test]
    public void OmegasMonitorHitsAllThreeOnItsSide()
    {
        foreach (var hit in HitsWithOffTankAt(new(-4f, 0f)))
            Assert.That(hit, Is.SupersetOf(new[] { MeleeDpsA, PhysRangedDps, OffTank }));
    }

    // Three stand north of MeleeDpsA. MainTank's own monitor hits OffTank as well, so OffTank dies
    // when it is one of MeleeDpsA's two.
    [Test]
    public void APlayersMonitorHitsTwoOfTheThreeOnItsSide()
    {
        var offTankSurvived = Enumerable.Range(1, 12).Select(seed => Run(seed, new(14f, -12f)).Deaths.Count == 0).ToList();
        Assert.That(offTankSurvived, Does.Contain(true).And.Contain(false));
    }

    private static List<List<PartyRole>> HitsWithOffTankAt(Vector2 spot)
        => Enumerable.Range(1, 12).Select(seed => Run(seed, spot).Hit).ToList();

    private static (List<PartyRole> Hit, IReadOnlyList<Death> Deaths) Run(int seed, Vector2 offTank)
    {
        List<PartyRole> hit = [];
        var run = ScenarioRun.Execute(typeof(TopP3MonitorsScenario), Fixed, seed, new ScenarioRunOptions
        {
            PlayerRole = OffTank,
            Overrides = o => Arrange((TopP3MonitorsStateOverrides)o),
            Takeovers = [new Takeover(19f, offTank)],
            Probe = p =>
            {
                if (p.Crossed(20.3f))
                    hit = PerRole.All.Where(r => p.Member(r) is { } member && (!member.IsAlive() || member.HasStatus(StatusId.MagicVulnerabilityUp))).ToList();
            },
            WriteArtifactsOnFailure = false,
        });
        return (hit, run.Deaths);
    }
}
