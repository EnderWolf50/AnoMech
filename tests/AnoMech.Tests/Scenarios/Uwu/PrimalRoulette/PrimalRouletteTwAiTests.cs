using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.PrimalRoulette;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Everything counts from the end of a summon's cast: 9.9, 30.0 and 50.1.
//  Ifrit: Eruption is baited 4.2 later and lands about 6.9 with the two Crimson Cyclones, Viscous
//   Aetheroplasm bursts 8.5, Hellfire lands 15.
//  Garuda: Wicked Wheel lands 6.9, Viscous 8.4, Wicked Tornado 9.2, Aerial Blast 14, Feather Rain
//   is targeted 19.3 and lands 21.5.
//  Titan: Weight of the Land is baited 2.1, 5.1 and 8.1 and lands 2.7 later, Viscous 8.4, Earthen Fury 14.
public class PrimalRouletteTwAiTests
{
    private static readonly Vector2 TwoMarker = new(0f, -18f);
    private static readonly Vector2 ThreeMarker = new(12.73f, -12.73f);
    private static readonly Vector2 BetweenTwoAndThree = new(6.9f, -16.6f);
    private static readonly Vector2 NorthOfA = new(0f, -11.5f);
    private static readonly Vector2 AMarker = new(0f, -5.5f);

    private static NegativeRun<PrimalRouletteScenario> Roulette(PartyRole player, PrimalOrder order, ViscousTurn viscous = ViscousTurn.None)
        => Negative<PrimalRouletteScenario>(player).Overrides<PrimalRouletteStateOverrides>(o =>
        {
            o.Order = order;
            o.PlayerViscous = viscous;
        });

    private static ScenarioRun Run(PartyRole player, PrimalOrder order, ViscousTurn viscous, Action<ScenarioProbe>? probe = null)
        => ScenarioRun.Execute(typeof(PrimalRouletteScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            Probe = probe,
            Overrides = o =>
            {
                ((PrimalRouletteStateOverrides)o).Order = order;
                ((PrimalRouletteStateOverrides)o).PlayerViscous = viscous;
            },
        });

    private static (float Time, Vector2 Spot)[] Spots(PrimalOrder order) => order switch
    {
        PrimalOrder.IfritGarudaTitan =>
        [
            (14f, TwoMarker), (16.7f, ThreeMarker), (18.4f, ThreeMarker), (25f, ThreeMarker),
            (36.8f, NorthOfA), (38.4f, AMarker), (49.3f, AMarker), (52.2f, TwoMarker),
            (54.8f, BetweenTwoAndThree), (57.8f, TwoMarker), (60.8f, BetweenTwoAndThree),
        ],
        PrimalOrder.GarudaIfritTitan =>
        [
            (16.7f, NorthOfA), (18.4f, AMarker), (29.2f, AMarker), (32f, TwoMarker),
            (34.2f, TwoMarker), (36.8f, ThreeMarker), (52.2f, ThreeMarker),
            (54.8f, BetweenTwoAndThree), (57.8f, ThreeMarker), (60.8f, BetweenTwoAndThree),
        ],
        _ =>
        [
            (12f, TwoMarker), (14.6f, BetweenTwoAndThree), (17.6f, TwoMarker), (20.6f, BetweenTwoAndThree),
            (34.2f, TwoMarker), (36.8f, ThreeMarker), (56.9f, NorthOfA), (58.4f, AMarker), (69.4f, AMarker), (71.8f, TwoMarker),
        ],
    };

    [Test]
    public void ThePartyMovesAsTheGuideShows([Values] PartyRole player,
        [Values(PrimalOrder.IfritGarudaTitan, PrimalOrder.GarudaIfritTitan, PrimalOrder.TitanIfritGaruda)] PrimalOrder order,
        [Values(ViscousTurn.First, ViscousTurn.None)] ViscousTurn viscous)
    {
        var misplaced = new List<string>();
        var run = Run(player, order, viscous, p =>
        {
            foreach (var (time, spot) in Spots(order))
                if (p.Crossed(time))
                    foreach (var role in PerRole.All)
                        if (p.Member(role) is { } member && Vector2.Distance(new(member.Position.X, member.Position.Z), spot) is var off and > 0.5f)
                            misplaced.Add($"{role} at {time}: {off:F1}y off");
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(misplaced, Is.Empty);
    }

    [Test]
    public void ThreePlayersCarryViscousAndThePlayerTheChosenOne([Values] PartyRole player, [Values] ViscousTurn viscous)
    {
        var remaining = new Dictionary<PartyRole, float>();
        var run = Run(player, PrimalOrder.Random, viscous, p =>
        {
            if (!p.Crossed(7f)) return;
            foreach (var role in PerRole.All)
                foreach (var status in p.Member(role)?.ActiveStatusSnapshot ?? [])
                    if (status.StatusId == StatusId.ViscousAetheroplasm) remaining[role] = status.RemainingTime;
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(remaining.Values.Order().ToArray(), Is.EqualTo(new[] { 11.4f, 31.4f, 51.4f }).Within(0.1f));
        if (viscous == ViscousTurn.Random) return;
        Assert.That(remaining.TryGetValue(player, out var mine) ? mine : 0f, Is.EqualTo(viscous switch
        {
            ViscousTurn.First => 11.4f,
            ViscousTurn.Second => 31.4f,
            ViscousTurn.Third => 51.4f,
            _ => 0f,
        }).Within(0.1f));
    }

    // Seven are left in the stack.
    [TestCase(PrimalOrder.IfritGarudaTitan, 18.2f)]
    [TestCase(PrimalOrder.GarudaIfritTitan, 38.2f)]
    [TestCase(PrimalOrder.TitanIfritGaruda, 58.2f)]
    public void LeavingAViscousStackKillsSomeone(PrimalOrder order, float at)
        => Roulette(CasterDps, order)
            .TeleportAt(at, to: order == PrimalOrder.TitanIfritGaruda ? new(0f, 4f) : new(-12.73f, 12.73f))
            .ShouldKillSomeone(ActionId.ViscousAetheroplasmEffect);

    // A corner the dashes spare, but the bait put Eruption on it.
    [Test]
    public void StayingWhereEruptionWasBaitedDies()
        => Roulette(CasterDps, PrimalOrder.IfritGarudaTitan)
            .TeleportAt(13.5f, to: new(-13.4f, 13.4f))
            .ShouldKill(ActionId.EruptionPuddle, CasterDps);

    [TestCase(0f, 5f)]
    [TestCase(5f, 0f)]
    [TestCase(0f, -18f)]
    [TestCase(0f, -9f)]
    public void StandingInACrimsonCycloneDies(float x, float z)
        => Roulette(CasterDps, PrimalOrder.IfritGarudaTitan)
            .TeleportAt(16.4f, to: new(x, z))
            .ShouldKill(ActionId.CrimsonCyclone, CasterDps);

    [Test]
    public void SteppingInBeforeWickedWheelEndsDies()
        => Roulette(CasterDps, PrimalOrder.GarudaIfritTitan)
            .TeleportAt(16f, to: new(0f, -8f))
            .ShouldKill(ActionId.WickedWheelAwaken, CasterDps);

    [Test]
    public void StayingOutsideDiesToWickedTornado()
        => Roulette(CasterDps, PrimalOrder.GarudaIfritTitan)
            .TeleportAt(18.7f, to: new(0f, -7.6f))
            .ShouldKill(ActionId.WickedTornado, CasterDps);

    [TestCase(PrimalOrder.GarudaIfritTitan, 26f)]
    [TestCase(PrimalOrder.TitanIfritGaruda, 66f)]
    public void StayingAtAAfterTheCryDiesToFeatherRain(PrimalOrder order, float at)
    {
        var deaths = 0;
        for (var seed = 0; seed < 12; seed++)
        {
            var run = ScenarioRun.Execute(typeof(PrimalRouletteScenario), 0, seed, new ScenarioRunOptions
            {
                PlayerRole = CasterDps,
                WriteArtifactsOnFailure = false,
                Overrides = o => ((PrimalRouletteStateOverrides)o).Order = order,
                Takeovers = [new Takeover(at, null)],
            });
            if (run.Deaths.Any(d => d.Role == CasterDps && d.ActionId == ActionId.FeatherRain)) deaths++;
        }
        Assert.That(deaths, Is.EqualTo(12), "the whole party was stacked where the feathers fall");
    }

    [Test]
    public void StayingInWeightOfTheLandDies()
        => Roulette(CasterDps, PrimalOrder.TitanIfritGaruda)
            .FreezeAt(12f)
            .ShouldKill(ActionId.WeightOfTheLand, CasterDps);

    // A step too far: 3 is out of the second wave's reach, but the stack is on 2.
    [Test]
    public void RunningOnToTheOtherMarkBreaksTheStack()
        => Roulette(CasterDps, PrimalOrder.TitanIfritGaruda)
            .TeleportAt(17f, to: new(12.73f, -12.73f))
            .ShouldKillSomeone(ActionId.ViscousAetheroplasmEffect);
}
