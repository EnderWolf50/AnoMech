using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P1ProgramLoop;

public sealed class TopP1ProgramLoopTwAi : TopP1ProgramLoopAi
{
    private const float ArenaEdge = 17.5f;

    private static readonly PartyRole[] Priority =
    [
        PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    public override string Name => "Moogle: H1 MT ST D1 D2 D3 D4 H2, the first of the two takes the first tower or free cardinal clockwise from A";
    public override string Group => "TW";

    protected override float PullBearing => 0f;

    protected override float HoldRadius(PartyRole role) => role is PartyRole.RegenHealer or PartyRole.ShieldHealer or PartyRole.PhysRangedDps or PartyRole.CasterDps ? ArenaEdge : MeleeReach;

    protected override IReadOnlyList<PartyRole> ClockwiseFromNorth(int number)
        => state.WithNumber(number).OrderBy(role => Array.IndexOf(Priority, role)).ToList();
}
