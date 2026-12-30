using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Uwu.UltimateAnnihilation;

public sealed class UltimateAnnihilationTwAi : IScenarioAi<UltimateAnnihilationState>
{
    public string Name => "New Minto: orbs 3-1-1-1, MT takes the last three alone";
    public string Group => "TW";

    private static readonly Vector2 WestOfA = new(-4f, -7.6f);
    private static readonly Vector2 EastOfA = new(4f, -7.6f);
    private static readonly Vector2 RangedOffset = new(-0.4f, 1.9f);
    private static readonly Vector2 WestFeatherRainBait = new(-12.2f, -6.8f);
    private static readonly Vector2 OrbTouch = new(2.7f, -4.6f);
    private static readonly Vector2 UltimaEastSide = new(4.7f, -9.7f);
    private static readonly Vector2 North = new(0f, -17.2f);
    private static readonly Vector2 NorthWestOutOfTheCross = new(-8.7f, -11.6f);
    private static readonly Vector2 NorthWestInTheEye = new(-5.3f, -8.9f);
    private static readonly Vector2 SouthInTheEye = new(0f, 10.8f);

    private UltimateAnnihilationState state = null!;

    public void Run(UltimateAnnihilationState state, SimWorld world)
    {
        this.state = state;
        state.OrbSoakers = [3, 1, 1, 1];
        state.ThermalLowTank = OffTank;

        var ai = new AiManager(world);

        ai.Move(4f, () => WeightStack(WestOfA));
        ai.Move(15f, () => WeightStack(EastOfA));
        ai.Move(17.9f, () => WeightStack(WestOfA));
        ai.Move(20.6f, SplitForTheFirstOrbAndMesohigh);
        ai.Move(22.7f, () => Spots(mainTank: new(6.4f, -10.4f), offTank: new(6f, -11.9f), meleeA: new(6.8f, -12.4f)));
        ai.Move(23.2f, () => Spots(ranged: new(7.4f, -1.2f)));
        ai.Move(24.7f, () => Spots(OrbTouch, North, SouthEdge(3.5f), North, North, North, new(12f, -8.8f), North));
        ai.Move(26.9f, () => Spots(ranged: North));
        ai.Move(27.75f, () => Spots(mainTank: new(2f, -16.8f)), sprint: true);
        ai.Move(31.7f, () => PartyWith(NorthWestOutOfTheCross, mainTank: new(7.8f, -13f)), sprint: true);
        ai.Move(32.3f, () => Spots(searingWind: new(9f * IfritSide, 12.4f)), sprint: true);
        ai.Move(34.3f, () => Spots(mainTank: OrbTouch));
        ai.Move(34.8f, () => PartyWith(NorthWestInTheEye));
        ai.Move(35.5f, () => Spots(searingWind: SouthInTheEye));
        ai.Move(36.5f, () => Spots(mainTank: UltimaEastSide));
        ai.Move(37.4f, () => Spots(searingWind: SouthEdge(0f)));
        ai.Move(38.9f, () => Spots(mainTank: OrbTouch));
        ai.Move(40.3f, () => Spots(mainTank: UltimaEastSide));
        ai.Move(42.1f, () => PartyWith(new(-9.2f, -4.9f), mainTank: new(7.4f, -6.8f), searingWind: new(-4f, 16.3f)));
        ai.Move(46f, () => Spots(searingWind: SouthInTheEye));
    }

    private static IAiMove WeightStack(Vector2 spot) =>
        AiMove.Create(spot, spot, spot, spot, spot, spot, spot + RangedOffset, spot).NaturalOrder();

    private IAiMove SplitForTheFirstOrbAndMesohigh() => Spots(
        OrbTouch, new(3.7f, -6.4f),
        WestFeatherRainBait, WestFeatherRainBait,
        new(4.6f, -6.9f), WestFeatherRainBait,
        new(-2.2f, 2f), WestFeatherRainBait);

    private IAiMove PartyWith(Vector2 party, Vector2? mainTank = null, Vector2? searingWind = null) =>
        Spots(mainTank, party, searingWind, party, party, party, party, party);

    private IAiMove Spots(Vector2? mainTank = null, Vector2? offTank = null, Vector2? searingWind = null, Vector2? otherHealer = null,
        Vector2? meleeA = null, Vector2? meleeB = null, Vector2? ranged = null, Vector2? caster = null) =>
        AiMove.Create(mainTank, offTank, searingWind, otherHealer, meleeA, meleeB, ranged, caster)
            .Assignments([MainTank, OffTank, state.SearingWindTarget, OtherHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps]);

    private Vector2 SouthEdge(float towardIfrit) => new(towardIfrit * IfritSide, 17.4f);

    private int IfritSide => state.IfritSouthWest ? -1 : 1;

    private PartyRole OtherHealer => state.SearingWindTarget == RegenHealer ? ShieldHealer : RegenHealer;
}
