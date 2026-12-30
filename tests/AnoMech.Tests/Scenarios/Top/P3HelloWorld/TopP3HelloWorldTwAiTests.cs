using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P3HelloWorld;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Moogle's spots, each a mirrored pair given by its distance from the centre and its offset from
// the middle of the two towers its role goes by: the defamations' for a defamation and a red and
// green tether, the stacks' for a stack and a blue tether. A tether player goes by where its holder
// stands, so by the towers it may be a good yard off.
public class TopP3HelloWorldTwAiTests
{
    private static readonly float[] Resolves = [32.12f, 53.19f, 74.26f, 95.34f];

    private static readonly int Taiwan = new TopP3HelloWorldScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is TopP3HelloWorldTwAi)
        .index;

    private sealed record Spot(HelloWorldRole Role, float After, float Radius, float Offset, bool ByTheStacks);

    private static readonly Spot[] Loop =
    [
        new(HelloWorldRole.Defamation, -0.3f, 18.5f, 48f, false),
        new(HelloWorldRole.Local, -0.3f, 18.4f, 70f, false),
        new(HelloWorldRole.Stack, -0.3f, 11.8f, 33f, true),
        new(HelloWorldRole.Remote, -0.3f, 10f, 20f, true),
        new(HelloWorldRole.Defamation, 2.5f, 13f, 45f, false),
        new(HelloWorldRole.Local, 4.5f, 6.6f, 24f, false),
        new(HelloWorldRole.Remote, 4.5f, 18f, 57f, true),
        new(HelloWorldRole.Stack, 4.5f, 11.8f, 33f, true),
    ];

    private static readonly Spot[] LastPatch =
    [
        new(HelloWorldRole.Defamation, -0.3f, 18.5f, 48f, false),
        new(HelloWorldRole.Stack, -0.3f, 11.8f, 33f, true),
        new(HelloWorldRole.Remote, -0.3f, 10f, 20f, true),
        new(HelloWorldRole.Local, -0.3f, 10f, 20f, true),
        new(HelloWorldRole.Remote, 4.5f, 16f, 70f, true),
        new(HelloWorldRole.Local, 4.5f, 3f, 90f, true),
    ];

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new TopP3HelloWorldScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "TW" }));

    [Test]
    public void EveryRoleStandsOnTheGuidesSpots([Values] bool intercardinal, [Values(0, 1, 2, 3)] int redStart, [Values] bool redDefamations)
    {
        var at = new Dictionary<float, Dictionary<PartyRole, Vector2>>();
        var times = Enumerable.Range(0, 4).SelectMany(patch => (patch == 3 ? LastPatch : Loop).Select(spot => Resolves[patch] + spot.After)).Distinct().ToArray();
        var run = ScenarioRun.Execute(typeof(TopP3HelloWorldScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o =>
            {
                var overrides = (TopP3HelloWorldStateOverrides)o;
                TopP3HelloWorldScenarioTests.Pin(overrides);
                overrides.RedDefamations = redDefamations;
                overrides.Towers = Enumerable.Range(0, 4).Select(patch => new HelloWorldTowers(intercardinal, (redStart + patch) % 4)).ToList();
            },
            Probe = p =>
            {
                foreach (var time in times)
                    if (p.Crossed(time))
                        at[time] = PerRole.All.ToDictionary(role => role, role => new Vector2(p.Member(role)!.Position.X, p.Member(role)!.Position.Z));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.Multiple(() =>
        {
            for (var patch = 0; patch < 4; patch++)
            {
                var red = (intercardinal ? 45f : 0f) + 90f * ((redStart + patch) % 4) + 45f;
                foreach (var spot in patch == 3 ? LastPatch : Loop)
                {
                    var axis = red + (redDefamations == spot.ByTheStacks ? 180f : 0f);
                    Vector2[] pair = [TopCompass.Point(spot.Radius, axis - spot.Offset), TopCompass.Point(spot.Radius, axis + spot.Offset)];
                    var members = new[] { 0, 1 }.Select(which => at[Resolves[patch] + spot.After][TopP3HelloWorldScenarioTests.Seat(spot.Role, patch, which)]).ToArray();
                    var off = MathF.Min(
                        MathF.Max(Vector2.Distance(members[0], pair[0]), Vector2.Distance(members[1], pair[1])),
                        MathF.Max(Vector2.Distance(members[0], pair[1]), Vector2.Distance(members[1], pair[0])));
                    Assert.That(off, Is.LessThan(1.3f), $"patch {patch + 1}, {spot.Role} {spot.After:F1}s after it");
                }
            }
        });
    }

    [Test]
    public void EveryoneTakesTheGuidesClockSpot()
    {
        PartyRole[] clockwise = [MainTank, CasterDps, OffTank, MeleeDpsB, ShieldHealer, MeleeDpsA, RegenHealer, PhysRangedDps];
        ScenarioRun.Execute(typeof(TopP3HelloWorldScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            StopAt = 11f,
            Probe = p =>
            {
                if (!p.Crossed(10f)) return;
                for (var i = 0; i < 8; i++)
                {
                    var position = p.Member(clockwise[i])!.Position;
                    Assert.That(Vector2.Distance(new Vector2(position.X, position.Z), TopCompass.Point(9f, 45f * i)), Is.LessThan(0.5f), $"{clockwise[i]}");
                }
            },
        });
    }
}
