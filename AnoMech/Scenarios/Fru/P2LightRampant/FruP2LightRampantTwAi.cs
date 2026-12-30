using System;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P2LightRampant;

public sealed class FruP2LightRampantTwAi(bool linesUpAtOnce) : FruP2LightRampantJpAi
{
    public override string Name => linesUpAtOnce ? "JP · Mana · lined up from the start" : "JP · Mana";
    public override string Group => "TW";

    private static readonly PartyRole[] NortheastPuddlesFirst =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];

    protected override bool LinesUpAtOnce => linesUpAtOnce;

    protected override bool StartsPuddlesSouthwest(PartyRole baiter)
        => baiter == state.HammerBaiters.MaxBy(role => Array.IndexOf(NortheastPuddlesFirst, role));
}
