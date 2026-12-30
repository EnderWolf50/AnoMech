using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea.I2TemporalStasis;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned: Brute Justice east, Cruise Chaser west; House Arrest MT and R, Restraining
// Order OT and M1, Aggravated Assault H2 and C, nothing H1 and M2.
//
//    7.46  Debuffs and tethers.
//   16.64  Everyone frozen until 25.60.
//   18.57  Plaints.
//   20.60  Alpha Swords on Cruise Chaser's three nearest, to 22.74; Flarethrowers on Brute Justice's
//          two nearest at 20.86 and 23.06.
public class TeaI2TemporalStasisScenarioTests
{
    private const float BeforeTimeStops = 15f;

    private static readonly (PartyRole Role, StasisDebuff Debuff)[] PinnedDebuffs =
    [
        (MainTank, StasisDebuff.HouseArrest), (OffTank, StasisDebuff.RestrainingOrder),
        (RegenHealer, StasisDebuff.None), (ShieldHealer, StasisDebuff.AggravatedAssault),
        (MeleeDpsA, StasisDebuff.RestrainingOrder), (MeleeDpsB, StasisDebuff.None),
        (PhysRangedDps, StasisDebuff.HouseArrest), (CasterDps, StasisDebuff.AggravatedAssault),
    ];

    private static void Pin(TeaI2TemporalStasisStateOverrides o)
    {
        o.BruteJusticeEast = true;
        foreach (var (role, debuff) in PinnedDebuffs) o.Debuff[role] = debuff;
    }

    private static NegativeRun<TeaI2TemporalStasisScenario> Stasis(PartyRole player)
        => Negative<TeaI2TemporalStasisScenario>(player).Overrides<TeaI2TemporalStasisStateOverrides>(Pin);

    [Test]
    public void HouseArrestPartnersApartBothDie()
        => Stasis(PhysRangedDps)
            .TeleportAt(BeforeTimeStops, to: new(6f, 8f))
            .ShouldKill(ActionId.PlaintOfSurety, MainTank, PhysRangedDps);

    [Test]
    public void RestrainingOrderPartnersTogetherBothDie()
        => Stasis(MeleeDpsA)
            .TeleportAt(BeforeTimeStops, to: new(-10f, 0f))
            .ShouldKill(ActionId.PlaintOfSurety, OffTank, MeleeDpsA);

    // The sword that kills C leaves M2 behind C vulnerable to the next, which is M2's own.
    [Test]
    public void AggravatedAssaultTakingASwordDies()
        => Stasis(CasterDps)
            .TeleportAt(BeforeTimeStops, to: new(-6f, 0.5f))
            .ShouldKill(ActionId.AlphaSwordStasis, CasterDps)
            .ShouldKill(ActionId.AlphaSwordStasis, MeleeDpsB);

    // The Magic Vulnerability Up of 18.57 lasts 4s, but not while time stands still.
    [Test]
    public void AggravatedAssaultTakingTheSecondFlarethrowerDies()
        => Stasis(CasterDps)
            .MoveBotAt(BeforeTimeStops, MainTank, new(6f, -1.4f))
            .MoveBotAt(BeforeTimeStops, PhysRangedDps, new(6f, 1.8f))
            .TeleportAt(BeforeTimeStops, to: new(6f, 7f))
            .ShouldKill(ActionId.FlarethrowerStasis, CasterDps)
            .ShouldKillNoOneElse();

    // OT stands behind MT in the first flame, still far enough from M1.
    private static NegativeRun<TeaI2TemporalStasisScenario> OffTankInTheFirstFlame()
        => Stasis(OffTank)
            .MoveBotAt(BeforeTimeStops, MainTank, new(6.5f, -1.2f))
            .TeleportAt(BeforeTimeStops, to: new(14.8f, -11.5f));

    [Test]
    public void ABystanderLivesThroughAFlarethrower()
    {
        var burnt = false;
        OffTankInTheFirstFlame()
            .At(22f, p => burnt = p.Member(OffTank)!.HasStatus(StatusId.FireResistanceDownII))
            .ShouldKillNoOneElse();
        Assert.That(burnt, Is.True);
    }

    [Test]
    public void ABystanderVulnerableFromASwordDiesToAFlarethrower()
        => OffTankInTheFirstFlame()
            .At(20f, p => p.Member(OffTank)!.AddStatus(StatusId.MagicVulnerabilityUp, 5f))
            .ShouldKill(ActionId.FlarethrowerStasis, OffTank)
            .ShouldKillNoOneElse();

    [Test]
    public void StatusTimersHoldWhileTimeStandsStill()
    {
        float? held = null, displacement = null, after = null;
        Stasis(MeleeDpsB)
            .At(25.5f, p =>
            {
                held = Remaining(p, CasterDps, StatusId.MagicVulnerabilityUp);
                displacement = Remaining(p, CasterDps, StatusId.TemporalDisplacement);
            })
            .At(26.6f, p => after = Remaining(p, CasterDps, StatusId.MagicVulnerabilityUp))
            .ShouldKillNoOneElse();
        Assert.Multiple(() =>
        {
            Assert.That(held, Is.EqualTo(4f).Within(0.05f));
            Assert.That(displacement, Is.EqualTo(0.14f).Within(0.05f));
            Assert.That(after, Is.EqualTo(3f).Within(0.05f));
        });
    }

    private static float? Remaining(ScenarioProbe p, PartyRole role, ushort statusId)
        => p.Member(role)?.ActiveStatuses.FirstOrDefault(s => s.StatusId == statusId)?.RemainingTime;

    // Three ways onto three players, and two onto two, each along the robot's own facing.
    [Test]
    public void TheRobotsStrikeTheirNearestPlayers([Values] bool bruteJusticeEast)
    {
        var ids = new Dictionary<PartyRole, string>();
        TeaI2TemporalStasisState? state = null;
        var run = ScenarioRun.Execute(typeof(TeaI2TemporalStasisScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            Overrides = o => ((TeaI2TemporalStasisStateOverrides)o).BruteJusticeEast = bruteJusticeEast,
            Probe = p =>
            {
                if (!p.Crossed(20f)) return;
                state = p.Game.Catalog.Scenarios.OfType<TeaI2TemporalStasisScenario>().Single().LastState;
                foreach (var role in PerRole.All) ids[role] = p.Member(role)!.EntityId.ToString("X8");
            },
        });
        Assert.That(run.Passed, run.ToString);
        var (west, east) = (With(StasisDebuff.None), With(StasisDebuff.HouseArrest));
        var swords = Hits(ActionId.AlphaSwordStasis);
        Assert.Multiple(() =>
        {
            Assert.That(Hits(ActionId.FlarethrowerStasis), Is.EquivalentTo(bruteJusticeEast ? east : west));
            Assert.That(swords.Take(2), Is.EquivalentTo(bruteJusticeEast ? west : east));
            Assert.That(swords.Skip(2).Single(), Is.AnyOf(With(StasisDebuff.RestrainingOrder).Cast<object>().ToArray()));
        });

        string[] With(StasisDebuff debuff) => state!.With(debuff).Select(r => ids[r]).ToArray();

        string[] Hits(uint actionId) => ((FakeBattleCharas)Natives.BattleCharas).Timeline.Rows
            .Where(r => r["kind"] == "ability" && r["id"] == actionId.ToString(CultureInfo.InvariantCulture))
            .Select(r => r["targets"]).ToArray();
    }

    [Test]
    public void ThePlayerGetsTheDebuffTheyAskFor([Values] PartyRole player, [Values] StasisDebuff debuff)
    {
        TeaI2TemporalStasisState? state = null;
        ScenarioRun.Execute(typeof(TeaI2TemporalStasisScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 0.5f,
            Overrides = o => ((TeaI2TemporalStasisStateOverrides)o).Debuff[player] = debuff,
            Probe = p => state = p.Game.Catalog.Scenarios.OfType<TeaI2TemporalStasisScenario>().Single().LastState,
        });
        Assert.Multiple(() =>
        {
            Assert.That(state!.Debuffs[player], Is.EqualTo(debuff));
            foreach (var each in Enum.GetValues<StasisDebuff>())
                Assert.That(state.With(each).Select(r => r.IsDps()), Is.EquivalentTo(new[] { false, true }), $"{each}");
        });
    }
}
