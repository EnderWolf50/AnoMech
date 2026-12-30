using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P3Monitors;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Tests;

// Moogle's two monitor strats: one line-up order numbers the monitors and the others from the north,
// and each number has its spot.
public class TopP3MonitorsTwAiTests
{
    private const float Tolerance = 0.7f;
    private const float LinedUp = 9.5f;
    private const float InPlace = 19.9f;
    private const float JustHit = 20.3f;

    private static readonly PartyRole[] Priority = [RegenHealer, MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, ShieldHealer];

    private static readonly IReadOnlyList<IScenarioAi> Strats = new TopP3MonitorsScenario().AiStrats;

    // By MonitorMark, for Omega firing west.
    private static readonly Vector2[] FixedWest =
        [new(5.5f, -17.8f), new(-15.6f, -6.2f), new(-15.3f, 6.3f), new(1.2f, -9.4f), new(9.2f, 0f), new(18.5f, 0f), new(1.1f, 9f), new(1.6f, 18.3f)];
    private static readonly Vector2[] FixedEast =
        [new(-5.5f, -17.8f), new(-15.6f, -6.2f), new(-15.3f, 6.3f), new(-1.2f, -9.4f), new(9.2f, 0f), new(18.5f, 0f), new(-1.1f, 9f), new(-1.6f, 18.3f)];
    private static readonly Vector2[] MirrorWest =
        [new(7f, -16.1f), new(15f, -6.2f), new(14.8f, 6.4f), new(0.7f, -9.4f), new(-3.5f, -0.2f), new(-16.2f, 0f), new(1.1f, 9f), new(1.5f, 18.2f)];
    private static readonly Vector2[] MirrorEast = MirrorWest.Select(spot => spot with { X = -spot.X }).ToArray();

    [Test]
    public void RegionsPutTaiwanLastWithTheCommonerStratFirst()
    {
        Assert.That(Strats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "TW", "TW" }));
        Assert.That(Strats[1], Is.TypeOf<TopP3MonitorsTwFixedAi>());
    }

    [Test]
    public void EveryoneTakesTheirNumbersSpotAndIsHitOnce([Values] bool mirror, [Values] MonitorSide omega, [Range(0, 7)] int first)
    {
        PartyRole[] withMonitor = [Priority[first], Priority[(first + 2) % 8], Priority[(first + 5) % 8]];
        var run = Run(mirror, MainTank, o =>
        {
            o.OmegaSide = omega;
            foreach (var role in withMonitor) o.Monitor[role] = true;
        });
        var numbered = Priority.Where(withMonitor.Contains).Concat(Priority.Except(withMonitor)).ToArray();
        Assert.Multiple(() =>
        {
            for (var i = 0; i < Priority.Length; i++)
                ExpectAt(run.At[LinedUp], Priority[i], new(-9.2f, -9.2f + 2.63f * i));
            for (var i = 0; i < numbered.Length; i++)
                ExpectAt(run.At[InPlace], numbered[i], Spots(mirror, omega)[i]);
            Assert.That(run.Hit, Is.EquivalentTo(PerRole.All));
            Assert.That(run.Marks, Is.Empty);
        });
    }

    [Test]
    public void AChosenMarkPutsThePlayerOnItsSpotAndTheRestInOrder(
        [Values] bool mirror, [Values] MonitorMark mark, [Values(RegenHealer, MeleeDpsB, ShieldHealer)] PartyRole player)
    {
        var run = Run(mirror, player, o =>
        {
            o.OmegaSide = MonitorSide.Right;
            o.Mark[player] = mark;
        });
        Sign[] signs = [Sign.Bind1, Sign.Bind2, Sign.Bind3, Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4, Sign.Attack5];
        var holder = signs.Select(sign => run.Marks.Single(m => m.Value == sign).Key).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(holder[(int)mark], Is.EqualTo(player));
            Assert.That(run.Monitors.Keys, Is.EquivalentTo(holder[..3]));
            foreach (var group in new[] { holder[..3], holder[3..] })
                Assert.That(group.Where(r => r != player), Is.Ordered.Using<PartyRole>((a, b) => Array.IndexOf(Priority, a) - Array.IndexOf(Priority, b)));
            for (var i = 0; i < holder.Length; i++)
                ExpectAt(run.At[InPlace], holder[i], Spots(mirror, MonitorSide.Right)[i]);
        });
    }

    [Test]
    public void AChosenSideIsThePlayersMonitor([Values] MonitorSide side, [Values(MainTank, PhysRangedDps)] PartyRole player)
        => Assert.That(Run(mirror: false, player, o => o.Side[player] = side).Monitors[player], Is.EqualTo(side));

    [Test]
    public void AskingForNoMonitorGivesNone([Values(MainTank, PhysRangedDps)] PartyRole player)
        => Assert.That(Run(mirror: false, player, o => o.Monitor[player] = false).Monitors.Keys, Does.Not.Contain(player));

    private static Vector2[] Spots(bool mirror, MonitorSide omega) => (mirror, omega) switch
    {
        (false, MonitorSide.Left) => FixedWest,
        (false, _) => FixedEast,
        (true, MonitorSide.Left) => MirrorWest,
        _ => MirrorEast,
    };

    private sealed record Captured(
        Dictionary<PartyRole, Sign> Marks, Dictionary<PartyRole, MonitorSide> Monitors, List<PartyRole> Hit, Dictionary<float, Dictionary<PartyRole, Vector2>> At);

    private static Captured Run(bool mirror, PartyRole player, Action<TopP3MonitorsStateOverrides> tweak)
    {
        var marks = new MarksSent();
        var monitors = new Dictionary<PartyRole, MonitorSide>();
        List<PartyRole> hit = [];
        var at = new Dictionary<float, Dictionary<PartyRole, Vector2>>();
        var run = ScenarioRun.Execute(typeof(TopP3MonitorsScenario), mirror ? 2 : 1, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            TimelinePath = marks.Path,
            Overrides = o => tweak((TopP3MonitorsStateOverrides)o),
            Probe = p =>
            {
                marks.Watch(p);
                if (p.Crossed(InPlace))
                    foreach (var role in PerRole.All)
                    {
                        if (p.Member(role)!.HasStatus(StatusId.PlayerMonitorLeft)) monitors[role] = MonitorSide.Left;
                        if (p.Member(role)!.HasStatus(StatusId.PlayerMonitorRight)) monitors[role] = MonitorSide.Right;
                    }
                if (p.Crossed(JustHit))
                    hit = PerRole.All.Where(r => p.Member(r)!.HasStatus(StatusId.MagicVulnerabilityUp)).ToList();
                foreach (var time in new[] { LinedUp, InPlace })
                    if (p.Crossed(time))
                        at[time] = PerRole.All.ToDictionary(r => r, r => new Vector2(p.Member(r)!.Position.X, p.Member(r)!.Position.Z));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return new Captured(marks.Read(), monitors, hit, at);
    }

    private static void ExpectAt(IReadOnlyDictionary<PartyRole, Vector2> positions, PartyRole role, Vector2 expected)
        => Assert.That(Vector2.Distance(positions[role], expected), Is.LessThan(Tolerance), $"{role} stood at {positions[role]}, expected {expected}.");
}
