using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P2PartySynergy;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.P2PartySynergy.PlaystationSymbol;

namespace AnoMech.Tests;

// Moogle's Party Synergy with the symbols dealt as in the guide's own pictures and both new norths
// pinned to N, so the eye is north.
public class TopP2PartySynergyTwAiTests
{
    private const float Opening = 7f;
    private const float Dodged = 15f;
    private const float Spread = 22.5f;
    private const float Stacked = 33.2f;
    private const float Tolerance = 1.2f;

    private static readonly PartyRole[] LeftToRight =
        [RegenHealer, MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, ShieldHealer];

    private static readonly Dictionary<PartyRole, PlaystationSymbol> GuidesExample = new()
    {
        [MainTank] = Circle, [MeleeDpsB] = Circle,
        [OffTank] = Cross, [MeleeDpsA] = Cross,
        [PhysRangedDps] = Triangle, [ShieldHealer] = Triangle,
        [RegenHealer] = Square, [CasterDps] = Square,
    };

    private static readonly PartyRole[] West = [MainTank, OffTank, PhysRangedDps, RegenHealer];

    private static readonly int Taiwan = new TopP2PartySynergyScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is TopP2PartySynergyTwAi)
        .index;

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new TopP2PartySynergyScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "EU", "TW" }));

    [Test]
    public void OpensInOneRowThroughTheMiddle()
    {
        var at = Run(GlitchType.Mid, [MainTank, MeleeDpsA])[Opening];
        for (var i = 0; i < 8; i++) ExpectAt(at, LeftToRight[i], new(-12.6f + 3.6f * i, 0));
    }

    [Test]
    public void MidGlitchPutsBothSidesInTheSameRows()
        => ExpectSpread(GlitchType.Mid, eastFromEye: [MeleeDpsB, MeleeDpsA, ShieldHealer, CasterDps], middleRows: 11f);

    [Test]
    public void FarGlitchTurnsTheRightSideUpsideDown()
        => ExpectSpread(GlitchType.Far, eastFromEye: [CasterDps, ShieldHealer, MeleeDpsA, MeleeDpsB], middleRows: 18f);

    // The lower of two stacks on one side swaps with its tether partner.
    [TestCase(false, MainTank, MeleeDpsA)]
    [TestCase(false, MainTank, PhysRangedDps, PhysRangedDps, ShieldHealer)]
    [TestCase(false, MeleeDpsB, CasterDps, CasterDps, RegenHealer)]
    [TestCase(true, MainTank, MeleeDpsA)]
    [TestCase(true, OffTank, RegenHealer, RegenHealer, CasterDps)]
    [TestCase(true, CasterDps, MeleeDpsA, MeleeDpsA, OffTank)]
    public void SameSideStacksSplit(bool far, PartyRole first, PartyRole second, params PartyRole[] crossing)
    {
        var at = Run(far ? GlitchType.Far : GlitchType.Mid, [first, second])[Stacked];
        var (west, other) = far ? (new Vector2(-19, 0), new Vector2(19, 0)) : (new Vector2(-15, 0), new Vector2(0, 15));
        foreach (var role in PerRole.All)
            ExpectAt(at, role, West.Contains(role) != crossing.Contains(role) ? west : other);
    }

    // Omega-M's clone stands NNW as in the guide's picture, facing Omega-F's: the left side of each
    // pair takes the spot by the waymark on its left, the right side the one on its right.
    [Test]
    public void ShieldAndStaffLeaveTheSpotsEitherSideOfTheShield()
    {
        var at = Run(GlitchType.Mid, [MainTank, MeleeDpsA], o =>
        {
            o.AttackM = OmegaAttack.Shield;
            o.AttackF = OmegaAttack.Staff;
            o.AttackDir = new Direction(MathF.PI - MathF.PI / 8);
        })[Dodged];
        foreach (var role in PerRole.All)
            ExpectAt(at, role, West.Contains(role) ? new(-11.2f, -8.3f) : new(2.1f, -13.8f));
    }

    private static void ExpectSpread(GlitchType glitch, PartyRole[] eastFromEye, float middleRows)
    {
        var at = Run(glitch, [MainTank, MeleeDpsA])[Spread];
        float[] rows = [-16, -5.5f, 5.5f, 16];
        for (var row = 0; row < rows.Length; row++)
        {
            var x = row is 1 or 2 ? middleRows : 11f;
            ExpectAt(at, West[row], new(-x, rows[row]));
            ExpectAt(at, eastFromEye[row], new(x, rows[row]));
        }
    }

    private static Dictionary<float, Dictionary<PartyRole, Vector2>> Run(
        GlitchType glitch, PartyRole[] stacks, Action<TopP2PartySynergyStateOverrides>? tweak = null)
    {
        var captured = new Dictionary<float, Dictionary<PartyRole, Vector2>>();
        var run = ScenarioRun.Execute(typeof(TopP2PartySynergyScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o =>
            {
                var overrides = (TopP2PartySynergyStateOverrides)o;
                overrides.NewNorthA = Direction.N;
                overrides.NewNorthB = Direction.N;
                overrides.Glitch = glitch;
                foreach (var (role, symbol) in GuidesExample) overrides.Symbol[role] = symbol;
                foreach (var role in stacks) overrides.Stack[role] = true;
                tweak?.Invoke(overrides);
            },
            Probe = p =>
            {
                foreach (var time in new[] { Opening, Dodged, Spread, Stacked })
                    if (p.Crossed(time))
                        captured[time] = PerRole.All.ToDictionary(r => r, r => new Vector2(p.Member(r)!.Position.X, p.Member(r)!.Position.Z));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return captured;
    }

    private static void ExpectAt(IReadOnlyDictionary<PartyRole, Vector2> positions, PartyRole role, Vector2 expected)
        => Assert.That(Vector2.Distance(positions[role], expected), Is.LessThan(Tolerance), $"{role} stood at {positions[role]}, expected {expected}.");
}
