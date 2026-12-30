using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P5ParadiseRegained;

public sealed class FruP5ParadiseRegainedTwAi : FruP5ParadiseRegainedJpAi
{
    public override string Name => "DPS wait in the safe tower";
    public override string Group => "TW";

    private float SafeSide => -FirstCleavedSide;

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

    private Vector3 OnTheSafeSide(float side, float south) => new(SafeSide * side, 0f, south);
}
