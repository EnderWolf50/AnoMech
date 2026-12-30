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
