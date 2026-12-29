using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Fru.P4CrystallizeTime;

public sealed class FruP4CrystallizeTimeTwAi : FruP4CrystallizeTimeJpAi
{
    public override string Name => "Y return / knockback immunity";
    public override string Group => "TW";

    private const float KnockbackImmunityAt = 49.8f;
    private const float TankForward = 20f * ReferenceScale;
    private const float TankSide = 18.38f * ReferenceScale;
    private const float PartyForward = 6f * ReferenceScale;

    public override void Run(FruP4CrystallizeTimeState stateParam, SimWorld worldParam)
    {
        base.Run(stateParam, worldParam);
        new AiManager(worldParam).Kbi(KnockbackImmunityAt);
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
