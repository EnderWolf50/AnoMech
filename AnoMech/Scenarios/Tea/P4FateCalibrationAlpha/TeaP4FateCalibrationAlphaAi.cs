using System;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4FateCalibrationAlpha;

public sealed class TeaP4FateCalibrationAlphaCaviarAi : TeaP4FateCalibrationAlphaAi
{
    public override string Name => "Caviar";
    public override string Group => "TW";
    protected override float SharedSentenceSide => 1f;
}

public class TeaP4FateCalibrationAlphaAi : IScenarioAi<TeaP4FateCalibrationAlphaState>
{
    public virtual string Name => "Tuufless";
    public virtual string Group => "JP";
    protected virtual float SharedSentenceSide => -1f;

    private const float Exact = 0f;
    private const float SafeImageBearing = MathF.PI / 8f;

    private TeaP4FateCalibrationAlphaState state = null!;

    public void Run(TeaP4FateCalibrationAlphaState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0f, AroundPerfectAlexander);
        ai.Move(27.0f, SentenceSpots, Exact);
        if (state.FirstOrderMotion) ai.Jump(37.7f);
        if (state.SecondOrderMotion) ai.Jump(41.8f);
    }

    private static IAiMove AroundPerfectAlexander() => AiMove.Create(
            new Vector2(0f, -7f), new Vector2(0f, 7f), new Vector2(-7f, 0f), new Vector2(7f, 0f),
            new Vector2(-5f, 5f), new Vector2(5f, 5f), new Vector2(-5f, -5f), new Vector2(5f, -5f))
        .NaturalOrder();

    private IAiMove SentenceSpots() => AiMove.Create(
            new Vector2(0f, -18.2f),
            new Vector2(2.2f * SharedSentenceSide, 17.8f),
            new Vector2(-2.4f * SharedSentenceSide, 17.8f), new Vector2(-2.4f * SharedSentenceSide, 18.6f), new Vector2(-3.2f * SharedSentenceSide, 18.2f),
            new Vector2(3.2f * SharedSentenceSide, 17.8f), new Vector2(2.2f * SharedSentenceSide, 18.6f), new Vector2(3.2f * SharedSentenceSide, 18.6f))
        .Assignments(state.BySentence)
        .ApplyPositions(spots => spots.Rotate(state.SafeImage == 2 ? SafeImageBearing : -SafeImageBearing));
}
