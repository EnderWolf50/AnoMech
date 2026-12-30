using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P3Intermission;

public sealed class TopP3IntermissionTwAi : TopP3IntermissionAi
{
    public override string Name => "Moogle: marks in any order; Attack 1-4 W SW SE E, Bind and Ignore 1 NW, 2 NE";
    public override string Group => "TW";

    protected override IReadOnlyList<float> SpreadHomes => [270f, 210f, 150f, 90f];
    protected override IReadOnlyList<float> PairHomes => [330f, 30f];
    protected override IReadOnlyList<PartyRole> ClockwiseFromNorth =>
    [
        PartyRole.MainTank, PartyRole.CasterDps, PartyRole.OffTank, PartyRole.MeleeDpsB,
        PartyRole.ShieldHealer, PartyRole.MeleeDpsA, PartyRole.RegenHealer, PartyRole.PhysRangedDps,
    ];

    protected override Vector2 WaitingSpot(PartyRole role) => TopCompass.Point(2f, 45f * (int)role);

    protected override float Departure(PartyRole role) => 11.5f;

    protected override IEnumerable<PartyRole> Numbered(IEnumerable<PartyRole> sameDebuff) => sameDebuff;
}
