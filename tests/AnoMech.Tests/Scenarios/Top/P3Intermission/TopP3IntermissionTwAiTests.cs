using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P3Intermission;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Tests;

// Moogle's intermission: players press their own mark, so any seat can hold any number. Spreads take
// the south half, the stacks and the unmarked pair up north.
public class TopP3IntermissionTwAiTests
{
    private const float DebuffsOut = 10.5f;
    private const float CannonsFire = 29.05f;
    private const float InTheClock = 35.4f;

    // By IntermissionMark.
    private static readonly (Sign Sign, float Home)[] Marks =
    [
        (Sign.Attack1, 270f), (Sign.Attack2, 210f), (Sign.Attack3, 150f), (Sign.Attack4, 90f),
        (Sign.Bind1, 330f), (Sign.Bind2, 30f), (Sign.Ignore1, 330f), (Sign.Ignore2, 30f),
    ];

    private static readonly PartyRole[] Clock =
        [MainTank, CasterDps, OffTank, MeleeDpsB, ShieldHealer, MeleeDpsA, RegenHealer, PhysRangedDps];

    private static readonly int Taiwan = new TopP3IntermissionScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is TopP3IntermissionTwAi)
        .index;

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new TopP3IntermissionScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "TW" }));

    [Test]
    public void EveryRoleGoesWhereItsMarkSays([Values] FirstHands hands, [Range(0, 7)] int turned)
    {
        var markOf = PerRole.All.ToDictionary(role => role, role => (IntermissionMark)(((int)role + turned) % 8));
        var run = Run(MainTank, o =>
        {
            o.Hands = hands;
            foreach (var (role, mark) in markOf) o.Mark[role] = mark;
        });
        Assert.Multiple(() =>
        {
            foreach (var (role, mark) in markOf)
            {
                var (sign, home) = Marks[(int)mark];
                Assert.That(run.Marks[role], Is.EqualTo(sign), $"{role}'s mark");
                Assert.That(run.Debuffs[role], Is.EqualTo(DebuffOf(mark)), $"{role}'s debuff");
                var fired = run.At[CannonsFire][role];
                Assert.That(MathF.Abs(TopCompass.Turn(home, Bearing(fired))), Is.EqualTo(16f).Within(2f), $"{role} from its home");
                Assert.That(fired.Length(), Is.EqualTo(16.2f).Within(1f), $"{role} from the centre");
                var spot = TopCompass.Point(10f, 45f * Array.IndexOf(Clock, role));
                Assert.That(Vector2.Distance(run.At[InTheClock][role], spot), Is.LessThan(1f), $"{role} at {run.At[InTheClock][role]}");
            }
        });
    }

    [Test]
    public void AChosenDebuffIsThePlayers([Values] SniperDebuff debuff, [Values(MainTank, RegenHealer, CasterDps)] PartyRole player)
    {
        var expected = debuff switch
        {
            SniperDebuff.Spread => StatusId.SniperCannonFodder,
            SniperDebuff.Stack => StatusId.HighPoweredSniperCannonFodder,
            _ => (ushort)0,
        };
        Assert.That(Run(player, o => o.Debuff[player] = debuff).Debuffs[player], Is.EqualTo(expected));
    }

    private static float Bearing(Vector2 p) => MathF.Atan2(p.X, -p.Y) * 180f / MathF.PI;

    private static ushort DebuffOf(IntermissionMark mark) => mark switch
    {
        <= IntermissionMark.Attack4 => StatusId.SniperCannonFodder,
        <= IntermissionMark.Bind2 => StatusId.HighPoweredSniperCannonFodder,
        _ => 0,
    };

    private sealed record Captured(Dictionary<PartyRole, Sign> Marks, Dictionary<PartyRole, ushort> Debuffs, Dictionary<float, Dictionary<PartyRole, Vector2>> At);

    private static Captured Run(PartyRole player, Action<TopP3IntermissionStateOverrides> tweak)
    {
        var marks = new MarksSent();
        var debuffs = new Dictionary<PartyRole, ushort>();
        var at = new Dictionary<float, Dictionary<PartyRole, Vector2>>();
        var run = ScenarioRun.Execute(typeof(TopP3IntermissionScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            TimelinePath = marks.Path,
            Overrides = o => tweak((TopP3IntermissionStateOverrides)o),
            Probe = p =>
            {
                marks.Watch(p);
                if (p.Crossed(DebuffsOut))
                    foreach (var role in PerRole.All)
                        debuffs[role] = new[] { StatusId.SniperCannonFodder, StatusId.HighPoweredSniperCannonFodder }.FirstOrDefault(p.Member(role)!.HasStatus);
                foreach (var time in new[] { CannonsFire, InTheClock })
                    if (p.Crossed(time))
                        at[time] = PerRole.All.ToDictionary(r => r, r => new Vector2(p.Member(r)!.Position.X, p.Member(r)!.Position.Z));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return new Captured(marks.Read(), debuffs, at);
    }
}
