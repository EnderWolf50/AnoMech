using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Dsr.P6Wyrmsbreath;

public sealed class DsrP6Wyrmsbreath2TwAi : IScenarioAi<DsrP6WyrmsbreathState>
{
    public string Name => "Fixed spots: H1 R2 M2 north, H2 R1 M1 south, tanks apart or both in the middle; Cauterize with each dragon's tank in front, ice on Nidhogg's half, fire on Hraesvelgr's";
    public string Group => "TW";

    private const float Jitter = 0.05f;

    private static readonly Vector2[] OnNidhoggsHalf = [new(-10.6f, -13.2f), new(-5.9f, -11.7f), new(-7.9f, -8.5f)];
    private static readonly Vector2[] OnHraesvelgrsHalf = [new(8.5f, -15f), new(2.4f, -11.6f), new(5.3f, -10.5f)];
    private static readonly Vector2 NidhoggsTank = new(-7.9f, -19.1f);
    private static readonly Vector2 HraesvelgrsTank = new(6f, -18.7f);

    private DsrP6WyrmsbreathState state = null!;

    public void Run(DsrP6WyrmsbreathState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0.5f, () => FixedSpots(tanksApart: false), jitter: Jitter);
        ai.Move(5.6f, () => FixedSpots(tanksApart: state.Glowing != GlowingDragons.Both), jitter: Jitter);
        ai.Move(13f, GatherNorth, jitter: Jitter);
        ai.Move(18.9f, CauterizeSpots, jitter: Jitter);
    }

    private static IAiMove FixedSpots(bool tanksApart) => AiMove.Create(
        tanksApart ? new(-16.1f, -11.4f) : Vector2.Zero, tanksApart ? new(16.1f, 11.5f) : Vector2.Zero,
        new(0f, -19.4f), new(0f, 19.4f), new(-3.26f, 10.3f), new(3.87f, -10.4f), new(-7.4f, 18.2f), new(7.3f, -18.2f)).NaturalOrder();

    private static IAiMove GatherNorth() => AiMove.Create(
        new(-1.5f, -14f), new(1.5f, -14f), new(-1.5f, -12.5f), new(1.5f, -12.5f),
        new(-1.5f, -11f), new(1.5f, -11f), new(-1.5f, -9.5f), new(1.5f, -9.5f)).NaturalOrder();

    private IAiMove CauterizeSpots() => AiMove.Create(PerRole.All.Select(CauterizeSpot).ToArray()).NaturalOrder();

    private Vector2? CauterizeSpot(PartyRole role)
    {
        var spot = role switch
        {
            MainTank => NidhoggsTank,
            OffTank => HraesvelgrsTank,
            _ => (state.Lines[role] == BreathLine.Ice ? OnNidhoggsHalf : OnHraesvelgrsHalf)[PlaceAmongLikeLines(role)],
        };
        return state.NidhoggDivesEast ? spot with { X = -spot.X } : spot;
    }

    private int PlaceAmongLikeLines(PartyRole role) => state.Lines.Keys.Count(r => r < role && state.Lines[r] == state.Lines[role]);
}
