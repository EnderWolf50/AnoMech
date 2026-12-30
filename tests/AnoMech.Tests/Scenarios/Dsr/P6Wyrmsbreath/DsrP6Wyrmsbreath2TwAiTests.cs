using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P6Wyrmsbreath;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Taiwan's second Wyrmsbreath: everyone's own spot whatever their line, then Cauterize behind the
// dragon of the other element.
public class DsrP6Wyrmsbreath2TwAiTests
{
    private const float BreathsLand = 12.1f;
    private const float CauterizeSnapshots = 24.3f;

    private static readonly PartyRole[] NonTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private static readonly Dictionary<PartyRole, Vector2> BreathSpots = new()
    {
        [RegenHealer] = new(0f, -19.4f), [CasterDps] = new(7.3f, -18.2f), [MeleeDpsB] = new(3.87f, -10.4f),
        [ShieldHealer] = new(0f, 19.4f), [PhysRangedDps] = new(-7.4f, 18.2f), [MeleeDpsA] = new(-3.26f, 10.3f),
    };

    [Test]
    public void EveryoneKeepsTheirSpotInEveryDeal([Values] GlowingDragons glowing)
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
                foreach (var (role, spot) in BreathSpots) AssertAt(at, role, spot);
                AssertAt(at, MainTank, glowing == GlowingDragons.Both ? Vector2.Zero : new(-16.1f, -11.4f));
                AssertAt(at, OffTank, glowing == GlowingDragons.Both ? Vector2.Zero : new(16.1f, 11.5f));
            });
        }
    }

    [Test]
    public void IceStandsBehindMtOnNidhoggsHalf([Values] bool nidhoggEast)
    {
        foreach (var fire in ThreesOf(NonTanks))
        {
            var at = Run(CauterizeSnapshots, o =>
            {
                o.NidhoggDivesEast = nidhoggEast;
                DsrP6Wyrmsbreath1ScenarioTests.PinFire(o, fire);
            });
            var nidhoggsSide = nidhoggEast ? 1 : -1;
            Assert.Multiple(() =>
            {
                Assert.That(MathF.Sign(at[MainTank].X), Is.EqualTo(nidhoggsSide));
                Assert.That(MathF.Sign(at[OffTank].X), Is.EqualTo(-nidhoggsSide));
                foreach (var role in NonTanks)
                {
                    var side = fire.Contains(role) ? -nidhoggsSide : nidhoggsSide;
                    Assert.That(MathF.Sign(at[role].X), Is.EqualTo(side), $"{role} at {at[role]}");
                    Assert.That(at[role].Y, Is.GreaterThan(at[side == nidhoggsSide ? MainTank : OffTank].Y + 3f), $"{role} at {at[role]}");
                }
            });
        }
    }

    private static IEnumerable<PartyRole[]> ThreesOf(PartyRole[] roles)
        => from a in roles from b in roles from c in roles where a < b && b < c select new[] { a, b, c };

    private static void AssertAt(Dictionary<PartyRole, Vector2> at, PartyRole role, Vector2 spot)
        => Assert.That(Vector2.Distance(at[role], spot), Is.LessThan(0.3f), $"{role} at {at[role]}, not {spot}");

    private static Dictionary<PartyRole, Vector2> Run(float time, Action<DsrP6WyrmsbreathStateOverrides> tweak)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(DsrP6Wyrmsbreath2Scenario), 0, seed: 1, new ScenarioRunOptions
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
