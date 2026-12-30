using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.P3TitanGaols;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// New Minto's gaol suicide. Spots below are with Titan north and the missing rock on the west.
public class UwuP3TitanGaolsTwAiTests
{
    private const float BeforeUpheaval = 16.8f;
    private const float FirstLandslideCast = 21.45f;
    private const float FirstLandslideSnaps = 23.4f;
    private const float Jailed = 24.3f;
    private const float Raised = 24.5f;
    private const float SecondLandslideSnaps = 27.85f;
    private const float LastRaised = 38.6f;
    private static readonly float[] Times =
        [1f, BeforeUpheaval, FirstLandslideCast, FirstLandslideSnaps, Jailed, Raised, SecondLandslideSnaps, 38f, LastRaised];
    private static readonly PartyRole[] Suicides = [OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps];

    private static readonly int Taiwan = new UwuP3TitanGaolsScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is UwuP3TitanGaolsTwAi)
        .index;

    private static void Pin(UwuP3TitanGaolsStateOverrides o)
    {
        o.FirstJump = Direction.N;
        o.SafeSide = -1;
    }

    private static NegativeRun<UwuP3TitanGaolsScenario> Gaols(PartyRole player)
        => Negative<UwuP3TitanGaolsScenario>(player, Taiwan).Overrides<UwuP3TitanGaolsStateOverrides>(Pin);

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new UwuP3TitanGaolsScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "TW" }));

    [Test]
    public void EverySeatClearsEveryJumpAndSide([Values] PartyRole player, [Values(1, -1)] int side)
    {
        foreach (var jump in Direction.Cardinal)
        {
            var run = ScenarioRun.Execute(typeof(UwuP3TitanGaolsScenario), Taiwan, seed: 1, new ScenarioRunOptions
            {
                PlayerRole = player,
                Overrides = o =>
                {
                    var overrides = (UwuP3TitanGaolsStateOverrides)o;
                    overrides.FirstJump = jump;
                    overrides.SafeSide = side;
                },
            });
            Assert.That(run.Passed, Is.True, run.ToString);
        }
    }

    [Test]
    public void ADeadHealerRaisesNobody()
    {
        bool? raised = null;
        ScenarioRun.Execute(typeof(UwuP3TitanGaolsScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = RegenHealer,
            WriteArtifactsOnFailure = false,
            Overrides = o => Pin((UwuP3TitanGaolsStateOverrides)o),
            Probe = p =>
            {
                if (p.Crossed(12f)) ((ISimPartyMember)p.Member(RegenHealer)!).OnKilled(byEnvironment: false);
                if (p.Crossed(14.5f)) raised = p.Member(OffTank)!.HasStatus(StatusId.Raise);
            },
        });
        Assert.That(raised, Is.False);
    }

    [Test]
    public void FourStartDeadAndAreRaisedWhereTheirRaisersCast([Values] PartyRole player)
    {
        var at = new Dictionary<float, Dictionary<PartyRole, (Vector3 Spot, bool Alive, bool Jailed)>>();
        var run = ScenarioRun.Execute(typeof(UwuP3TitanGaolsScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o => Pin((UwuP3TitanGaolsStateOverrides)o),
            Probe = p =>
            {
                foreach (var time in Times)
                    if (p.Crossed(time))
                        at[time] = PerRole.All.ToDictionary(r => r, r => (p.Member(r)!.Position, p.Member(r).IsAlive(), p.Member(r)!.HasStatus(StatusId.Fetters)));
            },
        });

        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.Multiple(() =>
        {
            foreach (var time in Times)
            foreach (var role in PerRole.All)
            {
                var up = !Suicides.Contains(role) || time >= (role == PhysRangedDps ? LastRaised : Raised);
                Assert.That(at[time][role].Alive, Is.EqualTo(up), $"{role} on its feet at {time}");
            }
            Assert.That(PerRole.All.Where(r => at[Jailed][r].Jailed), Is.EquivalentTo(new[] { RegenHealer, ShieldHealer, CasterDps }));

            Expect(BeforeUpheaval, new(-0.5f, -10.2f), MainTank, RegenHealer, ShieldHealer, CasterDps);
            Expect(FirstLandslideCast, new(-10.2f, 6f), MainTank);
            Expect(FirstLandslideSnaps, new(-12.6f, 1.8f), MainTank);
            Expect(Jailed, new(0f, -7f), CasterDps);
            Expect(Jailed, new(0f, 0f), RegenHealer);
            Expect(Jailed, new(-2.5f, 6.8f), ShieldHealer);
            Expect(Raised, new(-0.5f, -10.2f), OffTank, MeleeDpsA, MeleeDpsB);
            Expect(SecondLandslideSnaps, new(-12.2f, 6.8f), MainTank);
            Expect(SecondLandslideSnaps, new(-8.6f, -9.6f), OffTank);
            Expect(SecondLandslideSnaps, new(-12f, -8.4f), MeleeDpsA);
            Expect(SecondLandslideSnaps, new(-9.6f, -7.5f), MeleeDpsB);
            Expect(LastRaised, new(-6.6f, -11.7f), PhysRangedDps);
        });

        void Expect(float time, Vector2 spot, params PartyRole[] roles)
        {
            foreach (var role in roles)
                Assert.That(Vector3.Distance(at[time][role].Spot, new Vector3(spot.X, 0f, spot.Y)), Is.LessThan(1f), $"{role} at {time}: {at[time][role].Spot}");
        }
    }

    [Test]
    public void ARaisedSeatStayingInFrontOfTitanIsPushedOffByTheSecondLandslide()
        => Gaols(OffTank)
            .FreezeAt(24.6f)
            .ShouldKill(TheEnvironment, OffTank);

    [Test]
    public void MainTankDodgingTheSecondLandslideTowardsTheCentreDies()
        => Gaols(MainTank)
            .TeleportAt(26.5f, to: new(-5f, 1f))
            .ShouldKill(ActionId.Freefire, MainTank);

    [Test]
    public void TheCasterOffTheChainWipesToGraniteImpact()
        => Gaols(CasterDps)
            .TeleportAt(23.8f, to: new(8f, -7f))
            .ShouldKill(ActionId.GraniteImpactLong, PerRole.All);
}
