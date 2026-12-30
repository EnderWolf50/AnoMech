using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Uwu.P3TitanGaols;

public sealed class UwuP3TitanGaolsTwAi : IScenarioAi<UwuP3TitanGaolsState>
{
    public string Name => "New Minto: OT, D1, D2 and D3 start dead and are raised; D4, H1 and H2 are gaoled";
    public string Group => "TW";

    private static readonly Vector2 InsideTitansRing = new(-0.55f, -10.2f);

    private UwuP3TitanGaolsState state = null!;

    public void Run(UwuP3TitanGaolsState state, SimWorld world)
    {
        this.state = state;
        state.StartDowned(new Vector2(-5.5f, 0f),
            new(OffTank, Raiser: RegenHealer, CastAt: 14.2f, AcceptedAt: 24.4f),
            new(MeleeDpsA, Raiser: ShieldHealer, CastAt: 14.2f, AcceptedAt: 24.4f),
            new(MeleeDpsB, Raiser: CasterDps, CastAt: 14.2f, AcceptedAt: 24.4f),
            new(PhysRangedDps, Raiser: CasterDps, CastAt: 38.3f, AcceptedAt: 38.5f));

        var ai = new AiManager(world);

        ai.Move(0f, () => AiMove.Create(new(0f, -6f), null, new(-0.6f, 5f), new(0.6f, 5f), null, null, null, new(0f, 5.6f)).NaturalOrder());
        ai.Move(3.8f, () => Survivors(new(0f, 13.5f)), arrivalTime: 8.67f);
        ai.Move(9f, () => Survivors(InsideTitansRing), jitter: 0.1f, arrivalTime: 13.1f);
        ai.Move(19.7f, () => Spots(mainTank: new(-10.2f, 6f), regen: new(-9f, 8f), shield: new(-11.4f, 8f), caster: new(-8f, 6.2f)), jitter: 0f);
        ai.Move(21.6f, () => Spots(mainTank: new(-12.6f, 1.8f), regen: Vector2.Zero, shield: new(-2.5f, 6.8f), caster: new(-0.8f, -4f)), jitter: 0f);
        ai.Move(23.47f, () => Spots(caster: new(0f, -7f)), jitter: 0f);
        ai.Move(24.8f, () => Spots(offTank: new(-8.6f, -9.6f), meleeA: new(-12f, -8.4f), meleeB: new(-9.6f, -7.5f)), jitter: 0f);
        ai.Move(26.05f, () => Spots(mainTank: new(-12.2f, 6.8f)), jitter: 0f);
        ai.Move(29.3f, () => Spots(shield: new(-9.2f, 4.2f)), jitter: 0f);
        ai.Move(30f, () => Spots(regen: new(-7.2f, -0.4f)), jitter: 0f);
        ai.Move(30.3f, () => Spots(mainTank: new(-4.6f, -13f)), jitter: 0f);
        ai.Move(30.5f, () => Spots(shield: new(-13f, -2.4f)), jitter: 0f);
        ai.Move(30.65f, () => Spots(caster: new(-6.6f, -11.7f)), jitter: 0f);
        ai.Move(31.4f, () => Spots(regen: new(-7.2f, -7.3f), shield: new(-11.9f, -5.3f)), jitter: 0f);
    }

    private IAiMove Survivors(Vector2 spot) => Spots(mainTank: spot, regen: spot, shield: spot, caster: spot);

    private IAiMove Spots(Vector2? mainTank = null, Vector2? offTank = null, Vector2? regen = null, Vector2? shield = null,
        Vector2? meleeA = null, Vector2? meleeB = null, Vector2? caster = null) =>
        AiMove.Create(
            FromTitanNorthAndGapWest(mainTank), FromTitanNorthAndGapWest(offTank),
            FromTitanNorthAndGapWest(regen), FromTitanNorthAndGapWest(shield),
            FromTitanNorthAndGapWest(meleeA), FromTitanNorthAndGapWest(meleeB),
            null, FromTitanNorthAndGapWest(caster)).NaturalOrder();

    private Vector2? FromTitanNorthAndGapWest(Vector2? spot) =>
        spot is { } s ? state.FromJumpFrame(new Vector2(-s.Y, -s.X * state.SafeSide)) : null;
}
