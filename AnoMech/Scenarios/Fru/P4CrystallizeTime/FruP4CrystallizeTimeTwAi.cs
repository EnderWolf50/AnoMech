using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;

namespace AnoMech.Scenarios.Fru.P4CrystallizeTime;

public sealed class FruP4CrystallizeTimeTwAi : FruP4CrystallizeTimeJpAi
{
    public override string Name => "Nukemaru";
    public override string Group => "TW";

    private const float BlueMarkThemselvesAt = 14f;
    private const float BlueGatheredNorthAt = 29.7f;
    private const float LoneIceWaitsAt = 15.5f;
    private const float LoneIceSprintsAt = 25.5f;
    private const float LoneIceRejoinsAt = 28.4f;
    private const float KnockbackImmunityAt = 49.8f;
    private const float TankForward = 11.5f;
    private const float TankSide = 4.7f;
    private const float PartyForward = 5f;

    private static readonly Vector3 LoneIceWait = new(12.5f, 0, -1.7f);
    private static readonly Vector3 LoneIceNorthOfTheHourglass = new(7.3f, 0, -17.8f);

    private static readonly CrystallizeTimeAssignment[] CleansingEastSoutheastSouthwestWest =
    [
        CrystallizeTimeAssignment.Darkness, CrystallizeTimeAssignment.Water,
        CrystallizeTimeAssignment.Ice, CrystallizeTimeAssignment.Eruption,
    ];

    public override void Run(FruP4CrystallizeTimeState stateParam, SimWorld worldParam)
    {
        base.Run(stateParam, worldParam);
        var ai = new AiManager(worldParam);
        worldParam.Events.Add(LoneIceWaitsAt, () => SendLoneIce(LoneIceWait, RunSpeed));
        worldParam.Events.Add(LoneIceSprintsAt, StartLoneIceSprint);
        ai.Automarker(BlueMarkThemselvesAt, () => state.BlueMarks.Select((role, number) => (role, number)).ToDictionary(m => m.role, m => Sign.Attack1 + m.number));
        worldParam.Events.Add(BlueGatheredNorthAt, CleanseByMarkFromNowOn);
        ai.Kbi(KnockbackImmunityAt);
        worldParam.Events.Add(StopCleansingAt, worldParam.Party.ClearMarks);
    }

    private CrystallizeTimeAssignment LoneIce => state.SlowNorthwest ? CrystallizeTimeAssignment.IceEast : CrystallizeTimeAssignment.IceWest;

    private protected override bool LeavesTheRoute(CrystallizeTimeAssignment assignment) => assignment == LoneIce && elapsed < LoneIceRejoinsAt;

    private void StartLoneIceSprint()
    {
        if (LoneIceBot() is ISimPartyMember member) member.UseAction(JobActions.Sprint);
        SendLoneIce(LoneIceNorthOfTheHourglass, AiManager.SprintSpeed);
    }

    private void SendLoneIce(Vector3 eastSpot, float speed)
        => LoneIceBot()?.MoveTo(state.SlowNorthwest ? eastSpot : eastSpot with { X = -eastSpot.X }, speed);

    private SimCharacter? LoneIceBot()
        => world.Party.Get(RoleOf(LoneIce)) is { } member && member.IsAlive() && world.Party.IsBotDriven(member) ? member : null;

    private void CleanseByMarkFromNowOn()
    {
        for (var number = 0; number < state.BlueMarks.Count; number++)
            assignments[state.BlueMarks[number]] = CleansingEastSoutheastSouthwestWest[number];
    }

    protected override Vector3 RewindSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => FacingTheSecondWave(TankForward, -TankSide),
        PartyRole.OffTank => FacingTheSecondWave(TankForward, TankSide),
        _ => FacingTheSecondWave(PartyForward, 0f),
    };

    private Vector3 FacingTheSecondWave(float forward, float right)
        => (state.North ? 1 : -1) * new Vector3(right, 0, -forward);
}
