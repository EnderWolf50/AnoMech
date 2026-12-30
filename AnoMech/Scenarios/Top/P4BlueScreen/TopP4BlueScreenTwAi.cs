using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P4BlueScreen;

public sealed class TopP4BlueScreenTwAi : TopP4BlueScreenAi
{
    public override string Name => "Moogle: MT D3 H1 D1 west, ST D4 H2 D2 east; both stacks on one side: the lower one and the other side's melee cross";
    public override string Group => "TW";

    protected override IReadOnlyList<PartyRole> WestAndEastFromTheNorth =>
    [
        PartyRole.MainTank, PartyRole.OffTank,
        PartyRole.PhysRangedDps, PartyRole.CasterDps,
        PartyRole.RegenHealer, PartyRole.ShieldHealer,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB,
    ];

    protected override Vector2 EastStack => new(5.3f, 13f);

    protected override IAiMove Lineup()
    {
        return AiMove.Create(
                         new(-13f, -5.4f),
                         new(13f, -5.4f),
                         new(-14f, 0f),
                         new(14f, 0f),
                         new(-13f, 5.4f),
                         new(13f, 5.4f),
                         new(-9.9f, 9.9f),
                         new(9.9f, 9.9f)
                     )
                     .Assignments(WestAndEastFromTheNorth);
    }

    protected override IAiMove BlueScreenHuddle() => StacksInsideTheRepeater(2);
}
