using System;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.I1LimitCut;

public sealed class TeaI1LimitCut1211Ai : IScenarioAi<TeaI1LimitCutState>
{
    public string Name => "1211";
    public string Group => "TW";

    private const float Exact = 0f;
    private const float EvenInsideCruiseChaser = 3.5f;

    private static readonly int[] Everyone = [1, 2, 3, 4, 5, 6, 7, 8];

    private TeaI1LimitCutState state = null!;
    private SimWorld world = null!;

    public void Run(TeaI1LimitCutState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, StackInCentre);
        ai.Move(6.27f, LeanTowardsFirstBlast);
        ai.Move(8.49f, MoveOntoFirstBlast, arrivalTime: 10.69f);

        ai.Kbi(10.64f, [Number(1)]);
        ai.Move(10.69f, OneTakesSecondBlast, Exact, arrivalTime: 12.40f);
        ai.Move(10.69f, TwoTakesSecondBlast, Exact, arrivalTime: 12.40f);
        ai.Move(10.69f, RestPassSecondBlast, arrivalTime: 12.90f);
        ai.Kbi(12.14f, [Number(2)]);
        world.Events.Add(12.45f, () => FaceOutward(1));
        ai.Move(12.70f, () => LineUpInsideCruiseChaser(2), Exact);
        ai.Move(12.90f, RestReachThirdBlast, arrivalTime: 13.64f);
        world.Events.Add(13.90f, () => FaceCruiseChaser(2));
        ai.Move(13.66f, RestReachFourthBlast, arrivalTime: 15.05f);
        ai.Move(14.00f, OneClearsTheCharge, arrivalTime: 15.05f);

        ai.Move(15.07f, ThreeTakesFourthBlast, Exact, arrivalTime: 16.90f);
        ai.Move(15.07f, FourTakesFourthBlast, Exact, arrivalTime: 16.90f);
        ai.Move(15.07f, LastFourWaitOnFourthBlast, arrivalTime: 17.10f);
        ai.Kbi(15.31f, [Number(3)]);
        ai.Move(15.20f, OneFollows, arrivalTime: 17.16f);
        ai.Move(15.50f, TwoFollows, arrivalTime: 17.16f);
        ai.Kbi(16.80f, [Number(4)]);
        world.Events.Add(17.00f, () => FaceOutward(3));
        ai.Move(17.18f, OneAndTwoRejoinOnFourthBlast, arrivalTime: 18.31f);
        ai.Move(17.30f, () => LineUpInsideCruiseChaser(4), Exact);
        world.Events.Add(18.50f, () => FaceCruiseChaser(4));
        ai.Move(18.33f, AllButThreeAndFourReachSixthBlast, arrivalTime: 19.70f);

        ai.Move(19.80f, FiveTakesSixthBlast, Exact, arrivalTime: 21.60f);
        ai.Move(19.80f, SixTakesSixthBlast, Exact, arrivalTime: 21.60f);
        ai.Move(19.80f, OthersPassSixthBlast, arrivalTime: 21.68f);
        ai.Kbi(19.95f, [Number(5)]);
        ai.Move(20.00f, ThreeAndFourFollow, arrivalTime: 21.90f);
        ai.Kbi(21.42f, [Number(6)]);
        world.Events.Add(21.65f, () => FaceOutward(5));
        ai.Move(21.95f, () => LineUpInsideCruiseChaser(6), Exact);
        ai.Move(21.95f, FirstFourLeaveSixthBlast, arrivalTime: 24.10f);
        ai.Move(21.70f, SevenTakesSeventhBlast, Exact, arrivalTime: 24.10f);
        ai.Move(21.70f, EightTakesSeventhBlast, Exact, arrivalTime: 24.10f);
        world.Events.Add(23.20f, () => FaceCruiseChaser(6));
        ai.Move(23.30f, FiveClearsTheCharge, arrivalTime: 24.42f);

        ai.Move(24.44f, FirstFourPassSeventhBlast, arrivalTime: 26.07f);
        ai.Kbi(24.58f, [Number(7)]);
        ai.Move(24.60f, FiveFollows, arrivalTime: 27.58f);
        ai.Move(24.80f, SixStaysBehindSeventhBlast, arrivalTime: 26.50f);
        ai.Kbi(26.05f, [Number(8)]);
        world.Events.Add(26.30f, () => FaceOutward(7));
        ai.Move(26.65f, () => LineUpInsideCruiseChaser(8), Exact);
        world.Events.Add(27.80f, () => FaceCruiseChaser(8));
        ai.Move(29.25f, StackInCentre);
    }

    private static IAiMove StackInCentre() => AiMove.All(Vector2.Zero);

    private IAiMove LeanTowardsFirstBlast() => Go(new(-0.4f, -0.8f), Everyone);

    private IAiMove MoveOntoFirstBlast() => Go(new(3.8f, -9.8f), Everyone);

    private IAiMove OneTakesSecondBlast() => Go(new(13.4f, -13.4f), 1);

    private IAiMove TwoTakesSecondBlast() => Go(new(9.5f, -9.5f), 2);

    private IAiMove RestPassSecondBlast() => Go(new(11.8f, -4.6f), 3, 4, 5, 6, 7, 8);

    private IAiMove RestReachThirdBlast() => Go(new(13.5f, -2.0f), 3, 4, 5, 6, 7, 8);

    private IAiMove RestReachFourthBlast() => Go(new(11.9f, 6.8f), 3, 4, 5, 6, 7, 8);

    private IAiMove OneClearsTheCharge() => Go(new(15.1f, -11.3f), 1);

    private IAiMove ThreeTakesFourthBlast() => Go(new(13.4f, 13.4f), 3);

    private IAiMove FourTakesFourthBlast() => Go(new(9.8f, 9.6f), 4);

    private IAiMove LastFourWaitOnFourthBlast() => Go(new(10.3f, 8.8f), 5, 6, 7, 8);

    private IAiMove OneFollows() => Go(new(14.3f, 0.8f), 1);

    private IAiMove TwoFollows() => Go(new(13.0f, -1.9f), 2);

    private IAiMove OneAndTwoRejoinOnFourthBlast() => Go(new(10.3f, 8.9f), 1, 2);

    private IAiMove AllButThreeAndFourReachSixthBlast() => Go(new(2.4f, 13.4f), 1, 2, 5, 6, 7, 8);

    private IAiMove FiveTakesSixthBlast() => Go(new(0f, 19.0f), 5);

    private IAiMove SixTakesSixthBlast() => Go(new(0f, 13.6f), 6);

    private IAiMove OthersPassSixthBlast() => Go(new(-5.2f, 12.8f), 1, 2, 7, 8);

    private IAiMove ThreeAndFourFollow() => Go(new(3.6f, 13.2f), 3, 4);

    private IAiMove FirstFourLeaveSixthBlast() => Go(new(-9.8f, 10.2f), 1, 2, 3, 4);

    private IAiMove SevenTakesSeventhBlast() => Go(new(-13.4f, 13.4f), 7);

    private IAiMove EightTakesSeventhBlast() => Go(new(-9.5f, 9.7f), 8);

    private IAiMove FiveClearsTheCharge() => Go(new(-4.4f, 18.3f), 5);

    private IAiMove FirstFourPassSeventhBlast() => Go(new(-14.2f, 3.0f), 1, 2, 3, 4);

    private IAiMove FiveFollows() => Go(new(-13.0f, 3.5f), 5);

    private IAiMove SixStaysBehindSeventhBlast() => Go(new(-3.0f, 16.6f), 6);

    private IAiMove Go(Vector2 spot, params int[] numbers)
    {
        var coords = new Vector2?[8];
        foreach (var number in numbers) coords[number - 1] = spot;
        return AiMove.Create(coords).Assignments(state.Numbers).ApplyPositions(p => p.Rotate(float.DegreesToRadians(StartingSideHeading())));
    }

    private IAiMove LineUpInsideCruiseChaser(int even)
    {
        if (state.Objects.CruiseChaser is not { } cruiseChaser) return AiMove.Single(Number(even), null);
        var at = Flat(cruiseChaser.Position);
        return AiMove.Single(Number(even), at.Length() <= EvenInsideCruiseChaser ? null : at - Vector2.Normalize(at) * EvenInsideCruiseChaser);
    }

    private void FaceOutward(int number)
    {
        if (Bot(number) is { } member) member.Face(member.Position * 2f);
    }

    private void FaceCruiseChaser(int number)
    {
        if (Bot(number) is { } member && state.Objects.CruiseChaser is { } cruiseChaser) member.Face(cruiseChaser.Position);
    }

    private PartyRole Number(int number) => state.Numbers[number - 1];

    private SimCharacter? Bot(int number)
        => world.Party.Get(Number(number)) is { } member && member.IsAlive() && world.Party.IsBotDriven(member) ? member : null;

    private float StartingSideHeading() => state.FirstBlasterAxis switch { 0 => 0f, 1 => 45f, 2 => 90f, _ => 315f };

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);
}
