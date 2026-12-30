using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Uwu.PrimalRoulette;

public sealed class PrimalRouletteTwAi : IScenarioAi<PrimalRouletteState>
{
    public string Name => "New Minto: 2 to 3 for Ifrit, A for Garuda, back and forth beside 2 for Titan";
    public string Group => "TW";

    private static readonly Vector2 TwoMarker = new(0f, -18f);
    private static readonly Vector2 ThreeMarker = new(12.73f, -12.73f);
    private static readonly Vector2 BetweenTwoAndThree = new(6.9f, -16.6f);
    private static readonly Vector2 NorthOfA = new(0f, -11.5f);
    private static readonly Vector2 AMarker = new(0f, -5.5f);

    private AiManager ai = null!;

    public void Run(PrimalRouletteState state, SimWorld world)
    {
        ai = new AiManager(world);
        Everyone(1f, TwoMarker);

        var spot = TwoMarker;
        for (var turn = 0; turn < state.Order.Count; turn++)
        {
            var summoned = PrimalRouletteState.SummonedAt[turn];
            Primal? next = turn + 1 < state.Order.Count ? state.Order[turn + 1] : null;
            spot = state.Order[turn] switch
            {
                Primal.Ifrit => BaitEruptionThenStackAtThree(summoned, next),
                Primal.Garuda => OutThenInThenAwayFromFeatherRain(summoned),
                _ => SidestepThreeWeights(summoned, spot, next),
            };
        }
    }

    private Vector2 BaitEruptionThenStackAtThree(float summoned, Primal? next)
    {
        Everyone(summoned + 4.6f, ThreeMarker, sprint: true);
        if (next != Primal.Garuda) return ThreeMarker;
        Everyone(summoned + 16f, NorthOfA);
        return NorthOfA;
    }

    private Vector2 OutThenInThenAwayFromFeatherRain(float summoned)
    {
        Everyone(summoned + 1f, NorthOfA);
        Everyone(summoned + 7.3f, AMarker);
        Everyone(summoned + 19.75f, TwoMarker);
        return TwoMarker;
    }

    private Vector2 SidestepThreeWeights(float summoned, Vector2 from, Primal? next)
    {
        Everyone(summoned + 2.4f, BetweenTwoAndThree);
        Everyone(summoned + 5.4f, from);
        Everyone(summoned + 8.7f, BetweenTwoAndThree);
        if (next is null) return BetweenTwoAndThree;
        Everyone(summoned + 14.6f, TwoMarker);
        return TwoMarker;
    }

    private void Everyone(float time, Vector2 spot, bool sprint = false) => ai.Move(time, () => AiMove.All(spot), sprint: sprint);
}
