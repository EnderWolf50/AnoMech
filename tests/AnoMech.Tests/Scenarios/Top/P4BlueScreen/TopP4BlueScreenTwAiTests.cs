using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P4BlueScreen;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Moogle's Blue Screen: everyone faces north, the line stacks are on the same two players in all
// three Wave Cannons.
public class TopP4BlueScreenTwAiTests
{
    private const float Tolerance = 1f;

    private static readonly float[] Proteans = [24.2f, 34.3f, 44.6f];
    private static readonly float[] StacksHit = [29.1f, 39.2f, 49.5f];
    private const float InsideTheSecondRepeater = 35.7f;
    private const float InsideForBlueScreen = 53.2f;

    private static readonly Vector2 WestStack = new(-5.3f, 13f);
    private static readonly Vector2 EastStack = new(5.3f, 13f);

    private static readonly int Taiwan = new TopP4BlueScreenScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is TopP4BlueScreenTwAi)
        .index;

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new TopP4BlueScreenScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "TW" }));

    [Test]
    public void ProteansGoOutFromTheGuidesSpotsInEveryWaveCannon()
    {
        var at = Run(MainTank, OffTank);
        foreach (var time in Proteans)
        {
            ExpectAt(at[time], MainTank, new(-13f, -5.4f));
            ExpectAt(at[time], PhysRangedDps, new(-14f, 0f));
            ExpectAt(at[time], RegenHealer, new(-13f, 5.4f));
            ExpectAt(at[time], MeleeDpsA, new(-9.9f, 9.9f));
            ExpectAt(at[time], OffTank, new(13f, -5.4f));
            ExpectAt(at[time], CasterDps, new(14f, 0f));
            ExpectAt(at[time], ShieldHealer, new(13f, 5.4f));
            ExpectAt(at[time], MeleeDpsB, new(9.9f, 9.9f));
        }
    }

    // The lower of two stacks on one side crosses, and so does the other side's melee.
    [TestCase(MainTank, OffTank)]
    [TestCase(PhysRangedDps, MeleeDpsB)]
    [TestCase(MeleeDpsA, CasterDps)]
    [TestCase(MainTank, PhysRangedDps, PhysRangedDps, MeleeDpsB)]
    [TestCase(MainTank, RegenHealer, RegenHealer, MeleeDpsB)]
    [TestCase(PhysRangedDps, RegenHealer, RegenHealer, MeleeDpsB)]
    [TestCase(MeleeDpsA, MainTank, MeleeDpsA, MeleeDpsB)]
    [TestCase(MeleeDpsA, RegenHealer, MeleeDpsA, MeleeDpsB)]
    [TestCase(OffTank, CasterDps, CasterDps, MeleeDpsA)]
    [TestCase(ShieldHealer, OffTank, ShieldHealer, MeleeDpsA)]
    [TestCase(CasterDps, ShieldHealer, ShieldHealer, MeleeDpsA)]
    [TestCase(ShieldHealer, MeleeDpsB, MeleeDpsB, MeleeDpsA)]
    public void SameSideStacksSplit(PartyRole first, PartyRole second, params PartyRole[] crossing)
    {
        var at = Run(first, second);
        foreach (var role in PerRole.All)
        {
            var west = (role is MainTank or PhysRangedDps or RegenHealer or MeleeDpsA) != crossing.Contains(role);
            var stack = west ? WestStack : EastStack;
            foreach (var time in StacksHit) ExpectAt(at[time], role, stack);
            ExpectAt(at[InsideForBlueScreen], role, stack * 0.68f);
            Assert.That(at[InsideTheSecondRepeater][role].Length(), Is.LessThan(12f), $"{role} is inside the third ring");
        }
    }

    private static Dictionary<float, Dictionary<PartyRole, Vector2>> Run(PartyRole first, PartyRole second)
    {
        var captured = new Dictionary<float, Dictionary<PartyRole, Vector2>>();
        var run = ScenarioRun.Execute(typeof(TopP4BlueScreenScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o =>
            {
                var overrides = (TopP4BlueScreenStateOverrides)o;
                overrides.Stack[first] = true;
                overrides.Stack[second] = true;
            },
            Probe = p =>
            {
                foreach (var time in Proteans.Concat(StacksHit).Append(InsideTheSecondRepeater).Append(InsideForBlueScreen))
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
