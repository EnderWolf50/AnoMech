using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P1Pantokrator;

public sealed class TopP1PantokratorTwAi : IScenarioAi<TopP1PantokratorState>
{
    private const float FirstImpact = 19.6f;
    private const float ImpactEvery = 2f;
    private const float FlameStep = 30f;
    private const int LastFlameStep = 11;
    private const float AfterImpact = 0.1f;
    private const float AfterStack = 0.5f;

    private static readonly PartyRole[] Priority =
    [
        PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    public string Name => "Moogle: H1 MT ST D1 D2 D3 D4 H2, the first of the two takes A (left if the flames cover A and C); stay just ahead of the flames, missile out in front";
    public string Group => "TW";

    private TopP1PantokratorState state = null!;

    public void Run(TopP1PantokratorState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => Each(role => Point(role == PartyRole.MainTank ? 0f : 180f, 8f)));
        ai.Move(10.5f, () => Each(role => Point(IsHigherOfPair(role) ? 0f : 180f, 8f)));
        ai.Move(12.7f, () => Each(role => Point(SafeSide(role), Number(role) == 1 ? 4f : 10f)));
        ai.Move(16.5f, () => Each(role => AheadOfFlames(role, 0)));
        for (var i = 1; i <= LastFlameStep; i++)
        {
            var step = i;
            var leave = FirstImpact + ImpactEvery * (step - 1) + (IsStackStep(step - 1) ? AfterStack : AfterImpact);
            ai.Move(leave, () => Each(role => RunsToTheWall(role, step) ? null : AheadOfFlames(role, step)));
            ai.Move(leave, () => Each(role => RunsToTheWall(role, step) ? AheadOfFlames(role, step) : null), sprint: true);
        }
        ai.Move(42f, () => Each(SpreadSpot));
        ai.Invulnerability(47.8f, [PartyRole.MainTank, PartyRole.OffTank]);
    }

    private static bool IsStackStep(int step) => step % 3 == 1;

    private int StepsSinceCrossing(PartyRole role, int step) => step - 3 * (Number(role) - 1);

    private bool RunsToTheWall(PartyRole role, int step) => StepsSinceCrossing(role, step) == 2 && step < LastFlameStep;

    private Vector2? AheadOfFlames(PartyRole role, int step)
    {
        var (ahead, radius) = StepsSinceCrossing(role, step) switch
        {
            -1 => (14f, 10f),
            0 => (75f, 3.4f),
            1 => (107f, 11.75f),
            2 when step == LastFlameStep => (77f, 11.75f),
            2 => (48f, 18.6f),
            _ when IsStackStep(step) => (11f, 12.25f),
            _ when step % 3 == 0 => (8.5f, 11.75f),
            _ => (12f, 12.5f),
        };
        var turned = FlameStep * step + ahead;
        return Point(SafeSide(role) + (state.Clockwise ? turned : -turned), radius);
    }

    private int Number(PartyRole role) => Enumerable.Range(1, 4).First(number => state.WithNumber(number).Contains(role));

    private bool IsHigherOfPair(PartyRole role) => state.WithNumber(Number(role)).MinBy(r => Array.IndexOf(Priority, r)) == role;

    private float SafeSide(PartyRole role) => state.FlameBearing(0) + (IsHigherOfPair(role) ? -90f : 90f);

    private static Vector2? SpreadSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => Point(0f, 13.4f),
        PartyRole.PhysRangedDps => Point(270f, 9f),
        PartyRole.CasterDps => Point(90f, 9f),
        PartyRole.RegenHealer => Point(243f, 9f),
        PartyRole.ShieldHealer => Point(117f, 9f),
        PartyRole.MeleeDpsA => Point(202f, 9f),
        _ => Point(158f, 9f),
    };

    private static IAiMove Each(Func<PartyRole, Vector2?> spot)
        => AiMove.Create([.. Enumerable.Range(0, 8).Select(i => spot((PartyRole)i))]).NaturalOrder();

    private static Vector2 Point(float bearing, float radius)
    {
        var (sin, cos) = MathF.SinCos(bearing * MathF.PI / 180f);
        return new Vector2(sin, -cos) * radius;
    }
}
