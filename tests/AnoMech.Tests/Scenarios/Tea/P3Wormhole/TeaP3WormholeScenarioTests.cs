using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea.P3Wormhole;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned: Brute Justice north-west and the wormholes WNW/ESE; numbers 1 C, 2 M2, 3 H1,
// 4 MT, 5 OT, 6 M1, 7 R, 8 H2; Enumerations on M2 and R.
//
//    0.00  The run picks up under Alexander Prime, OT holding him; Wormhole Formation at 1.00.
//   20.33  The wormholes; the numbers' hits run 26.70 to 40.88, Repentance at 31.30 / 35.54 / 39.77.
//   40.78  Incinerating Heat, the Enumerations at 50.44.
public class TeaP3WormholeScenarioTests
{
    private static readonly PartyRole[] PinnedNumbers =
        [CasterDps, MeleeDpsB, RegenHealer, MainTank, OffTank, MeleeDpsA, PhysRangedDps, ShieldHealer];

    private static void Pin(TeaP3WormholeStateOverrides o)
    {
        o.BruteJusticeNorthWest = true;
        o.PuddlesMirrored = false;
        for (var k = 0; k < PinnedNumbers.Length; k++) o.Number[PinnedNumbers[k]] = k + 1;
        o.Enumeration[MeleeDpsB] = true;
        o.Enumeration[PhysRangedDps] = true;
    }

    private const int FixedThreeFour = 0;
    private const int Naur = 1;

    private static NegativeRun<TeaP3WormholeScenario> Wormhole(PartyRole player, int strat = Naur)
        => Negative<TeaP3WormholeScenario>(player, strat).Overrides<TeaP3WormholeStateOverrides>(Pin);

    private static TeaP3WormholeState State(ScenarioProbe p)
        => p.Game.Catalog.Scenarios.OfType<TeaP3WormholeScenario>().Single().LastState!;

    [Test]
    public void DiesWalkingIntoWall()
        => Wormhole(MeleeDpsB)
            .TeleportAt(4.8f, to: new(0, 20.5f))
            .ShouldKill(TheEnvironment, MeleeDpsB);

    // OT, #5 and already vulnerable, steps between Cruise Chaser and M2 as M2 takes the charge for #2.
    [Test]
    public void StandingInAnotherNumbersChargeWhileVulnerableDies()
        => Wormhole(OffTank)
            .FreezeAt(27.8f)
            .At(27.9f, p =>
            {
                var offTank = p.Member(OffTank)!;
                offTank.AddStatus(StatusId.PhysicalVulnerabilityUp, 17f);
                offTank.SetPosition((State(p).Objects.CruiseChaser!.Position + p.Member(MeleeDpsB)!.Position) / 2f);
            })
            .ShouldKill(ActionId.SuperBlasstyChargeP3, OffTank);

    // #5 waits on the west wall past the first soak, 11.7y from the wormhole.
    [Test]
    public void UnsoakedWormholeWipesTheParty()
        => Wormhole(OffTank)
            .TeleportAt(25.8f, to: new(-18.5f, 4.5f))
            .ShouldKill(ActionId.Confession, PerRole.All);

    // #2 still carries the charge's Magic Vulnerability Up and steps into the east wormhole beside #6.
    [Test]
    public void SoakingOnMagicVulnerabilityDies()
        => Wormhole(MeleeDpsB)
            .TeleportAt(31.0f, to: new(13.5f, 3f))
            .ShouldKill(ActionId.Repentance1, MeleeDpsB);

    // #1 stays north instead of joining the stack: either C is the stack and alone, or the seven without
    // C are short of eight.
    [Test]
    public void IncineratingHeatShortOfEightKills()
        => Wormhole(CasterDps)
            .TeleportAt(42.8f, to: new(0, -15f))
            .ShouldKillSomeone(ActionId.IncineratingHeat);

    // Tanks north, healers south, whichever two are marked: the first of them in D1 to D4 order north.
    [TestCase(MeleeDpsA, MeleeDpsB)]
    [TestCase(MeleeDpsA, PhysRangedDps)]
    [TestCase(MeleeDpsA, CasterDps)]
    [TestCase(MeleeDpsB, PhysRangedDps)]
    [TestCase(MeleeDpsB, CasterDps)]
    [TestCase(PhysRangedDps, CasterDps)]
    public void FixedThreeFourSplitsTheEnumerationsNorthAndSouth(PartyRole north, PartyRole south)
    {
        var z = new Dictionary<PartyRole, float>();
        Negative<TeaP3WormholeScenario>(MainTank, FixedThreeFour)
            .Overrides<TeaP3WormholeStateOverrides>(o =>
            {
                Pin(o);
                foreach (var role in TeaP3WormholeState.Dps) o.Enumeration[role] = role == north || role == south;
            })
            .At(49.0f, p =>
            {
                foreach (var role in PerRole.All) z[role] = p.Member(role)!.Position.Z;
            })
            .TeleportAt(49.1f, to: new(-15f, 0f))
            .ShouldKill(ActionId.Enumeration, OffTank, north)
            .ShouldKillNoOneElse();
        Assert.Multiple(() =>
        {
            foreach (var role in new[] { MainTank, OffTank, north }) Assert.That(z[role], Is.LessThan(-5f), $"{role}");
            foreach (var role in new[] { RegenHealer, ShieldHealer, south }) Assert.That(z[role], Is.GreaterThan(3f), $"{role}");
        });
    }

    // Odd numbers west and even ones east, whichever side Brute Justice takes: he jumps on #4 from the
    // north-west and on #3 from the north-east. #5 leaves its wormhole, so the party does not live on.
    [TestCase(true)]
    [TestCase(false)]
    public void FixedThreeFourKeepsOddNumbersWest(bool bruteJusticeNorthWest)
    {
        var spots = new Dictionary<int, Vector3>();
        var landing = Vector3.Zero;
        Negative<TeaP3WormholeScenario>(OffTank, FixedThreeFour)
            .Overrides<TeaP3WormholeStateOverrides>(o =>
            {
                Pin(o);
                o.BruteJusticeNorthWest = bruteJusticeNorthWest;
            })
            .At(26.5f, p =>
            {
                for (var number = 1; number <= 8; number++) spots[number] = p.Member(PinnedNumbers[number - 1])!.Position;
            })
            .At(28.5f, p => landing = State(p).Objects.BruteJustice!.Position)
            .TeleportAt(30.5f, to: new(-18.5f, 4.5f))
            .ShouldKill(ActionId.Confession, PerRole.All);
        Assert.Multiple(() =>
        {
            foreach (var (number, spot) in spots) Assert.That(number % 2 == 1 ? -spot.X : spot.X, Is.GreaterThan(10f), $"#{number}");
            foreach (var number in new[] { 1, 2 }) Assert.That(spots[number].Z, Is.LessThan(-10f), $"#{number}");
            foreach (var number in new[] { 3, 4 }) Assert.That(spots[number].Z, Is.GreaterThan(10f), $"#{number}");
            Assert.That(bruteJusticeNorthWest ? landing.X : -landing.X, Is.GreaterThan(10f), "Super Jump");
        });
    }

    // OT stands between the two stacks and H2 leaves the west one, so each holds exactly three.
    [Test]
    public void StandingInBothEnumerationsDies()
        => Wormhole(OffTank)
            .TeleportAt(49.0f, to: new(-0.4f, -0.3f))
            .MoveBotAt(49.0f, ShieldHealer, to: new(-6f, -8f))
            .ShouldKill(ActionId.Enumeration, OffTank);
}
