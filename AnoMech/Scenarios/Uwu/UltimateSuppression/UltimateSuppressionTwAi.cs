using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Uwu.UltimateSuppression;

public sealed class UltimateSuppressionTwAi : IScenarioAi<UltimateSuppressionState>
{
    public string Name => "New Minto: MT covers the middle with limit break 3 twice, then everyone gathers at D";
    public string Group => "TW";

    private static readonly Vector2 AMarker = new(0f, -8.8f);
    private static readonly Vector2 DMarker = new(-8.8f, -2.6f);
    private static readonly Vector2 JustNorthOfD = new(-9.2f, -6.2f);

    private UltimateSuppressionState state = null!;

    public void Run(UltimateSuppressionState state, SimWorld world)
    {
        this.state = state;
        state.LivesUnderTankLimitBreak3 = true;
        state.ThermalLowTank = OffTank;

        var ai = new AiManager(world);

        ai.Move(6.6f, TanksInFrontOfTheSisters, jitter: 0.15f);
        ai.Move(10.2f, OthersInTheMiddle);
        world.Events.Add(14.9f, () => world.Party.UseTankLimitBreak3(MainTank));
        world.Events.Add(20.95f, () => world.Party.UseTankLimitBreak3(MainTank));
        ai.Move(22.65f, () => FreeNonTanks(AMarker));
        ai.Move(24.65f, () => FreeNonTanks(new(-8.3f, -7.6f)));
        ai.Move(24.9f, () => AiMove.Single(MainTank, new(-3f, 2.2f)));
        ai.Move(26f, () => FreeNonTanks(DMarker));
        ai.Move(26.2f, () => AiMove.Single(MainTank, DMarker));
        ai.Move(30.1f, () => AiMove.Single(Gaoled, DMarker));
        ai.Move(30.4f, () => AiMove.Single(OffTank, JustNorthOfD));
        ai.Move(32.75f, () => AiMove.Single(OffTank, new(-12.9f, -9.6f)));
        ai.Move(33.2f, () => OffTankAndTheRest(null, new(-14.9f, -3.4f)));
        ai.Move(35f, () => OffTankAndTheRest(new(-11.6f, -8.4f), DMarker));
        ai.Move(39.7f, () => AiMove.Single(OffTank, JustNorthOfD));
        ai.Move(41.3f, () => OffTankAndTheRest(new(-13.8f, -12.6f), new(-11f, 6f)));
    }

    private PartyRole Gaoled => ((ISimPartyMember)state.PlayerGaol!).Role;

    private static IAiMove TanksInFrontOfTheSisters()
        => AiMove.Create(
            new(4.4f, 4.4f),
            new(-3.6f, -3.6f),
            null, null, null, null, null, null).NaturalOrder();

    private static IAiMove OthersInTheMiddle()
        => AiMove.Create(
            null, null,
            new(-2.3f, 0f),
            new(2.3f, 0f),
            new(-1.15f, -2f),
            new(1.15f, -2f),
            new(-1.15f, 2f),
            new(1.15f, 2f)).NaturalOrder();

    private IAiMove FreeNonTanks(Vector2 spot)
        => AiMove.Create(PerRole.All
            .Select(role => role.IsTank() || role == Gaoled ? (Vector2?)null : spot)
            .ToArray()).NaturalOrder();

    private static IAiMove OffTankAndTheRest(Vector2? offTank, Vector2 rest)
        => AiMove.Create(rest, offTank, rest, rest, rest, rest, rest, rest).NaturalOrder();
}
