using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P6WrothFlames;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;

namespace AnoMech.Tests;

// Taiwan's Wroth Flames: from Nidhogg's wall to Hraesvelgr's, Attack 1 2 3 4, then the pair with 1s,
// then the pair with 2s. The lower number in the party list stands nearer the centre.
public class DsrP6WrothFlamesTwAiTests
{
    private const float FlamesGoOff = 29.0f;

    private static readonly int Taiwan = new DsrP6WrothFlamesScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is DsrP6WrothFlamesTwAi)
        .index;

    // As for the third orbs in the south.
    private static readonly Dictionary<WrothMark, (Vector2 HotWing, Vector2 HotTail)> Spots = new()
    {
        [WrothMark.Attack1] = (new(-18.2f, 1.8f), new(-17.4f, -10.2f)),
        [WrothMark.Attack2] = (new(-12.8f, -1.8f), new(-12.8f, -17.5f)),
        [WrothMark.Attack3] = (new(-7.2f, 2.1f), new(-8.4f, -10.2f)),
        [WrothMark.Attack4] = (new(-1.4f, -1.8f), new(-4.5f, -17.5f)),
        [WrothMark.Bind1] = (new(7.9f, 0f), new(7.4f, -12.9f)),
        [WrothMark.Ignore1] = (new(7.9f, 0f), new(7.4f, -12.9f)),
        [WrothMark.Bind2] = (new(16.2f, 0f), new(16.6f, -13.2f)),
        [WrothMark.Ignore2] = (new(16.2f, 0f), new(16.6f, -13.2f)),
    };

    // Flames as DsrP6WrothFlamesScenarioTests.Pin hands them out.
    private static readonly Dictionary<PartyRole, WrothMark> PinnedMarks = new()
    {
        [RegenHealer] = WrothMark.Attack4, [MeleeDpsA] = WrothMark.Attack3, [PhysRangedDps] = WrothMark.Attack2, [CasterDps] = WrothMark.Attack1,
        [MainTank] = WrothMark.Bind1, [ShieldHealer] = WrothMark.Bind2, [OffTank] = WrothMark.Ignore1, [MeleeDpsB] = WrothMark.Ignore2,
    };

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new DsrP6WrothFlamesScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "TW" }));

    [Test]
    public void EveryMarkStandsOnItsSpot([Values] bool hotWing, [Values(1, 3, 5, 7)] int secondOrbs, [Values(-1, 0, 1)] int lane)
    {
        var at = Run(RegenHealer, o =>
        {
            DsrP6WrothFlamesScenarioTests.Pin(o);
            o.HotWing = hotWing;
            o.SecondWave = Direction.All[secondOrbs];
            o.CauterizeLane = lane;
        });
        AssertOnSpots(at, PinnedMarks, hotWing, thirdOrbsSouth: secondOrbs is 1 or 7);
    }

    [Test]
    public void EveryDealIsMarkedInPartyOrderFromTheCentre()
    {
        foreach (var flames in Deals())
        {
            var expected = new Dictionary<PartyRole, WrothMark>();
            foreach (var (flame, marks) in new[]
                     {
                         (WrothFlame.Spreading, new[] { WrothMark.Attack4, WrothMark.Attack3, WrothMark.Attack2, WrothMark.Attack1 }),
                         (WrothFlame.Entangled, [WrothMark.Bind1, WrothMark.Bind2]),
                         (WrothFlame.None, [WrothMark.Ignore1, WrothMark.Ignore2]),
                     })
                foreach (var (role, mark) in PerRole.All.Where(r => flames[r] == flame).Zip(marks))
                    expected[role] = mark;
            var at = Run(MainTank, o =>
            {
                DsrP6WrothFlamesScenarioTests.Pin(o);
                foreach (var role in PerRole.All) o.Flame[role] = flames[role];
            });
            AssertOnSpots(at, expected, hotWing: false, thirdOrbsSouth: true);
        }
    }

    [Test]
    public void APickedMarkBringsItsFlameAndItsSpot([Values] PartyRole role, [Values] WrothMark mark)
    {
        var at = Run(role, o =>
        {
            o.HotWing = true;
            o.SecondWave = Direction.NW;
            o.Mark[role] = mark;
        });
        Assert.That(Vector2.Distance(at[role], Spots[mark].HotWing), Is.LessThan(0.5f), $"{role} at {at[role]}");
    }

    [Test]
    public void AMarkOverrulesTheFlameSetting()
    {
        var at = Run(MainTank, o =>
        {
            o.HotWing = true;
            o.SecondWave = Direction.NW;
            o.Flame[MainTank] = WrothFlame.Entangled;
            o.Mark[MainTank] = WrothMark.Attack1;
        });
        Assert.That(Vector2.Distance(at[MainTank], Spots[WrothMark.Attack1].HotWing), Is.LessThan(0.5f), $"{at[MainTank]}");
    }

    [Test]
    public void GoingToTheOtherPairKillsBothPairs()
        => Pinned(OffTank)
            .TeleportAt(28.8f, to: new(16.6f, -13.2f))
            .ShouldKill(ActionId.EntangledFlames, OffTank, ShieldHealer, MeleeDpsB, MainTank);

    [Test]
    public void AttackTwoOnAttackOnesSpotKillsBoth()
        => Pinned(PhysRangedDps)
            .TeleportAt(28.8f, to: new(-17.4f, -10.2f))
            .ShouldKill(ActionId.SpreadingFlames, PhysRangedDps, CasterDps);

    private static NegativeRun<DsrP6WrothFlamesScenario> Pinned(PartyRole player)
        => Negative<DsrP6WrothFlamesScenario>(player, Taiwan)
            .Overrides<DsrP6WrothFlamesStateOverrides>(DsrP6WrothFlamesScenarioTests.Pin);

    private static IEnumerable<Dictionary<PartyRole, WrothFlame>> Deals()
        => from entangled in Pairs(PerRole.All)
           from none in Pairs(PerRole.All.Except(entangled).ToArray())
           select PerRole.All.ToDictionary(r => r,
               r => entangled.Contains(r) ? WrothFlame.Entangled : none.Contains(r) ? WrothFlame.None : WrothFlame.Spreading);

    private static IEnumerable<PartyRole[]> Pairs(PartyRole[] roles)
        => from a in roles from b in roles where a < b select new[] { a, b };

    private static void AssertOnSpots(Dictionary<PartyRole, Vector2> at, Dictionary<PartyRole, WrothMark> marks, bool hotWing, bool thirdOrbsSouth)
        => Assert.Multiple(() =>
        {
            foreach (var (role, mark) in marks)
            {
                var spot = hotWing ? Spots[mark].HotWing : Spots[mark].HotTail;
                if (!thirdOrbsSouth) spot.Y = -spot.Y;
                Assert.That(Vector2.Distance(at[role], spot), Is.LessThan(0.5f), $"{role} with {mark} at {at[role]}, not {spot}");
            }
        });

    private static Dictionary<PartyRole, Vector2> Run(PartyRole player, Action<DsrP6WrothFlamesStateOverrides> tweak)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(DsrP6WrothFlamesScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o => tweak((DsrP6WrothFlamesStateOverrides)o),
            Probe = p =>
            {
                if (!p.Crossed(FlamesGoOff)) return;
                foreach (var role in PerRole.All)
                    at[role] = new Vector2(p.Member(role)!.Position.X, p.Member(role)!.Position.Z);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return at;
    }
}
