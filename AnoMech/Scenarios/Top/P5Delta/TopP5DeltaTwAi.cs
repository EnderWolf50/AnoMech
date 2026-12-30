using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants.Geometry;

namespace AnoMech.Scenarios.Top.P5Delta;

public sealed class TopP5DeltaTwAi : IScenarioAi<TopP5DeltaState>
{
    public string Name => "Moogle: green tethers to the beetle, blue to Final Omega, outer pairs swap";
    public string Group => "TW";

    private static readonly int[] ArmsByTether = [4, 5, 2, 3, 0, 1];

    private TopP5DeltaState state = null!;

    private Direction EyeAsNorth => state.EyeSpawn == NorthSouth.North ? Direction.N : Direction.S;
    private int SafeFromFinalOmega => -state.OmegaMonitorSide.Mul;
    private int SafeFromBeetle => state.SwivelCannonSide.Mul;

    public void Run(TopP5DeltaState s, SimWorld world)
    {
        state = s;
        var ai = new AiManager(world);
        ai.Move(0.5f, InitialPositions);
        ai.Move(13f, TetherLines);
        ai.Move(21f, OuterPairsSwap);
        ai.Move(24f, GreenPairsMeet);
        ai.Move(28.8f, BluePairsMeet);
        ai.Move(31.2f, BaitArms);
        ai.Move(36.2f, StackAndMonitors, 0);
        ai.Move(40f, TurnMonitor, 0);
        ai.Move(46f, HelloWorldSpots);
        ai.Move(48.5f, BreakOuterGreenTether);
        ai.Move(56.5f, ReturnToMiddle);
        ai.Move(61f, BreakInnerGreenTether);
    }

    private IAiMove InitialPositions()
        => AiMove.Create(
            new(-2.10f, -5.08f),
            new(2.10f, -5.08f),
            new(-0.7f, 5.7f),
            new(-0.7f, 6.5f),
            new(-0.7f, 7.3f),
            new(0.7f, 5.7f),
            new(0.7f, 6.5f),
            new(0.7f, 7.3f)
        ).NaturalOrder();

    private IAiMove TetherLines()
        => AiMove.Create(
            new(9f, -7.5f),
            new(9f, 7.5f),
            new(13f, -3.2f),
            new(13f, 3.2f),
            new(-7.5f, -10f),
            new(-7.5f, 10f),
            new(-12.3f, -9.8f),
            new(-12.3f, 9.8f)
        )
        .Assignments(state.TetherOrder)
        .ApplyPositions(EyeAsNorth.Apply);

    private IAiMove OuterPairsSwap()
        => AiMove.Create(
            null, null,
            new(13f, -3.2f),
            new(13f, 3.2f),
            null, null,
            new(-12.3f, -9.8f),
            new(-12.3f, 9.8f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(OuterPairs)
        .ApplyPositions(EyeAsNorth.Apply);

    private IAiMove GreenPairsMeet()
        => AiMove.Create(
            null, null, null, null,
            new(-9.5f, -10.3f),
            new(-9.5f, 10.3f),
            new(-9.5f, -10.3f),
            new(-9.5f, 10.3f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(OuterPairs)
        .ApplyPositions(EyeAsNorth.Apply);

    private IAiMove BluePairsMeet()
        => AiMove.Create(
            new(10.5f, -2.8f),
            new(10.5f, 2.8f),
            new(10.5f, -2.8f),
            new(10.5f, 2.8f),
            null, null, null, null
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(OuterPairs)
        .ApplyPositions(EyeAsNorth.Apply);

    private IAiMove BaitArms()
        => AiMove.Create([new(2f, -3.4f), new(2f, 3.4f), .. ArmsByTether.Select(BesideArm)])
        .Assignments(state.TetherOrder)
        .ApplySwaps(OuterPairs)
        .ApplyPositions(EyeAsNorth.Apply);

    private Vector2? BesideArm(int arm)
        => ArmUnitPlacements[arm].MoveForward(0.5f).RotateAroundOrigin(0.15f * RotationOf(arm).Mul).Position2;

    private ArmRotation RotationOf(int arm)
        => state.ArmRotations[state.EyeSpawn == NorthSouth.North ? arm : arm ^ 1];

    private IAiMove StackAndMonitors()
        => AiMove.Create(
            new(1.4f, 1.6f * SafeFromFinalOmega),
            new(1.4f, 1.6f * SafeFromFinalOmega),
            new(1.4f, 1.6f * SafeFromFinalOmega),
            new(1.4f, 1.6f * SafeFromFinalOmega),
            new(0f, -14.5f),
            new(0f, 14.5f),
            new(-9.2f, -10.8f),
            new(-9.2f, 10.8f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(OuterPairs)
        .ApplyPositions(FarthestOutWithTheMonitor, BesideFinalOmegaAfterBeyondDefense, EyeAsNorth.Apply);

    private IAiMove TurnMonitor()
        => AiMove.Single(state.PlayerMonitorRole, new(1.4f, 1.6f * SafeFromFinalOmega))
            .ApplyPositions(FarthestOutWithTheMonitor, BesideFinalOmegaAfterBeyondDefense, MonitorTowardTheGreens, EyeAsNorth.Apply);

    private void FarthestOutWithTheMonitor(IAiPositions move)
        => move.AddY(state.PlayerMonitorRole, 2.4f * SafeFromFinalOmega);

    private void BesideFinalOmegaAfterBeyondDefense(IAiPositions move)
    {
        if (state.BeyondDefenseTarget is not { } target) return;
        move.AddX(target, 13f);
        if (target == state.PlayerMonitorRole) move.AddY(target, 2.4f * SafeFromFinalOmega);
    }

    private void MonitorTowardTheGreens(IAiPositions move)
        => move.AddX(state.PlayerMonitorRole, -1.2f * state.PlayerMonitorSide.Mul * SafeFromFinalOmega);

    private IAiMove HelloWorldSpots()
        => InTheSafeHalf(
            new(0f, 6.4f),
            new(0f, 18.2f),
            new(11.6f, 13.8f),
            new(12.2f, 14.4f),
            new(15.4f, 10.6f),
            new(-18f, 2.2f),
            new(-10f, 8.6f),
            null);

    private IAiMove BreakOuterGreenTether()
        => InTheSafeHalf(null, null, null, null, null, null, null, new(-13.4f, 12.3f));

    private IAiMove ReturnToMiddle()
        => InTheSafeHalf(
            new(-0.7f, 5.7f),
            new(-0.7f, 6.5f),
            new(-0.7f, 7.3f),
            new(0.7f, 5.7f),
            new(8f, 5f),
            new(-9f, 2f),
            new(0.7f, 6.5f),
            new(0.7f, 7.3f));

    private IAiMove BreakInnerGreenTether()
        => InTheSafeHalf(null, null, null, null, new(4f, 4f), new(-4f, 4f), null, null);

    private IAiMove InTheSafeHalf(params Vector2?[] nearFarIdlesInnerGreensOuterGreens)
        => AiMove.Create(nearFarIdlesInnerGreensOuterGreens)
            .Assignments(WorldsIdlesThenGreensSafeFirst())
            .ApplyPositions(move => move.MultiplyY(SafeFromBeetle), EyeAsNorth.Apply);

    private List<PartyRole> WorldsIdlesThenGreensSafeFirst()
    {
        PartyRole[] worlds = [state.NearWorldRole, state.FarWorldRole];
        var greens = state.TetherOrder.Skip(4).ToArray();
        if (GreensShareAColour) (greens[2], greens[3]) = (greens[3], greens[2]);
        var safe = SafeFromBeetle > 0 ? 1 : 0;
        return [.. worlds, .. state.TetherOrder.Take(4).Except(worlds), greens[safe], greens[1 - safe], greens[2 + safe], greens[3 - safe]];
    }

    private bool BluesShareAColour => state.FistColors[0] == state.FistColors[2];
    private bool GreensShareAColour => state.FistColors[4] == state.FistColors[6];

    private void OuterPairs(IAiRoles roles)
    {
        if (BluesShareAColour) roles.ByPosition(2, 3);
        if (GreensShareAColour) roles.ByPosition(6, 7);
    }
}
