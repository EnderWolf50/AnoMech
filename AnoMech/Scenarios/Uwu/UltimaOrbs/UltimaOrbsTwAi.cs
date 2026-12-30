using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Uwu.UltimaOrbs;

public sealed class UltimaOrbsTwAi : IScenarioAi<UltimaOrbsState>
{
    public string Name => "New Minto: MT takes north-east then north-west, OT south-east, six share south-west";
    public string Group => "TW";

    private const float BeforeTheBoom = 2f;

    public void Run(UltimaOrbsState state, SimWorld world)
    {
        var ai = new AiManager(world);

        ai.Move(1f, () => EachTowardsTheirOrbs(BeforeTheBoom), jitter: 0.1f);
        world.Events.Add(8f, () => world.Party.UseTankLimitBreak3(OffTank));
        world.Events.Add(19f, () => world.Party.UseLimitBreak(OffTank));
        ai.Move(20.9f, StandBetweenTheOrbs, jitter: 0.15f);
        ai.Move(24.1f, () => AiMove.Single(MainTank, UltimaOrbsState.NorthWest.Midpoint), jitter: 0.15f);
    }

    private static IAiMove EachTowardsTheirOrbs(float reach)
        => Spots(new(reach, -reach), new(reach, reach), new(-reach, reach));

    private static IAiMove StandBetweenTheOrbs()
        => Spots(UltimaOrbsState.NorthEast.Midpoint, UltimaOrbsState.SouthEast.Midpoint, UltimaOrbsState.SouthWest.Midpoint);

    private static IAiMove Spots(Vector2 mainTank, Vector2 offTank, Vector2 rest)
        => AiMove.Create(mainTank, offTank, rest, rest, rest, rest, rest, rest).NaturalOrder();
}
