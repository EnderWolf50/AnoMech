using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea.P2BjCc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned: nisi on the tanks and healers (MT β, OT δ, H1 γ, H2 α); Final Judgment MT α,
// OT δ, H1 β, H2 γ, M1 γ, M2 α, R δ, C β; first water H2, first lightning C; chakrams N/S;
// Enumerations M1 and C; ice on OT.
//
//   17.95  Nisis. NAUR passes them at 39.4, 70 and 97.5, and in its line-up from 127.
//   53.17  Water and lightning, again at 82.91 and 112.65; a new tornado drains from 4.8s later.
//   66.67  The mines are set; the ones left go off at 75.90.
//   68.68  Enumerations and ice.
//   78.93  The first tornado goes off if nothing froze it, the second at 108.65 if nothing burnt it.
//  131.0   Propeller Wind lands; Gavel judges the nisis at 133.15.
//  158.78  Super Jump, then Apocalyptic Ray from 161.77 to 166.06.
public class TeaP2BjCcScenarioTests
{
    private static readonly Vector2 FirstTornado = new(-13.75f, 0f);

    private static void Pin(TeaP2BjCcStateOverrides o)
    {
        o.NisiOnDps = false;
        foreach (var (role, letter) in new[]
                 {
                     (MainTank, NisiLetter.Beta), (OffTank, NisiLetter.Delta), (RegenHealer, NisiLetter.Gamma), (ShieldHealer, NisiLetter.Alpha),
                 }) o.Nisi[role] = letter;
        foreach (var (role, letter) in new[]
                 {
                     (MainTank, NisiLetter.Alpha), (OffTank, NisiLetter.Delta), (RegenHealer, NisiLetter.Beta), (ShieldHealer, NisiLetter.Gamma),
                     (MeleeDpsA, NisiLetter.Gamma), (MeleeDpsB, NisiLetter.Alpha), (PhysRangedDps, NisiLetter.Delta), (CasterDps, NisiLetter.Beta),
                 }) o.Judgment[role] = letter;
        o.FirstWaterHealer = ShieldHealer;
        o.FirstCompressed[CasterDps] = Compressed.Lightning;
        o.ChakramAxis = 0;
        o.Enumeration[MeleeDpsA] = true;
        o.Enumeration[CasterDps] = true;
        o.IceTank = OffTank;
    }

    private static NegativeRun<TeaP2BjCcScenario> BjCc(PartyRole player, PartyRole iceTank = OffTank)
        => Negative<TeaP2BjCcScenario>(player).Overrides<TeaP2BjCcStateOverrides>(o =>
        {
            Pin(o);
            o.IceTank = iceTank;
        });

    private static ScenarioRun RunUntil(float stopAt, PartyRole player, Action<ScenarioProbe>? probe = null, params Takeover[] takeovers)
        => ScenarioRun.Execute(typeof(TeaP2BjCcScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            Overrides = o => Pin((TeaP2BjCcStateOverrides)o),
            Probe = probe,
            Takeovers = takeovers,
        });

    private static TeaP2BjCcState State(ScenarioProbe p) => p.Game.Catalog.Scenarios.OfType<TeaP2BjCcScenario>().Single().LastState!;

    private static Vector2 Flat(Vector3 at) => new(at.X, at.Z);

    private static void Put(ScenarioProbe p, PartyRole role, Vector2 at) => p.Member(role)!.SetPosition(new Vector3(at.X, 0f, at.Y));

    private static Vector2 InFrontOf(SimEnemy robot, float distance) => Flat(robot.Placement().MoveForward(distance).Position);

    private static List<Dictionary<string, string>> Casts(uint actionId)
        => ((FakeBattleCharas)Natives.BattleCharas).Timeline.Rows.Where(r => r["kind"] == "ability" && r["id"] == actionId.ToString()).ToList();

    // -- The nisis --

    [Test]
    public void TouchingADifferentNisiKillsBoth()
        => BjCc(MeleeDpsA)
            .FreezeAt(44.9f)
            .At(45f, p => p.Member(MeleeDpsA)!.SetPosition(p.Member(RegenHealer)!.Position))
            .ShouldKill(ActionId.FinalSentence, MeleeDpsA, RegenHealer);

    [Test]
    public void SkippingAPassWipesAtGavel()
        => BjCc(MeleeDpsB)
            .FreezeAt(39f)
            .ShouldKill(ActionId.FinalSentence, PerRole.All.ToArray());

    [Test]
    public void ADeathBeforeGavelWipesTheRest()
        => BjCc(OffTank)
            .TeleportAt(130f, to: new(-17f, -8f))
            .ShouldKill(ActionId.PropellerWind, OffTank)
            .ShouldKill(ActionId.FinalSentence, AllBut(OffTank));

    [Test]
    public void ANisiPassedOnLastsItsFullTime()
    {
        float? first = null, passedOn = null;
        BjCc(MeleeDpsB)
            .At(45f, p =>
            {
                first = Remaining(p, MainTank, NisiLetter.Beta);
                passedOn = Remaining(p, MeleeDpsA, NisiLetter.Beta);
            })
            .ShouldKillNoOneElse();
        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(17.95f + 36f - 45f).Within(0.05f));
            Assert.That(passedOn, Is.InRange(39.4f + 36f - 45f, 42f + 36f - 45f));
        });
    }

    private static float? Remaining(ScenarioProbe p, PartyRole role, NisiLetter letter)
        => p.Member(role)?.FindStatus(StatusId.FinalDecreeNisi[(int)letter])?.RemainingTime;

    // -- The settings --

    [Test]
    public void AHalfOfThePartyGivesWayToTheNisiItsPlayerAsksFor()
    {
        PerRole.ForceSeats = true;
        var overrides = new TeaP2BjCcStateOverrides { NisiOnDps = true, FirstWaterHealer = ShieldHealer };
        overrides.Nisi[RegenHealer] = NisiLetter.Alpha;
        overrides.FirstCompressed[RegenHealer] = Compressed.Water;
        var state = new TeaP2BjCcState(new Rng(1), SimParty.Empty, overrides);
        Assert.That(state.Nisi.GetValueOrDefault(RegenHealer, NisiLetter.Delta), Is.EqualTo(NisiLetter.Alpha));
        Assert.That(state.FirstWater, Is.EqualTo(RegenHealer));
    }

    [Test]
    public void APlayersOwnRefusalBeatsThePartyWideFirstWater([Range(1, 5)] int seed)
    {
        PerRole.ForceSeats = true;
        var overrides = new TeaP2BjCcStateOverrides { FirstWaterHealer = RegenHealer };
        overrides.FirstCompressed[RegenHealer] = Compressed.Neither;
        Assert.That(new TeaP2BjCcState(new Rng(seed), SimParty.Empty, overrides).FirstWater, Is.EqualTo(ShieldHealer));
    }

    [Test]
    public void ChoicesTheFightCannotMeetAreReported()
    {
        PerRole.ForceSeats = true;
        Assert.Multiple(() =>
        {
            Assert.That(Problems(o => o.FirstCompressed[MainTank] = Compressed.Water), Is.EqualTo(1));
            Assert.That(Problems(o => o.FirstCompressed[MainTank] = Compressed.Lightning), Is.EqualTo(1));
            Assert.That(Problems(o => o.Enumeration[MainTank] = true), Is.EqualTo(1));
            Assert.That(Problems(o => (o.FirstWaterHealer, o.FirstCompressed[RegenHealer]) = (ShieldHealer, Compressed.Water)), Is.EqualTo(1));
            Assert.That(Problems(o => (o.FirstWaterHealer, o.FirstCompressed[RegenHealer]) = (RegenHealer, Compressed.Water)), Is.Zero);
            Assert.That(Problems(o => o.FirstCompressed[CasterDps] = Compressed.Lightning), Is.Zero);
        });

        static int Problems(Action<TeaP2BjCcStateOverrides> set)
        {
            var overrides = new TeaP2BjCcStateOverrides();
            set(overrides);
            return overrides.Validate().Problems.Count;
        }
    }

    // -- Water and lightning --

    [Test]
    public void AWaterStackOfTwoKillsBoth()
        => BjCc(PhysRangedDps)
            .TeleportAt(52.5f, to: new(0f, 8f))
            .ShouldKill(ActionId.CrashingWave, ShieldHealer, RegenHealer);

    [Test]
    public void LightningAloneKills()
        => BjCc(CasterDps)
            .TeleportAt(52.5f, to: new(18f, 0f))
            .ShouldKill(ActionId.CrashingThunder, CasterDps);

    [Test]
    public void LightningOnThreeKillsNobody()
    {
        var run = RunUntil(56f, MeleeDpsA, null, new Takeover(52.5f, new Vector2(2f, -14f)));
        Assert.That(run.Passed, run.ToString);
        Assert.That(Casts(ActionId.CrashingThunder).Single()["detail"], Does.StartWith("hits=3"));
    }

    [Test]
    public void LightningOnFourKillsThemAll()
        => BjCc(MeleeDpsA)
            .TeleportAt(52.5f, to: new(2f, -14f))
            .MoveBotAt(53f, MeleeDpsB, new(0f, -14f))
            .ShouldKill(ActionId.CrashingThunder, MainTank, CasterDps, MeleeDpsA, MeleeDpsB);

    [Test]
    public void TakingWaterTwiceKills()
        => BjCc(ShieldHealer)
            .TeleportAt(82f, to: new(16.8f, -9.2f))
            .ShouldKill(ActionId.CrashingWave, ShieldHealer);

    [Test]
    public void SpinCrusherAndTheWaterItsVictimHeldWipe()
        => BjCc(ShieldHealer)
            .FreezeAt(48f)
            .At(48.1f, p => Put(p, ShieldHealer, InFrontOf(State(p).Objects.CruiseChaser!, 3f)))
            .ShouldKill(ActionId.SpinCrusher, ShieldHealer)
            .ShouldKill(ActionId.PunishingWave, AllBut(ShieldHealer));

    // -- The Liquid Rages --

    [Test]
    public void AnyoneLeftOnANewTornadoIsDrained()
        => BjCc(ShieldHealer)
            .FreezeAt(53.6f)
            .ShouldKill(ActionId.Drainage, ShieldHealer);

    [TestCase(6.8f, true)]
    [TestCase(7.4f, false)]
    public void ATornadoDrainsWhoeverComesWithinItsReach(float distance, bool drains)
    {
        var run = RunUntil(60f, ShieldHealer, null, new Takeover(54f, FirstTornado + new Vector2(0f, distance)));
        Assert.That(run.Deaths.Select(d => (d.Role, d.ActionId)), Is.EqualTo(drains ? [(ShieldHealer, ActionId.Drainage)] : Array.Empty<(PartyRole, uint?)>()));
    }

    [Test]
    public void AnIceTooFarFromTheTornadoWipes()
        => BjCc(RegenHealer)
            .MoveBotAt(68.5f, OffTank, new(12f, 12f))
            .ShouldKill(ActionId.SevereContamination, PerRole.All.ToArray());

    [Test]
    public void AFlarethrowerPastTheSecondTornadoWipes()
    {
        var run = RunUntil(110f, MainTank, null, new Takeover(90f, new Vector2(-2f, -13f)));
        Assert.That(Casts(ActionId.SevereContamination).Select(r => float.Parse(r["t"], CultureInfo.InvariantCulture)), Is.EqualTo(new[] { 108.65f }).Within(0.05f));
        Assert.That(run.Deaths.Select(d => d.Role), Is.EquivalentTo(PerRole.All));
    }

    [Test]
    public void OnlyATankLivesThroughBaitingTheFlarethrower()
        => BjCc(PhysRangedDps)
            .At(91.9f, p => Put(p, PhysRangedDps, InFrontOf(State(p).Objects.BruteJustice!, 0.5f)))
            .ShouldKillSomeone(ActionId.FlarethrowerCone);

    [Test]
    public void StandingInTheFlarethrowerKills()
        => BjCc(PhysRangedDps)
            .TeleportAt(91f, to: new(5f, -10.2f))
            .ShouldKill(ActionId.FlarethrowerCone, PhysRangedDps);

    // -- Chakrams and Hawk Blasters --

    [Test]
    public void StandingInAChakramsPathKills()
        => BjCc(MeleeDpsA)
            .FreezeAt(25f)
            .At(29f, p => Put(p, MeleeDpsA, InFrontOf(State(p).Objects.Chakrams[0], 8f)))
            .ShouldKill(ActionId.EyeOfTheChakram, MeleeDpsA);

    [Test]
    public void StandingOnAHawkBlasterKills()
        => BjCc(MeleeDpsA)
            .FreezeAt(31.2f)
            .ShouldKill(ActionId.HawkBlasterP2, MeleeDpsA);

    // -- Missile Command --

    [Test]
    public void StandingUnderAMissileKills()
        => BjCc(PhysRangedDps)
            .TeleportAt(61.4f, to: new(1.6f, 18.3f))
            .ShouldKill(ActionId.EarthMissile, PhysRangedDps);

    [Test]
    public void StayingInTheSludgeAMissileLeavesDies()
        => BjCc(PhysRangedDps)
            .TeleportAt(66f, to: new(1.6f, 18.3f))
            .ShouldDieOfStatus(StatusId.Sludge, PhysRangedDps);

    [Test]
    public void StayingInTheIceDies()
        => BjCc(PhysRangedDps)
            .TeleportAt(73f, to: new(-12.6f, 9f))
            .ShouldDieOfStatus(StatusId.Frostbite, PhysRangedDps);

    [Test]
    public void AMineLeftWipes()
        => BjCc(OffTank, iceTank: MainTank)
            .TeleportAt(66.4f, to: new(-9f, 12.2f))
            .ShouldKill(ActionId.HiddenMineShrapnel, PerRole.All.ToArray());

    [Test]
    public void OnlyATankLivesThroughAMine()
        => BjCc(CasterDps)
            .TeleportAt(66.9f, to: new(-2.8f, 12.2f))
            .ShouldKill(ActionId.HiddenMine, CasterDps);

    [Test]
    public void AFourthInAnEnumerationKillsAllFour()
        => BjCc(OffTank, iceTank: MainTank)
            .FreezeAt(68f)
            .At(68.5f, p => Put(p, OffTank, Flat(p.Member(MeleeDpsA)!.Position) + new Vector2(0f, -1.5f)))
            .ShouldKill(ActionId.Enumeration, MeleeDpsA, MeleeDpsB, RegenHealer, OffTank);

    // -- Limit Cut to the end --

    [Test]
    public void AShieldNobodyBreaksWipesWithTheNextWhirlwind()
        => BjCc(MainTank)
            .At(92.8f, p =>
            {
                foreach (var role in new[] { OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps }) p.Member(role)!.StopMoving();
                State(p).Objects.CruiseChaser!.StopMoving();
                var shield = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == BNpcBaseId.PlasmaShield);
                shield.SetPosition(shield.Placement().MoveForward(40f));
            })
            .ShouldKill(ActionId.Whirlwind, PerRole.All.ToArray());

    [Test]
    public void OutOfTheGaolsShadowPropellerWindKills()
        => BjCc(MeleeDpsA)
            .TeleportAt(130f, to: new(-17f, -8f))
            .ShouldKill(ActionId.PropellerWind, MeleeDpsA);

    [Test]
    public void StandingWhereSuperJumpLandsKills()
        => BjCc(CasterDps)
            .TeleportAt(158f, to: new(16.5f, 1.5f))
            .ShouldKill(ActionId.SuperJumpHit, CasterDps);

    [Test]
    public void StandingInApocalypticRayKills()
        => BjCc(CasterDps)
            .TeleportAt(161.3f, to: new(8f, 0f))
            .ShouldKill(ActionId.ApocalypticRayHit, CasterDps);

    // -- The player's choices --

    [Test]
    public void ThePlayerCanChooseTheirWholeRoll()
    {
        var held = new List<PartyRole>();
        TeaP2BjCcState? state = null;
        var run = ScenarioRun.Execute(typeof(TeaP2BjCcScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            Overrides = o =>
            {
                var overrides = (TeaP2BjCcStateOverrides)o;
                overrides.Nisi[CasterDps] = NisiLetter.Gamma;
                overrides.Judgment[CasterDps] = NisiLetter.Alpha;
                overrides.FirstCompressed[CasterDps] = Compressed.Lightning;
                overrides.ThirdCompressed[CasterDps] = Compressed.Water;
                overrides.Enumeration[CasterDps] = false;
            },
            Probe = p =>
            {
                state = State(p);
                foreach (var (t, statusId) in new[] { (30f, StatusId.CompressedLightning), (100f, StatusId.CompressedWater) })
                    if (p.Crossed(t)) held.Add(PerRole.All.Single(r => p.Member(r)!.HasStatus(statusId)));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(state!.NisiOnDps, Is.True);
            Assert.That(state.Nisi[CasterDps], Is.EqualTo(NisiLetter.Gamma));
            Assert.That(state.Judgment[CasterDps], Is.EqualTo(NisiLetter.Alpha));
            Assert.That(held, Is.EqualTo(new[] { CasterDps, CasterDps }));
            Assert.That(state.Enumerations, Does.Not.Contain(CasterDps));
        });
    }
}
