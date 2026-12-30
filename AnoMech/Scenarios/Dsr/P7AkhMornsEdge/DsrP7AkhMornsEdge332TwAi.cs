using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Dsr.P7AkhMornsEdge;

public class DsrP7AkhMornsEdge332TwAi : IScenarioAi<DsrP7AkhMornsEdgeState>
{
    public virtual string Name => "332 every time: H1 M1 R1 Thordan's front left, H2 M2 R2 front right, both tanks behind him";
    public string Group => "TW";

    private const float Jitter = 0.05f;
    private const float InsideIceDistance = 6f;
    private const float OutOfFlamesDistance = 10f;

    protected DsrP7AkhMornsEdgeState state = null!;

    public void Run(DsrP7AkhMornsEdgeState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ScheduleRound(ai, state.Rounds[0], goToTowersAt: 0.5f);
        foreach (var (previous, round) in state.Rounds.Zip(state.Rounds.Skip(1)))
            ScheduleRound(ai, round, goToTowersAt: previous.LastHitAt + 1f);
    }

    protected virtual void ScheduleRound(AiManager ai, EdgeRound round, float goToTowersAt)
    {
        ai.Move(goToTowersAt, () => TakeTowers(round, InsideIceDistance), jitter: Jitter);
        ai.Move(round.CastAt + 1.5f, () => TakeTowers(round, round.FlamesOfAscalon ? OutOfFlamesDistance : InsideIceDistance), jitter: Jitter);
        ai.Move(round.FirstHitAt + 0.3f, () => TakeTowers(round, InsideIceDistance), jitter: Jitter);
    }

    private IAiMove TakeTowers(EdgeRound round, float distance) => AiMove.Create(PerRole.All.Select(role =>
    {
        var spot = DsrP7AkhMornsEdgeState.SpotIn(TowerOf(round, role), distance);
        return (Vector2?)new Vector2(spot.X, spot.Z);
    }).ToArray()).NaturalOrder();

    protected virtual EdgeTower TowerOf(EdgeRound round, PartyRole role) => role switch
    {
        RegenHealer or MeleeDpsA or PhysRangedDps => EdgeTower.FrontLeft,
        ShieldHealer or MeleeDpsB or CasterDps => EdgeTower.FrontRight,
        _ => EdgeTower.Back,
    };
}
