using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P4CrystallizeTime;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// With the second wing's origin as north, the Y return has MT and ST ahead on the left and right and
// the other six stacked just ahead of the middle. Knockback immunity holds everyone through the first
// wing and has run out by the second.
public class FruP4CrystallizeTimeTwAiTests
{
    private const float Rewound = 53.6f;
    private const float AfterFirstWing = 57.5f;
    private const float AfterSecondWing = 60.7f;

    private static readonly int Y = new FruP4CrystallizeTimeScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is FruP4CrystallizeTimeTwAi)
        .index;

    [TestCase(CrystallizeCorner.NW, 1)]
    [TestCase(CrystallizeCorner.NE, 1)]
    [TestCase(CrystallizeCorner.SE, -1)]
    [TestCase(CrystallizeCorner.SW, -1)]
    public void ReturnsInAYAndIsPushedOnlyByTheSecondWing(CrystallizeCorner corner, int north)
    {
        var at = Run(corner);
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
            {
                var spot = role switch
                {
                    MainTank => new Vector3(-7.74f, 0, -8.42f),
                    OffTank => new Vector3(7.74f, 0, -8.42f),
                    _ => new Vector3(0, 0, -2.53f),
                } * north;
                Assert.That(Vector3.Distance(at[Rewound][role], spot), Is.LessThan(1f), $"{role} returned to {at[Rewound][role]}, expected {spot}");
                Assert.That(Vector3.Distance(at[AfterFirstWing][role], at[Rewound][role]), Is.LessThan(0.1f), $"{role} moved by the first wing");
                Assert.That((at[AfterSecondWing][role].Z - at[Rewound][role].Z) * north, Is.GreaterThan(10f), $"{role} not pushed by the second wing");
            }
        });
    }

    [Test]
    public void TheTankDownwindDiesToTheFirstWingWithoutImmunity()
    {
        var options = new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o => ((FruP4CrystallizeTimeStateOverrides)o).Corner = CrystallizeCorner.NE,
            Probe = p =>
            {
                if (!p.Crossed(Rewound) || p.Member(MainTank) is not { } tank) return;
                foreach (var immunity in new ushort[] { 160, 1209, 2663 }) tank.RemoveStatus(immunity);
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP4CrystallizeTimeScenario), Y, seed: 1, options);
        Assert.That(run.Passed, Is.False, run.ToString);
    }

    private static Dictionary<float, Dictionary<PartyRole, Vector3>> Run(CrystallizeCorner corner)
    {
        var captured = new Dictionary<float, Dictionary<PartyRole, Vector3>>();
        var options = new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o => ((FruP4CrystallizeTimeStateOverrides)o).Corner = corner,
            Probe = p =>
            {
                foreach (var time in new[] { Rewound, AfterFirstWing, AfterSecondWing })
                    if (p.Crossed(time))
                        captured[time] = PerRole.All.ToDictionary(role => role, role => p.Member(role)!.Position);
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP4CrystallizeTimeScenario), Y, seed: 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        return captured;
    }
}
