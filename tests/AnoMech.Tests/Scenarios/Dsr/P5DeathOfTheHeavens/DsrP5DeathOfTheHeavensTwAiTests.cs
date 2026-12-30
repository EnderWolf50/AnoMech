using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Taiwan's Tuufless strat, Guerrique north: everyone lines up west to east as MT ST H1 H2 D1 D2 D3 D4,
// the Dooms step north and the rest south. The Dooms hold west, south-west, south-east and east for
// the chains, and only the others move to them.
public class DsrP5DeathOfTheHeavensTwAiTests
{
    private const float LinedUp = 14f;
    private const float LightningStorm = 23.2f;
    private const float WaitingForMarkers = 31f;
    private const float ChainsOut = 35.9f;

    private static readonly PartyRole[] Priority =
        [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    // All 70 ways to deal the four Dooms, over the four ways Guerrique can land.
    private static IEnumerable<TestCaseData> EveryDoom()
        => from bits in Enumerable.Range(0, 256)
           where BitOperations.PopCount((uint)bits) == 4
           select new TestCaseData(PerRole.All.Where((_, i) => (bits >> i & 1) != 0).ToArray(), Direction.Cardinal[bits % 4], bits % 3 == 0)
               .SetArgDisplayNames(string.Join("-", PerRole.All.Where((_, i) => (bits >> i & 1) != 0)));

    private static readonly int Taiwan = new DsrP5DeathOfTheHeavensScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is DsrP5DeathOfTheHeavensTwAi)
        .index;

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new DsrP5DeathOfTheHeavensScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "TW" }));

    [TestCaseSource(nameof(EveryDoom))]
    public void EachHalfTakesItsSpotsWestToEastByPriority(PartyRole[] doomed, Direction darkscale, bool guerriqueNear)
    {
        var (at, _) = Run(doomed, darkscale, guerriqueNear);
        var doom = Priority.Where(doomed.Contains).ToArray();
        var spared = Priority.Except(doomed).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(Priority.OrderBy(r => at[LinedUp][r].X), Is.EqualTo(Priority), "lined up");
            Expect(at[LightningStorm], doom, "doomed for the storm", (-12.5f, 0f), (-11.5f, -15.5f), (11.5f, -15.5f), (12.5f, 0f));
            Expect(at[LightningStorm], spared, "spared for the storm", (-19f, 0f), (-12.2f, 14.6f), (12.2f, 14.6f), (19f, 0f));
            Expect(at[WaitingForMarkers], doom, "doomed waiting", (-7.3f, 0f), (-2.3f, 2.4f), (2.3f, 2.4f), (7.3f, 0f));
            Expect(at[WaitingForMarkers], spared, "spared waiting", (-5.4f, -4.1f), (-1.8f, -4.1f), (1.8f, -4.1f), (5.4f, -4.1f));
        });
    }

    [TestCaseSource(nameof(EveryDoom))]
    public void OnlyTheSparedMoveToStandAcrossTheirPartner(PartyRole[] doomed, Direction darkscale, bool guerriqueNear)
    {
        var (at, partners) = Run(doomed, darkscale, guerriqueNear);
        var doom = Priority.Where(doomed.Contains).ToArray();
        var crosses = Priority.Except(doomed).Where(r => !doomed.Contains(partners[r])).ToArray();
        Assert.Multiple(() =>
        {
            Expect(at[ChainsOut], doom, "doomed", (-2.5f, 0f), (-1.6f, 1.9f), (1.6f, 1.9f), (2.5f, 0f));
            Assert.That(partners[doom[0]], Is.EqualTo(doom[3]), "the outer Dooms hold the circles");
            Expect(at[ChainsOut], crosses, "crosses", (0f, -2.5f), (0f, 2.5f));
            foreach (var role in PerRole.All)
                Assert.That(Flat(at[ChainsOut][role] + at[ChainsOut][partners[role]]), Is.LessThan(0.5f), $"{role} across from {partners[role]}");
        });
    }

    private static void Expect(Dictionary<PartyRole, Vector3> at, PartyRole[] roles, string what, params (float X, float Z)[] spots)
    {
        Assert.That(roles, Has.Length.EqualTo(spots.Length), what);
        foreach (var (role, spot) in roles.Zip(spots))
            Assert.That(Flat(at[role] - new Vector3(spot.X, 0f, spot.Z)), Is.LessThan(0.6f), $"{what}: {role} at {at[role]}, not {spot}");
    }

    // Positions turned so Guerrique is north, and who each one is chained to.
    private static (Dictionary<float, Dictionary<PartyRole, Vector3>> At, Dictionary<PartyRole, PartyRole> Partners) Run(
        PartyRole[] doomed, Direction darkscale, bool guerriqueNear)
    {
        var guerrique = guerriqueNear ? darkscale : darkscale.Flip();
        var at = new Dictionary<float, Dictionary<PartyRole, Vector3>>();
        var partners = new Dictionary<PartyRole, PartyRole>();
        var run = ScenarioRun.Execute(typeof(DsrP5DeathOfTheHeavensScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var overrides = (DsrP5DeathOfTheHeavensStateOverrides)o;
                overrides.Darkscale = darkscale;
                overrides.GuerriqueNearDarkscale = guerriqueNear;
                foreach (var role in PerRole.All) overrides.Doomed[role] = doomed.Contains(role);
            },
            Probe = p =>
            {
                foreach (var time in new[] { LinedUp, LightningStorm, WaitingForMarkers, ChainsOut })
                    if (p.Crossed(time))
                        at[time] = PerRole.All.ToDictionary(r => r, r => new Direction(-guerrique.RadiansFromNorth).Apply(p.Member(r)!.Position));
                if (!p.Crossed(ChainsOut)) return;
                foreach (var chain in p.World.Children.OfType<SimTether>().Where(t => t.IsActive && t.TetherId == DsrConstants.TetherId.BurningChains))
                    if (chain is { A: ISimPartyMember a, B: ISimPartyMember b })
                        (partners[a.Role], partners[b.Role]) = (b.Role, a.Role);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return (at, partners);
    }

    private static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
}
