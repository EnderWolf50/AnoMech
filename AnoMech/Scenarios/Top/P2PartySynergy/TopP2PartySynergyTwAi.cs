using System.Collections.Generic;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P2PartySynergy;

public sealed class TopP2PartySynergyTwAi : TopP2PartySynergyLpduAi
{
    public override string Name => "Moogle: O X triangle square from the eye; left to right H1 MT ST D1 D2 D3 D4 H2; far: right side reversed";
    public override string Group => "TW";

    protected override IReadOnlyList<PlaystationSymbol> SymbolsFromTheEye =>
        [PlaystationSymbol.Circle, PlaystationSymbol.Cross, PlaystationSymbol.Triangle, PlaystationSymbol.Square];

    protected override IReadOnlyList<PartyRole> WestPriorityOrder =>
    [
        PartyRole.RegenHealer,
        PartyRole.MainTank,
        PartyRole.OffTank,
        PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB,
        PartyRole.PhysRangedDps,
        PartyRole.CasterDps,
        PartyRole.ShieldHealer,
    ];

    protected override IAiMove Opening()
    {
        return AiMove.Create(
            new(-12.6f, 0),
            new(-9, 0),
            new(-5.4f, 0),
            new(-1.8f, 0),
            new(1.8f, 0),
            new(5.4f, 0),
            new(9, 0),
            new(12.6f, 0)
        ).Assignments(WestPriorityOrder);
    }

    protected override IAiMove AttackDodge()
        => state.AttackM == OmegaAttack.Shield && state.AttackF == OmegaAttack.Staff ? EitherSideOfTheShield() : base.AttackDodge();

    private IAiMove EitherSideOfTheShield()
    {
        return AiMove.Create(
                         new(7.2f, 12),
                         new(-7.2f, 12),
                         new(7.2f, 12),
                         new(-7.2f, 12),
                         new(7.2f, 12),
                         new(-7.2f, 12),
                         new(7.2f, 12),
                         new(-7.2f, 12)
                     )
                     .Assignments(PairsFromTheEye())
                     .ApplySwaps(SwapForWestPriority)
                     .ApplyPositions(state.AttackDir.Apply);
    }
}
