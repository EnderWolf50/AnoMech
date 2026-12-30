using System;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P2LightRampant;

public sealed class FruP2LightRampantTwAi : FruP2LightRampantJpAi
{
    public override string Name => "Puddles by priority";
    public override string Group => "TW";

    private static readonly PartyRole[] NortheastPuddlesFirst =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];

    protected override bool StartsPuddlesSouthwest(PartyRole baiter)
        => baiter == state.HammerBaiters.MaxBy(role => Array.IndexOf(NortheastPuddlesFirst, role));
}
