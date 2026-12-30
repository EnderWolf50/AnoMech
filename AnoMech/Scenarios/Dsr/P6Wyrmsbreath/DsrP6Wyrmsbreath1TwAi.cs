using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Dsr.P6Wyrmsbreath;

public sealed class DsrP6Wyrmsbreath1TwAi : IScenarioAi<DsrP6WyrmsbreathState>
{
    public string Name => "Tuufless: fire and ice in pairs, H1 M1 south-west, R1 R2 centre, H2 M2 south-east, M1 M2 R1 swap; tanks north, both glowing share in the middle; Akh Afah H1 north, H2 south";
    public string Group => "TW";

    private const float Jitter = 0.05f;

    private static readonly Vector2 SouthWest = new(-6.1f, 18.3f);
    private static readonly Vector2 Centre = new(0f, 8f);
    private static readonly Vector2 SouthEast = new(6.1f, 18.3f);
    private static readonly Vector2 SharedOrbs = new(0f, -4f);

    private static readonly (PartyRole Stays, PartyRole Swaps, Vector2 Spot)[] Pairs =
    [
        (RegenHealer, MeleeDpsA, SouthWest),
        (CasterDps, PhysRangedDps, Centre),
        (ShieldHealer, MeleeDpsB, SouthEast),
    ];

    private DsrP6WyrmsbreathState state = null!;

    public void Run(DsrP6WyrmsbreathState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0.5f, WaitForTethers, jitter: Jitter);
        ai.Move(5.6f, PairFireWithIce, jitter: Jitter);
        ai.Move(12.6f, SpreadForMortalVow, jitter: Jitter);
        ai.Move(20.5f, AkhAfahStacks, jitter: Jitter);
    }

    private static IAiMove WaitForTethers() => AiMove.Create(
        new(-9.9f, -13.4f), new(11.6f, -13.9f), new(-6.2f, 18.3f), new(6.2f, 18.3f),
        new(-6.9f, 14.6f), new(6.8f, 14.6f), new(0f, 11.2f), new(0f, 8f)).NaturalOrder();

    private IAiMove PairFireWithIce()
    {
        var swappers = Pairs.Where(p => state.Lines[p.Stays] == state.Lines[p.Swaps]).Select(p => p.Swaps).ToArray();
        var spots = new Dictionary<PartyRole, Vector2>();
        foreach (var (stays, swaps, spot) in Pairs)
        {
            spots[stays] = spot;
            spots[swappers.Contains(swaps) ? swappers.Single(s => s != swaps) : swaps] = spot;
        }
        spots[MainTank] = state.Glowing == GlowingDragons.Both ? SharedOrbs : new(-11.2f, -11.35f);
        spots[OffTank] = state.Glowing == GlowingDragons.Both ? SharedOrbs : new(13f, -11.8f);
        return ByRole(spots);
    }

    private static IAiMove SpreadForMortalVow() => AiMove.Create(
        new(-1.8f, -4.2f), new(2f, 4.3f), new(0.2f, -5.9f), new(0.2f, 5.9f),
        new(-7.7f, 3.4f), new(9f, 3.1f), new(-10.2f, 12.3f), new(11.2f, 12.8f)).NaturalOrder();

    private static IAiMove AkhAfahStacks()
    {
        Vector2 north = new(0f, -6.1f), south = new(0f, 5.9f);
        return AiMove.Create(north, south, north, south, north, south, north, south).NaturalOrder();
    }

    private static IAiMove ByRole(IReadOnlyDictionary<PartyRole, Vector2> spots) =>
        AiMove.Create(PerRole.All.Select(role => (Vector2?)spots[role]).ToArray()).NaturalOrder();
}
