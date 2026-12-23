using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4FateCalibrationBeta;

// The dark beacon on B, the far tether's dark on 3, the untethered dark just inside B, everyone else on 4.
public sealed class TeaP4FateCalibrationBetaCaviarAi : TeaP4FateCalibrationBetaAi
{
    public override string Name => "Caviar";

    protected override Vector2?[] MarchSpots =>
    [
        new(16.7f, 0.1f), new(-8f, -17.3f),
        new(15.25f, 0.2f), new(15.9f, -2.1f),
        new(15.5f, -1.6f), new(15.2f, -2.2f),
        new(15.2f, 1.8f), new(16.2f, -1.6f),
    ];

    protected override Vector2?[] SentenceAndJumpSpots =>
    [
        new(16.7f, 0.1f), new(-2.1f, -14.9f),
        new(-18.7f, 0f), new(-1.5f, -14.5f),
        new(-0.9f, -14.1f), new(-0.9f, -14.9f),
        new(0.5f, 18.5f), new(-2.1f, -14.1f),
    ];
}

public class TeaP4FateCalibrationBetaAi : IScenarioAi<TeaP4FateCalibrationBetaState>
{
    public virtual string Name => "Tuufless";

    // Both in BetaFate's order.
    protected virtual Vector2?[] MarchSpots =>
    [
        new(14f, 0f), new(-8f, -16f),
        new(11f, 0f), new(11.2f, -2.2f),
        new(11f, -2f), new(11.4f, -1.8f),
        new(11f, 2f), new(11.6f, -2.4f),
    ];

    protected virtual Vector2?[] SentenceAndJumpSpots =>
    [
        new(18.5f, 0f), new(-5.8f, -14.6f),
        new(-18.5f, 0f), new(-5.2f, -14f),
        new(-5.6f, -13.2f), new(-4.8f, -13.4f),
        new(0f, 18.5f), new(-4.4f, -14.2f),
    ];

    private const float Exact = 0f;
    private const float InsideTheRing = 0.84f;

    private TeaP4FateCalibrationBetaState state = null!;

    public void Run(TeaP4FateCalibrationBetaState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0f, AroundPerfectAlexander);
        ai.Move(36.5f, ToTheMarch, Exact, arrivalTime: 46f);
        ai.Move(54.5f, SharedSentenceNorthAndJumpsToTheEdges, Exact);
        ai.Move(58.6f, state.Stack ? LightsMidAndDarksSouth : SpreadInACircle, Exact);
        ai.Move(63.8f, IntoTheRadiantAlexander);
    }

    private static IAiMove AroundPerfectAlexander() => AiMove.Create(
            new Vector2(0f, -7f), new Vector2(0f, 7f), new Vector2(-7f, 0f), new Vector2(7f, 0f),
            new Vector2(-5f, 5f), new Vector2(5f, 5f), new Vector2(-5f, -5f), new Vector2(5f, -5f))
        .NaturalOrder();

    private IAiMove ToTheMarch() => AiMove.Create(MarchSpots).Assignments(state.ByFate);

    private IAiMove SharedSentenceNorthAndJumpsToTheEdges() => AiMove.Create(SentenceAndJumpSpots).Assignments(state.ByFate);

    private IAiMove LightsMidAndDarksSouth() => AiMove.Create(
            new Vector2(0f, 9f), new Vector2(0f, -3f),
            new Vector2(-1f, 9f), new Vector2(-1f, -3f),
            new Vector2(1f, 9f), new Vector2(1f, -3f),
            new Vector2(0f, 10f), new Vector2(0f, -4f))
        .Assignments(state.ByFate);

    private IAiMove SpreadInACircle() => AiMove.Create(
            new Vector2(10.5f, 0f), new Vector2(-7.4f, -7.4f),
            new Vector2(-10.5f, 0f), new Vector2(0f, -10.5f),
            new Vector2(7.4f, 7.4f), new Vector2(7.4f, -7.4f),
            new Vector2(0f, 10.5f), new Vector2(-7.4f, 7.4f))
        .Assignments(state.ByFate);

    private IAiMove IntoTheRadiantAlexander()
    {
        var alexander = state.RadiantAlexander?.Position ?? Vector3.Zero;
        return AiMove.All(new Vector2(alexander.X, alexander.Z) * InsideTheRing);
    }
}
