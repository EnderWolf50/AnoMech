using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4FateCalibrationBeta;

// The light beacon at the edge past A and the dark beacon at the edge on B, with the far tether's dark by 3,
// the untethered dark just inside B and everyone else by 4. The regen healer takes the middle of the spread.
public sealed class TeaP4FateCalibrationBetaCaviarAi : TeaP4FateCalibrationBetaAi
{
    public override string Name => "Caviar";
    public override string Group => "TW";

    protected override Vector2?[] MarchSpots =>
    [
        new(18.5f, 0f), new(-2.9f, -18.5f),
        new(17f, 0f), new(16.6f, -2.1f),
        new(16.4f, -1.8f), new(16.1f, -2.1f),
        new(16.7f, 1.7f), new(16.3f, -1.5f),
    ];

    protected override Vector2?[] SentenceAndJumpSpots =>
    [
        new(18.5f, 0f), new(-0.6f, -17.9f),
        new(-17.4f, 0f), new(0f, -17.6f),
        new(0.6f, -17.2f), new(0.6f, -17.9f),
        new(0.2f, 17.4f), new(-0.6f, -17.2f),
    ];

    protected override Vector2?[] StackSpots =>
    [
        new(0f, 7.2f), new(0f, -7.2f),
        new(-1f, 7.2f), new(-1f, -7.2f),
        new(1f, 7.2f), new(1f, -7.2f),
        new(0f, 8.2f), new(0f, -8.2f),
    ];

    protected override Vector2?[] SpreadSpots
    {
        get
        {
            var spots = base.SpreadSpots;
            spots[(int)State.Fates[PartyRole.RegenHealer]] = Vector2.Zero;
            return spots;
        }
    }
}

public class TeaP4FateCalibrationBetaAi : IScenarioAi<TeaP4FateCalibrationBetaState>
{
    public virtual string Name => "Tuufless";
    public virtual string Group => "JP";

    // All in BetaFate's order.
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

    protected virtual Vector2?[] StackSpots =>
    [
        new(0f, 9f), new(0f, -3f),
        new(-1f, 9f), new(-1f, -3f),
        new(1f, 9f), new(1f, -3f),
        new(0f, 10f), new(0f, -4f),
    ];

    protected virtual Vector2?[] SpreadSpots =>
    [
        new(10.5f, 0f), new(-7.4f, -7.4f),
        new(-10.5f, 0f), new(0f, -10.5f),
        new(7.4f, 7.4f), new(7.4f, -7.4f),
        new(0f, 10.5f), new(-7.4f, 7.4f),
    ];

    private const float Exact = 0f;
    private const float InsideTheRing = 0.84f;

    protected TeaP4FateCalibrationBetaState State { get; private set; } = null!;

    public void Run(TeaP4FateCalibrationBetaState stateParam, SimWorld world)
    {
        State = stateParam;
        var ai = new AiManager(world);

        ai.Move(0f, AroundPerfectAlexander);
        ai.Move(36.5f, ToTheMarch, Exact, arrivalTime: 46f);
        ai.Move(54.5f, SharedSentenceNorthAndJumpsToTheEdges, Exact);
        ai.Move(58.6f, State.Stack ? LightsNorthAndDarksSouth : Spread, Exact);
        ai.Move(63.8f, IntoTheRadiantAlexander);
    }

    private static IAiMove AroundPerfectAlexander() => AiMove.Create(
            new Vector2(0f, -7f), new Vector2(0f, 7f), new Vector2(-7f, 0f), new Vector2(7f, 0f),
            new Vector2(-5f, 5f), new Vector2(5f, 5f), new Vector2(-5f, -5f), new Vector2(5f, -5f))
        .NaturalOrder();

    private IAiMove ToTheMarch() => AiMove.Create(MarchSpots).Assignments(State.ByFate);

    private IAiMove SharedSentenceNorthAndJumpsToTheEdges() => AiMove.Create(SentenceAndJumpSpots).Assignments(State.ByFate);

    private IAiMove LightsNorthAndDarksSouth() => AiMove.Create(StackSpots).Assignments(State.ByFate);

    private IAiMove Spread() => AiMove.Create(SpreadSpots).Assignments(State.ByFate);

    private IAiMove IntoTheRadiantAlexander()
    {
        var alexander = State.RadiantAlexander?.Position ?? Vector3.Zero;
        return AiMove.All(new Vector2(alexander.X, alexander.Z) * InsideTheRing);
    }
}
