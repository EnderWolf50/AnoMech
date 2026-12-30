using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Fru.P4CrystallizeTime;

public sealed class FruP4CrystallizeTimeTwAi : FruP4CrystallizeTimeJpAi
{
    public override string Name => "Blue Attack 1-4 take E, SE, SW, W; Y return / knockback immunity";
    public override string Group => "TW";

    private const float BlueMarkThemselvesAt = 14f;
    private const float BlueGatheredNorthAt = 29.7f;
    private const float KnockbackImmunityAt = 49.8f;
    private const float TankForward = 11.5f;
    private const float TankSide = 4.7f;
    private const float PartyForward = 5f;

    private static readonly CrystallizeTimeAssignment[] CleansingEastSoutheastSouthwestWest =
    [
        CrystallizeTimeAssignment.Darkness, CrystallizeTimeAssignment.Water,
        CrystallizeTimeAssignment.Ice, CrystallizeTimeAssignment.Eruption,
    ];

    public override void Run(FruP4CrystallizeTimeState stateParam, SimWorld worldParam)
    {
        base.Run(stateParam, worldParam);
        var ai = new AiManager(worldParam);
        ai.Automarker(BlueMarkThemselvesAt, () => state.BlueMarks.Select((role, number) => (role, number)).ToDictionary(m => m.role, m => Sign.Attack1 + m.number));
        worldParam.Events.Add(BlueGatheredNorthAt, CleanseByMarkFromNowOn);
        ai.Kbi(KnockbackImmunityAt);
        worldParam.Events.Add(StopCleansingAt, worldParam.Party.ClearMarks);
    }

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
