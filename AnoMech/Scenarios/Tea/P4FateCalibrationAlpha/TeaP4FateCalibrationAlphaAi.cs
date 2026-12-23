using System;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4FateCalibrationAlpha;

public sealed class TeaP4FateCalibrationAlphaAi : IScenarioAi<TeaP4FateCalibrationAlphaState>
{
    public string Name => "Tuufless";

    private const float Exact = 0f;
    private const float StepLength = 2.9f;
    private const float SafeImageBearing = MathF.PI / 8f;

    private TeaP4FateCalibrationAlphaState state = null!;

    public void Run(TeaP4FateCalibrationAlphaState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0f, AroundPerfectAlexander);
        ai.Move(27.0f, SentenceSpots, Exact);
        if (state.FirstOrderMotion) ai.Move(38.1f, SentenceSpotsOneStepIn, Exact);
        if (state.SecondOrderMotion) ai.Move(42.2f, state.FirstOrderMotion ? SentenceSpots : SentenceSpotsOneStepIn, Exact);
    }

    private static IAiMove AroundPerfectAlexander() => AiMove.Create(
            new Vector2(0f, -7f), new Vector2(0f, 7f), new Vector2(-7f, 0f), new Vector2(7f, 0f),
            new Vector2(-5f, 5f), new Vector2(5f, 5f), new Vector2(-5f, -5f), new Vector2(5f, -5f))
        .NaturalOrder();

    private IAiMove SentenceSpots() => SentenceSpots(stepIn: 0f);

    private IAiMove SentenceSpotsOneStepIn() => SentenceSpots(StepLength);

    private IAiMove SentenceSpots(float stepIn) => AiMove.Create(
            new Vector2(0f, stepIn - 18.2f),
            new Vector2(-2.2f, 17.8f - stepIn),
            new Vector2(2.4f, 17.8f - stepIn), new Vector2(2.4f, 18.6f - stepIn), new Vector2(3.2f, 18.2f - stepIn),
            new Vector2(-3.2f, 17.8f - stepIn), new Vector2(-2.2f, 18.6f - stepIn), new Vector2(-3.2f, 18.6f - stepIn))
        .Assignments(state.BySentence)
        .ApplyPositions(spots => spots.Rotate(state.SafeImage == 2 ? SafeImageBearing : -SafeImageBearing));
}
