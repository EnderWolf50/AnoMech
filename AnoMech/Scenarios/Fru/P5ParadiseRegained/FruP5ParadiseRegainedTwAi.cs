using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.P5ParadiseRegained.FruP5ParadiseRegainedState;

namespace AnoMech.Scenarios.Fru.P5ParadiseRegained;

public sealed class FruP5ParadiseRegainedTwAi : FruP5ParadiseRegainedJpAi
{
    public override string Name => "Nukemaru";
    public override string Group => "TW";

    private const float MeleePassTheFrontAt = SecondWingMoveAt + 1.35f;
    private static readonly Vector3 FrontOfTheTargetCircle = new(0f, 0f, -6.5f);

    private float SafeSide => -FirstCleavedSide;

    public override void Run(FruP5ParadiseRegainedState stateParam, SimWorld world)
    {
        base.Run(stateParam, world);
        var ai = new AiManager(world);
        ai.Move(SecondWingMoveAt, () => ByRole(role => IsMelee(role) ? state.Rotate(FrontOfTheTargetCircle) : null), jitter: 0f);
        ai.Move(MeleePassTheFrontAt, () => ByRole(role => IsMelee(role) ? state.Rotate(base.SecondWingSpot(role)!.Value) : null), jitter: 0f, sprint: true);
    }

    protected override Vector3 FirstWingSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(0f, 0f, -MainTankNorth),
        PartyRole.OffTank => state.DarkFirst ? OnTheSafeSide(1f, 0.6f) : OnTheSafeSide(13.6f, 7.85f),
        PartyRole.RegenHealer => OnTheSafeSide(1.5f, 6.4f),
        PartyRole.ShieldHealer => OnTheSafeSide(1.7f, 7.4f),
        PartyRole.MeleeDpsA => OnTheSafeSide(6.2f, -1.3f),
        PartyRole.MeleeDpsB => OnTheSafeSide(6.7f, -1.1f),
        PartyRole.PhysRangedDps => OnTheSafeSide(6.4f, -1.7f),
        _ => OnTheSafeSide(6.9f, -1.5f),
    };

    protected override Vector3? SecondWingSpot(PartyRole role) => role switch
    {
        PartyRole.RegenHealer => OnTheSafeSide(9.4f, -6f),
        PartyRole.ShieldHealer => OnTheSafeSide(8.6f, -7f),
        _ when IsMelee(role) => null,
        _ => base.SecondWingSpot(role),
    };

    private static bool IsMelee(PartyRole role) => role is PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;

    private Vector3 OnTheSafeSide(float side, float south) => new(SafeSide * side, 0f, south);
}
