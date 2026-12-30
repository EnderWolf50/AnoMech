using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P6Wyrmsbreath;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;
using StatusId = AnoMech.Scenarios.Dsr.DsrConstants.StatusId;

namespace AnoMech.Tests;

// Pinned: H1 R2 H2 on Nidhogg's fire, M1 R1 M2 on Hraesvelgr's ice, so nobody swaps; Nidhogg glows;
// the Vow on M1.
//
//   11.79  Swirling Blizzard snapshots; 12.18 the six breaths, then the tanks' busters.
//   19.35  Mortal Vow on M1 at (-7.7,3.4). 30.71 Akh Afah on H1 at (0,-6.1) and H2 at (0,5.9).
public class DsrP6Wyrmsbreath1ScenarioTests
{
    private static readonly PartyRole[] NonTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    internal static void Pin(DsrP6WyrmsbreathStateOverrides o)
    {
        o.Glowing = GlowingDragons.Nidhogg;
        o.MortalVow = MeleeDpsA;
        PinFire(o, RegenHealer, ShieldHealer, CasterDps);
    }

    internal static void PinFire(DsrP6WyrmsbreathStateOverrides o, params PartyRole[] fire)
    {
        foreach (var role in NonTanks) o.Line[role] = fire.Contains(role) ? BreathLine.Fire : BreathLine.Ice;
    }

    private static NegativeRun<DsrP6Wyrmsbreath1Scenario> Wyrmsbreath(PartyRole player, Action<DsrP6WyrmsbreathStateOverrides>? tweak = null)
        => Negative<DsrP6Wyrmsbreath1Scenario>(player)
            .Overrides<DsrP6WyrmsbreathStateOverrides>(o =>
            {
                Pin(o);
                tweak?.Invoke(o);
            });

    [Test]
    public void OnlyTaiwansStratIsListed()
        => Assert.That(new DsrP6Wyrmsbreath1Scenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "TW" }));

    [Test]
    public void StandingOutsideSwirlingBlizzardDies()
        => Wyrmsbreath(CasterDps)
            .TeleportAt(11.6f, to: new(0, 20.8f))
            .ShouldKill(ActionId.SwirlingBlizzard, CasterDps);

    [Test]
    public void TwoOfTheSameElementTogetherDie()
        => Wyrmsbreath(PhysRangedDps)
            .TeleportAt(12.0f, to: new(-6.1f, 18.3f))
            .ShouldKill(ActionId.IceBreath, PhysRangedDps, MeleeDpsA, RegenHealer);

    [Test]
    public void FireLeftUncancelledTurnsIntoPyretic()
        => Wyrmsbreath(CasterDps, o => o.Glowing = GlowingDragons.Both)
            .TeleportAt(12.0f, to: new(0, -15))
            .ShouldDieOfStatus(StatusId.Pyretic, CasterDps);

    [Test]
    public void IceLeftUncancelledTurnsIntoDeepFreeze()
        => Wyrmsbreath(PhysRangedDps, o => o.Glowing = GlowingDragons.Both)
            .TeleportAt(12.0f, to: new(0, -15))
            .ShouldDieOfStatus(StatusId.DeepFreeze, PhysRangedDps);

    [Test]
    public void BreathTakenRightUnderItsDragonKills()
        => Wyrmsbreath(CasterDps, o => o.Glowing = GlowingDragons.Both)
            .TeleportAt(12.0f, to: new(-6, 3))
            .ShouldKill(ActionId.FlameBreath, CasterDps);

    [TestCase(GlowingDragons.Nidhogg, ActionId.DarkBreath)]
    [TestCase(GlowingDragons.Hraesvelgr, ActionId.HolyBreath)]
    public void StandingInFrontOfTheGlowingDragonDies(GlowingDragons glowing, uint breath)
        => Wyrmsbreath(CasterDps, o => o.Glowing = glowing)
            .TeleportAt(12.0f, to: new(0, 2))
            .ShouldKill(breath, CasterDps);

    [TestCase(GlowingDragons.Nidhogg, 6f)]
    [TestCase(GlowingDragons.Hraesvelgr, -4f)]
    public void StandingNearTheOtherDragonsTankDies(GlowingDragons glowing, float x)
        => Wyrmsbreath(CasterDps, o => o.Glowing = glowing)
            .TeleportAt(12.0f, to: new(x, -14))
            .ShouldKill(ActionId.StaggeringBreath, CasterDps);

    [Test]
    public void ATankAloneOnItsOrbDies()
        => Wyrmsbreath(MainTank, o => o.Glowing = GlowingDragons.Both)
            .TeleportAt(12.0f, to: new(-11.2f, -11.35f))
            .ShouldKill(ActionId.DarkOrb, MainTank)
            .ShouldKill(ActionId.HolyOrb, OffTank);

    [Test]
    public void ANonTankInTheSharedOrbsDies()
        => Wyrmsbreath(CasterDps, o => o.Glowing = GlowingDragons.Both)
            .TeleportAt(12.0f, to: new(0, -1))
            .ShouldKill(ActionId.DarkOrb, CasterDps);

    [Test]
    public void StandingInMortalVowFails()
        => Wyrmsbreath(MainTank)
            .TeleportAt(19.0f, to: new(-6, 1))
            .ShouldFail();

    // H2 and the two beside them, whichever dragon aims at them.
    [Test]
    public void AkhAfahShortOfFourKillsThoseLeft()
    {
        var run = ScenarioRun.Execute(typeof(DsrP6Wyrmsbreath1Scenario), 0, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            Overrides = o => Pin((DsrP6WyrmsbreathStateOverrides)o),
            Takeovers = [new Takeover(30.0f, new Vector2(0, -6.1f))],
        });
        Assert.That(run.Deaths.Select(d => d.Role), Is.EquivalentTo(new[] { OffTank, ShieldHealer, MeleeDpsB }), run.ToString);
    }

    // H1 beside the south group puts all five in both.
    [Test]
    public void StandingInBothAkhAfahsKills()
        => Wyrmsbreath(RegenHealer)
            .TeleportAt(30.0f, to: new(0, 3))
            .ShouldKill(ActionId.AkhAfahHraesvelgrHit, RegenHealer, OffTank, ShieldHealer, MeleeDpsB, CasterDps);

    [Test]
    public void ThePlayerGetsTheLineTheyPick([ValueSource(nameof(NonTanks))] PartyRole role, [Values] BreathLine line)
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var overrides = new DsrP6WyrmsbreathStateOverrides();
            overrides.Line.Mine = overrides.Line[role] = line;
            var state = new DsrP6WyrmsbreathState(new Rng(seed), role, overrides);
            Assert.Multiple(() =>
            {
                Assert.That(state.Lines[role], Is.EqualTo(line));
                Assert.That(state.Lines.Values.Count(l => l == BreathLine.Fire), Is.EqualTo(3));
                Assert.That(state.Lines, Has.Count.EqualTo(6));
            });
        }
    }
}
