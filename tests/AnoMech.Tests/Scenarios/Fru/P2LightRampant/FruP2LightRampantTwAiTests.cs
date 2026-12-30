using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P2LightRampant;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Of the two hammer baiters, the one earlier in H1 H2 MT ST D1 D2 D3 D4 runs out
// north-east for the puddles and the other south-west; both then run clockwise, so the second ends in the north.
public class FruP2LightRampantTwAiTests
{
    private const float SecondPuddle = 16.4f;
    private const float LastPuddleDropped = 24.9f;

    private static readonly int[] Taiwan = new FruP2LightRampantScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Where(s => s.ai is FruP2LightRampantTwAi)
        .Select(s => s.index)
        .ToArray();

    private static readonly PartyRole[] Priority =
        [RegenHealer, ShieldHealer, MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private static IEnumerable<TestCaseData> Pairs()
        => from first in Enumerable.Range(0, 8)
           from second in Enumerable.Range(first + 1, 7 - first)
           select new TestCaseData(Priority[first], Priority[second]).SetArgDisplayNames($"{Priority[first]}-{Priority[second]}");

    // Clockwise from north, between the waymarks. The second strat shows the ring before the player has to join it.
    [Test]
    public void SecondStratLinesUpFromTheStart()
    {
        PartyRole[] ring = [MainTank, OffTank, CasterDps, PhysRangedDps, MeleeDpsB, MeleeDpsA, RegenHealer, ShieldHealer];
        var spots = Taiwan.Select(strat =>
        {
            var at = new Dictionary<PartyRole, Vector3>();
            ScenarioRun.Execute(typeof(FruP2LightRampantScenario), strat, seed: 1, new ScenarioRunOptions
            {
                StopAt = 2.6f,
                Probe = p => { if (p.Crossed(2.5f)) Capture(p, at); },
            });
            return at;
        }).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(spots[0].Values.Count(p => p.Length() < 3f), Is.EqualTo(7), "all but the player wait in the middle");
            for (var i = 0; i < 8; i++)
            {
                var angle = (i + 0.5f) * MathF.PI / 4f;
                Assert.That(Vector3.Distance(spots[1][ring[i]], new(MathF.Sin(angle) * 8f, 0f, -MathF.Cos(angle) * 8f)), Is.LessThan(0.7f), $"{ring[i]} at {spots[1][ring[i]]}");
            }
        });
    }

    [TestCaseSource(nameof(Pairs))]
    public void TheEarlierBaiterStartsNortheast(PartyRole northeast, PartyRole southwest)
    {
        var first = new Dictionary<PartyRole, Vector3>();
        var last = new Dictionary<PartyRole, Vector3>();
        var options = new ScenarioRunOptions
        {
            PlayerRole = Priority.First(r => r != northeast && r != southwest),
            Overrides = o =>
            {
                foreach (var role in PerRole.All)
                    ((FruP2LightRampantStateOverrides)o).Duty[role] =
                        role == northeast || role == southwest ? LightRampantDuty.Bait : LightRampantDuty.Tether;
            },
            Probe = p =>
            {
                if (p.Crossed(SecondPuddle)) Capture(p, first);
                if (p.Crossed(LastPuddleDropped)) Capture(p, last);
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP2LightRampantScenario), Taiwan[0], seed: 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(first[northeast] is { X: > 0, Z: < 0 }, Is.True, $"{northeast} starts at {first[northeast]}");
            Assert.That(first[southwest] is { X: < 0, Z: > 0 }, Is.True, $"{southwest} starts at {first[southwest]}");
            Assert.That(last[northeast].Z, Is.GreaterThan(0), $"{northeast} ends south");
            Assert.That(last[southwest].Z, Is.LessThan(0), $"{southwest} ends north");
            Assert.That(last.Values.Count(p => p.Z < 0), Is.EqualTo(4), "four in each group");
        });
    }

    private static void Capture(ScenarioProbe probe, Dictionary<PartyRole, Vector3> into)
    {
        foreach (var role in PerRole.All)
            if (probe.Member(role) is { } member)
                into[role] = member.Position;
    }
}
