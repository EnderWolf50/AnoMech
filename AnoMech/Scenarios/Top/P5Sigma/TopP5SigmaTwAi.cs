using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P5Sigma;

public sealed class TopP5SigmaTwAi : TopP5SigmaTuuflessAi
{
    private const int Attackers = 4;
    private const float KnockbackStartOverTowerDistance = 0.1f;

    public override string Name => "Moogle: line up O X triangle square; half a turn clockwise, then the neighbouring pair tower, else the solo; Attack 1-3 with Omega-F";
    public override string Group => "TW";

    protected override IAiMove Lineup()
    {
        return AiMove.Create(
            new(-2, -17), new(-2, -13),
            new(6, -17), new(6, -13),
            new(-6, -17), new(-6, -13),
            new(2, -17), new(2, -13)
        )
        .Assignments(state.Order.List)
        .ApplyPositions(state.NewNorthA.Apply);
    }

    protected override IAiMove KnockbackPrePosition()
    {
        return AiMove.Create(
            new(4.2f, -10.2f),
            new(10.2f, -4.2f),
            new(10.2f, 4.2f),
            new(4.2f, 10.2f),
            new(-4.2f, 10.2f),
            new(-10.2f, 4.2f),
            new(-10.2f, -4.2f),
            new(-4.2f, -10.2f)
        )
        .Assignments(WaveCannonAssignments())
        .ApplyPositions(state.NewNorthA.Apply);
    }

    protected override IAiMove KnockbackPosition() => NeighbouringTowers(KnockbackStartOverTowerDistance);

    protected override IAiMove TowerPositions() => NeighbouringTowers(1f);

    private IAiMove NeighbouringTowers(float distance)
    {
        return (state.GlitchType == GlitchType.Mid
                    ? AiMove.Create(
                        new(-6.5f, -15.7f),
                        new(15.7f, 6.5f),
                        new(6.5f, 15.7f),
                        new(15.7f, 6.5f),
                        new(-15.7f, 6.5f),
                        new(-6.5f, 15.7f),
                        new(-15.7f, 6.5f),
                        new(6.5f, -15.7f)
                    )
                    : AiMove.Create(
                        new(1f, -19f),
                        new(19f, -1f),
                        new(13.7f, 13.1f),
                        new(13.1f, 13.7f),
                        new(-13.1f, 13.7f),
                        new(-13.7f, 13.1f),
                        new(-19f, -1f),
                        new(-1f, -19f)
                    )
               )
               .Assignments(WaveCannonAssignments())
               .ApplySwaps(FromTheTowersNorth)
               .ApplyPositions(move => move.Multiply(distance), state.AdjustedNorthA.Apply);
    }

    private void FromTheTowersNorth(IAiRoles s)
    {
        if (state.TowerNorthFlipped) s.Offset(4);
    }

    protected override RoleList BuildMarkingsOrder(SimParty party)
        => new(party, [.. state.HelloWorldMarks.List, .. state.HelloWorldTargets.List]);

    protected override IReadOnlyList<PartyRole> OmegaFOrder() => markingsOrder.List;

    protected override Dictionary<PartyRole, Sign> MarkerMapping()
    {
        var marks = new Dictionary<PartyRole, Sign>
        {
            [state.HelloWorldTargets[0]] = Sign.Bind1,
            [state.HelloWorldTargets[1]] = Sign.Bind2,
        };
        var withDynamis = state.HelloWorldMarks.List.Where(state.DynamisTargets.Contains).ToList();
        var without = state.HelloWorldMarks.List.Except(withDynamis).ToList();
        for (var i = 0; i < withDynamis.Count && i <= Attackers; i++) marks[withDynamis[i]] = Sign.Attack1 + i;
        for (var i = 0; i < without.Count; i++) marks[without[i]] = Sign.Ignore1 + i;
        return marks;
    }

    protected override IAiMove HelloWorldPositions()
    {
        return AiMove.Create(
            new(-19.5f, 0),
            new(-13.5f, -14.2f),
            new(13.5f, -14.2f),
            new(19.5f, 0),
            new(-2.6f, 19.3f),
            new(2.6f, 19.3f),
            new(0, 10f),
            new(10f, 0)
        )
        .Assignments(markingsOrder.List)
        .ApplyPositions(SpinnerRotation, state.NewNorthB.Apply);
    }
}
