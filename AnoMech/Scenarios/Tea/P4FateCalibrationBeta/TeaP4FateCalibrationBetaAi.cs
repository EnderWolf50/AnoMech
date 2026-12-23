using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4FateCalibrationBeta;

public sealed class TeaP4FateCalibrationBetaAi : IScenarioAi<TeaP4FateCalibrationBetaState>
{
    public string Name => "Tuufless";

    private const float Exact = 0f;
    private const float InsideTheRing = 0.84f;

    private TeaP4FateCalibrationBetaState state = null!;

    public void Run(TeaP4FateCalibrationBetaState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0f, AroundPerfectAlexander);
        ai.Move(36.5f, MarchSpots, Exact, arrivalTime: 46f);
        ai.Move(54.5f, SharedSentenceNorthAndJumpsToTheEdges, Exact);
        ai.Move(58.6f, state.Stack ? LightsMidAndDarksSouth : SpreadInACircle, Exact);
        ai.Move(63.8f, IntoTheRadiantAlexander);
    }

    private static IAiMove AroundPerfectAlexander() => AiMove.Create(
            new Vector2(0f, -7f), new Vector2(0f, 7f), new Vector2(-7f, 0f), new Vector2(7f, 0f),
            new Vector2(-5f, 5f), new Vector2(5f, 5f), new Vector2(-5f, -5f), new Vector2(5f, -5f))
        .NaturalOrder();

    private IAiMove MarchSpots() => AiMove.Create(
            new Vector2(14f, 0f), new Vector2(-8f, -16f),
            new Vector2(11f, 0f), new Vector2(11.2f, -2.2f),
            new Vector2(11f, -2f), new Vector2(11.4f, -1.8f),
            new Vector2(11f, 2f), new Vector2(11.6f, -2.4f))
        .Assignments(state.ByFate);

    private IAiMove SharedSentenceNorthAndJumpsToTheEdges() => AiMove.Create(
            new Vector2(18.5f, 0f), new Vector2(-5.8f, -14.6f),
            new Vector2(-18.5f, 0f), new Vector2(-5.2f, -14f),
            new Vector2(-5.6f, -13.2f), new Vector2(-4.8f, -13.4f),
            new Vector2(0f, 18.5f), new Vector2(-4.4f, -14.2f))
        .Assignments(state.ByFate);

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
