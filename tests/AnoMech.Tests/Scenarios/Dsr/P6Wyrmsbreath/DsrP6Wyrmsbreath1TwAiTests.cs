using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P6Wyrmsbreath;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Taiwan's first Wyrmsbreath: H1, R2 and H2 keep their spots; with two pairs of one element, those
// pairs' M1, M2 or R1 trade places.
public class DsrP6Wyrmsbreath1TwAiTests
{
    private const float BreathsLand = 12.1f;
    private const float AkhAfahLands = 30.6f;

    private static readonly Vector2 SouthWest = new(-6.1f, 18.3f), Centre = new(0f, 8f), SouthEast = new(6.1f, 18.3f);

    private static readonly PartyRole[] NonTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    [Test]
    public void FireAndIcePairUpInEveryDeal([Values] GlowingDragons glowing)
    {
        foreach (var fire in ThreesOf(NonTanks))
        {
            var at = Run(BreathsLand, o =>
            {
                o.Glowing = glowing;
                DsrP6Wyrmsbreath1ScenarioTests.PinFire(o, fire);
            });
            Assert.Multiple(() =>
            {
                AssertAt(at, RegenHealer, SouthWest);
                AssertAt(at, CasterDps, Centre);
                AssertAt(at, ShieldHealer, SouthEast);
                foreach (var spot in new[] { SouthWest, Centre, SouthEast })
                {
                    var pair = NonTanks.Where(r => Vector2.Distance(at[r], spot) < 0.5f).ToArray();
                    Assert.That(pair, Has.Length.EqualTo(2), $"at {spot}, fire {string.Join(" ", fire)}");
                    Assert.That(pair.Count(fire.Contains), Is.EqualTo(1), $"at {spot}, fire {string.Join(" ", fire)}");
                }
            });
        }
    }

    [Test]
    public void NobodySwapsWhenThePairsAlreadyDiffer()
    {
        var at = Run(BreathsLand, DsrP6Wyrmsbreath1ScenarioTests.Pin);
        Assert.Multiple(() =>
        {
            AssertAt(at, MeleeDpsA, SouthWest);
            AssertAt(at, PhysRangedDps, Centre);
            AssertAt(at, MeleeDpsB, SouthEast);
        });
    }

    // H1 M1 both fire, H2 M2 both ice.
    [Test]
    public void TheTwoLikePairsTradeTheirMelee()
    {
        var at = Run(BreathsLand, o =>
        {
            DsrP6Wyrmsbreath1ScenarioTests.Pin(o);
            DsrP6Wyrmsbreath1ScenarioTests.PinFire(o, RegenHealer, MeleeDpsA, CasterDps);
        });
        Assert.Multiple(() =>
        {
            AssertAt(at, MeleeDpsA, SouthEast);
            AssertAt(at, MeleeDpsB, SouthWest);
            AssertAt(at, PhysRangedDps, Centre);
        });
    }

    [TestCase(GlowingDragons.Nidhogg, -11.2f, -11.35f, 13f, -11.8f)]
    [TestCase(GlowingDragons.Hraesvelgr, -11.2f, -11.35f, 13f, -11.8f)]
    [TestCase(GlowingDragons.Both, 0f, -4f, 0f, -4f)]
    public void TheTanksReadTheGlow(GlowingDragons glowing, float mtX, float mtZ, float otX, float otZ)
    {
        var at = Run(BreathsLand, o =>
        {
            DsrP6Wyrmsbreath1ScenarioTests.Pin(o);
            o.Glowing = glowing;
        });
        Assert.Multiple(() =>
        {
            AssertAt(at, MainTank, new(mtX, mtZ));
            AssertAt(at, OffTank, new(otX, otZ));
        });
    }

    [Test]
    public void AkhAfahIsTakenNorthAndSouth()
    {
        var at = Run(AkhAfahLands, DsrP6Wyrmsbreath1ScenarioTests.Pin);
        Assert.Multiple(() =>
        {
            foreach (var role in new[] { MainTank, RegenHealer, MeleeDpsA, PhysRangedDps }) AssertAt(at, role, new(0f, -6.1f));
            foreach (var role in new[] { OffTank, ShieldHealer, MeleeDpsB, CasterDps }) AssertAt(at, role, new(0f, 5.9f));
        });
    }

    private static IEnumerable<PartyRole[]> ThreesOf(PartyRole[] roles)
        => from a in roles from b in roles from c in roles where a < b && b < c select new[] { a, b, c };

    private static void AssertAt(Dictionary<PartyRole, Vector2> at, PartyRole role, Vector2 spot)
        => Assert.That(Vector2.Distance(at[role], spot), Is.LessThan(0.3f), $"{role} at {at[role]}, not {spot}");

    private static Dictionary<PartyRole, Vector2> Run(float time, Action<DsrP6WyrmsbreathStateOverrides> tweak)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(DsrP6Wyrmsbreath1Scenario), 0, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o => tweak((DsrP6WyrmsbreathStateOverrides)o),
            Probe = p =>
            {
                if (!p.Crossed(time)) return;
                foreach (var role in PerRole.All)
                    at[role] = new Vector2(p.Member(role)!.Position.X, p.Member(role)!.Position.Z);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return at;
    }
}
