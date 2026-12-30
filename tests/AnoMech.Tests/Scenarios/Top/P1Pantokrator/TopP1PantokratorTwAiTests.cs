using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P1Pantokrator;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Moogle's Pantokrator: of the two with a number, the one earlier in H1 MT ST D1 D2 D3 D4 H2 goes to
// A, the other to C, or left and right when the first flames cover A and C. Both groups go round
// just ahead of the flames, and each missile goes off in front of its group.
public class TopP1PantokratorTwAiTests
{
    private const float FirstFlames = 15.7f;
    private const float FirstImpact = 19.6f;
    private const float FirstStack = 21.9f;
    private const float RoundEvery = 6f;

    private static readonly PartyRole[] Priority = [RegenHealer, MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, ShieldHealer];

    // Where the higher of a pair waits, by the first flames: N and S, then every 30° clockwise.
    private static readonly float[] HigherSide = [270, 300, 330, 0, 30, 60];

    [Test]
    public void OnlyTaiwanHasAStrat()
        => Assert.That(new TopP1PantokratorScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "TW" }));

    // Seven rounds of a round robin: every two seats share a number once.
    [Test]
    public void PairsSplitByPriorityAndRunAheadOfTheFlames([Range(0, 5)] int flames, [Values] bool clockwise)
    {
        var index = flames * 2 + (clockwise ? 1 : 0);
        var numbers = Numbers(index % 7);
        PartyRole[] Pair(int number) => Priority.Where(role => numbers[role] == number).ToArray();
        float Turned(float side, float by) => side + (clockwise ? by : -by);

        var at = Run(Priority[index % 8], numbers, o => (o.FirstFlames, o.Clockwise) = (flames, clockwise));
        Assert.Multiple(() =>
        {
            for (var half = 0; half < 2; half++)
            {
                var side = HigherSide[flames] + 180f * half;
                foreach (var number in Enumerable.Range(1, 4))
                    Assert.That(Off(at(FirstFlames)[Pair(number)[half]], side), Is.LessThan(15f), $"{Pair(number)[half]} waits on side {side}");
                for (var round = 0; round < 4; round++)
                {
                    var missile = Pair(round + 1)[half];
                    var step = 90f * round;
                    Assert.That(at(FirstImpact + RoundEvery * round)[missile].Length(), Is.LessThan(5f), $"{missile} crosses inside");

                    var stack = at(FirstStack + RoundEvery * round);
                    Assert.That(Off(stack[missile], Turned(side, step + 30f + 107f)), Is.LessThan(5f), $"{missile} has the missile out in front");
                    foreach (var number in Enumerable.Range(1, 4).Except([round + 1]))
                    {
                        var member = Pair(number)[half];
                        Assert.That(Off(stack[member], Turned(side, step + 30f + 11f)), Is.LessThan(5f), $"{member} is in the stack of round {round + 1}");
                        Assert.That(stack[member].Length(), Is.InRange(11f, 13.5f), $"{member} is on the boss's rim");
                    }

                    var back = at(FirstImpact + 4f + RoundEvery * round)[missile].Length();
                    Assert.That(back, round < 3 ? Is.GreaterThan(18f) : Is.LessThan(13f), $"{missile} comes back outside, number 4 not at all");
                }
            }
        });
    }

    [Test]
    public void EveryoneEndsOnTheirSpreadSpotWithTheTanksFarthest([Values] PartyRole player)
    {
        var at = Run(player, Numbers((int)player % 7), _ => { });
        Assert.Multiple(() =>
        {
            foreach (var time in new[] { 48.7f, 57.6f })
                foreach (var (role, bearing) in new[]
                         {
                             (MainTank, 0f), (OffTank, 0f), (CasterDps, 90f), (ShieldHealer, 117f),
                             (MeleeDpsB, 158f), (MeleeDpsA, 202f), (RegenHealer, 243f), (PhysRangedDps, 270f),
                         })
                {
                    var spot = at(time)[role];
                    Assert.That(Off(spot, bearing), Is.LessThan(3f), $"{role} at {time}");
                    Assert.That(spot.Length(), role is MainTank or OffTank ? Is.InRange(13f, 14f) : Is.InRange(8.5f, 9.5f), $"{role} at {time}");
                }
        });
    }

    private static Dictionary<PartyRole, int> Numbers(int round)
        => Enumerable.Range(0, 4)
            .SelectMany(k => new[] { k == 0 ? Priority[7] : Priority[(round + k) % 7], Priority[(round + 7 - k) % 7] })
            .Select((role, i) => (role, number: i / 2 + 1))
            .ToDictionary(x => x.role, x => x.number);

    // Degrees between a position and a bearing, clockwise from north.
    private static float Off(Vector3 position, float bearing)
        => MathF.Abs(MathF.IEEERemainder(MathF.Atan2(position.X, -position.Z) * 180f / MathF.PI - bearing, 360f));

    private static Func<float, Dictionary<PartyRole, Vector3>> Run(PartyRole player, Dictionary<PartyRole, int> numbers, Action<TopP1PantokratorStateOverrides> tweak)
    {
        var captured = new List<(float Time, Dictionary<PartyRole, Vector3> At)>();
        var run = ScenarioRun.Execute(typeof(TopP1PantokratorScenario), 0, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o =>
            {
                var overrides = (TopP1PantokratorStateOverrides)o;
                foreach (var (role, number) in numbers) overrides.Number[role] = number;
                tweak(overrides);
            },
            Probe = p => captured.Add((p.World.Events.Elapsed, PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position))),
        });
        Assert.That(run.Passed, run.ToString);
        return time => captured.First(frame => frame.Time >= time).At;
    }
}
