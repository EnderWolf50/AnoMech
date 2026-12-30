using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Dsr.P7AkhMornsEdge;

public sealed class DsrP7AkhMornsEdge116TwAi : DsrP7AkhMornsEdge332TwAi
{
    public override string Name => "332 116 116: first H1 M1 R1 front left, H2 M2 R2 front right, tanks behind; then six front left, one tank front right, the other invulnerable behind, OT then MT";

    private const float InvulnerabilityAfterCast = 5.5f;

    protected override void ScheduleRound(AiManager ai, EdgeRound round, float goToTowersAt)
    {
        base.ScheduleRound(ai, round, goToTowersAt);
        if (round.Number > 1) ai.Invulnerability(round.CastAt + InvulnerabilityAfterCast, [InvulnerableTank(round)]);
    }

    protected override EdgeTower TowerOf(EdgeRound round, PartyRole role)
    {
        if (round.Number == 1) return base.TowerOf(round, role);
        if (role is not (MainTank or OffTank)) return EdgeTower.FrontLeft;
        return role == InvulnerableTank(round) ? EdgeTower.Back : EdgeTower.FrontRight;
    }

    private PartyRole InvulnerableTank(EdgeRound round)
    {
        var second = state.PickedSecondInvulnerable ?? OffTank;
        if (round.Number == 2) return second;
        return second == OffTank ? MainTank : OffTank;
    }
}
