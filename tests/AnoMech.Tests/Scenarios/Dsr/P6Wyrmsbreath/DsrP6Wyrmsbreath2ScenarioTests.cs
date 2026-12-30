using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Dsr.P6Wyrmsbreath;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;
using StatusId = AnoMech.Scenarios.Dsr.DsrConstants.StatusId;

namespace AnoMech.Tests;

// Pinned as for the first: H1 R2 H2 fire, M1 R1 M2 ice, Nidhogg glows; he dives west, so ice stands
// west behind MT at (-7.9,-19.1) and fire east behind OT at (6,-18.7).
//
//   12.18  The breaths: H1 (0,-19.4), R2 (7.3,-18.2), M2 (3.87,-10.4), the other three opposite.
//   23.14  Boiling turns into Pyretic, Freezing into Deep Freeze. 24.40 both Cauterizes snapshot.
public class DsrP6Wyrmsbreath2ScenarioTests
{
    internal static void Pin(DsrP6WyrmsbreathStateOverrides o)
    {
        DsrP6Wyrmsbreath1ScenarioTests.Pin(o);
        o.NidhoggDivesEast = false;
    }

    private static NegativeRun<DsrP6Wyrmsbreath2Scenario> Wyrmsbreath(PartyRole player, Action<DsrP6WyrmsbreathStateOverrides>? tweak = null)
        => Negative<DsrP6Wyrmsbreath2Scenario>(player)
            .Overrides<DsrP6WyrmsbreathStateOverrides>(o =>
            {
                Pin(o);
                tweak?.Invoke(o);
            });

    [Test]
    public void OnlyTaiwansStratIsListed()
        => Assert.That(new DsrP6Wyrmsbreath2Scenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "TW" }));

    [Test]
    public void TwoFiresInLineDie()
        => Wyrmsbreath(CasterDps)
            .TeleportAt(12.0f, to: new(1.5f, -19.3f))
            .ShouldKill(ActionId.FlameBreath, CasterDps, RegenHealer);

    [Test]
    public void ATankAloneOnItsOrbDies()
        => Wyrmsbreath(OffTank, o => o.Glowing = GlowingDragons.Both)
            .TeleportAt(12.0f, to: new(16.1f, 11.5f))
            .ShouldKill(ActionId.DarkOrb, MainTank)
            .ShouldKill(ActionId.HolyOrb, OffTank);

    [Test]
    public void WalkingWithPyreticDies()
        => Wyrmsbreath(CasterDps)
            .At(23.5f, p => p.Member(CasterDps)!.MoveTo(new(6f, 0f, -12f), 6f))
            .ShouldDieOfStatus(StatusId.Pyretic, CasterDps);

    // The dive takes it away as it lands, 1.2s after its snapshot.
    [Test]
    public void PyreticStillBurnsWhileTheDiveIsInTheAir()
        => Wyrmsbreath(CasterDps)
            .At(25f, p => p.Member(CasterDps)!.MoveTo(new(6f, 0f, -12f), 6f))
            .ShouldDieOfStatus(StatusId.Pyretic, CasterDps);

    // R2 stands in M2's ice breath as at the first Wyrmsbreath, and both lose their element.
    [Test]
    public void CancellingTheSecondBreathFails()
    {
        var run = ScenarioRun.Execute(typeof(DsrP6Wyrmsbreath2Scenario), 0, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            Overrides = o => Pin((DsrP6WyrmsbreathStateOverrides)o),
            Takeovers = [new Takeover(12f, new(3.87f, -10.4f)), new Takeover(21f, new(6f, -11f))],
        });
        Assert.That(run.MechanicFailures, Has.Count.EqualTo(2), run.ToString);
    }

    [TestCase(MainTank, ActionId.NidhoggCauterize)]
    [TestCase(OffTank, ActionId.HraesvelgrCauterize)]
    public void ATankTakingTheDiveWithNothingDies(PartyRole tank, uint cauterize)
    {
        var run = Dive(tank, _ => { });
        Assert.That(run.Deaths.Select(d => (d.Role, d.ActionId)), Does.Contain((tank, (uint?)cauterize)), run.ToString);
    }

    // Hallowed Ground.
    [Test]
    public void ATankTakingTheDiveInvulnerableLives([Values(MainTank, OffTank)] PartyRole tank)
        => Assert.That(Dive(tank, p => p.Member(tank)!.AddStatus(82, 10f)).Deaths, Is.Empty);

    private static ScenarioRun Dive(PartyRole tank, Action<ScenarioProbe> before)
        => ScenarioRun.Execute(typeof(DsrP6Wyrmsbreath2Scenario), 0, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = tank,
            UserActionsEnabled = true,
            Overrides = o => Pin((DsrP6WyrmsbreathStateOverrides)o),
            Takeovers = [new Takeover(22.8f, null)],
            Probe = p => { if (p.Crossed(23f)) before(p); },
        });

    [Test]
    public void FireOnNidhoggsHalfDies()
        => Wyrmsbreath(CasterDps)
            .TeleportAt(23.0f, to: new(-6, -11))
            .ShouldKill(ActionId.NidhoggCauterize, CasterDps);

    [Test]
    public void IceOnHraesvelgrsHalfDies()
        => Wyrmsbreath(PhysRangedDps)
            .TeleportAt(23.0f, to: new(6, -11))
            .ShouldKill(ActionId.HraesvelgrCauterize, PhysRangedDps);

    [TestCase(CasterDps, 6f, ActionId.HraesvelgrCauterize)]
    [TestCase(PhysRangedDps, -8f, ActionId.NidhoggCauterize)]
    public void StandingInFrontOfTheTankDies(PartyRole player, float x, uint cauterize)
        => Wyrmsbreath(player)
            .TeleportAt(23.0f, to: new(x, -21))
            .ShouldKill(cauterize, player);
}
