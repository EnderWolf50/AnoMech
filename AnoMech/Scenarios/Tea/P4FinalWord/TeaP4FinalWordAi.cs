using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Tea.P4FinalWord;

// The light beacon at the edge past A, the dark beacon on C and everyone else just inside it: both marches
// then walk the group north.
public sealed class TeaP4FinalWordCaviarAi : IScenarioAi<TeaP4FinalWordState>
{
    public string Name => "Caviar";
    public string Group => "TW";

    private const float Exact = 0f;

    private static readonly PartyRole[] Supports = [MainTank, OffTank, RegenHealer, ShieldHealer];
    private static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private TeaP4FinalWordState state = null!;

    public void Run(TeaP4FinalWordState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0f, AroundPerfectAlexander);
        ai.Move(6.4f, ToTheMarch, Exact);
        ai.Jump(state.FirstOrderMotion ? 11.6f : 22.8f);
        ai.Move(24.6f, Spread);
        ai.Move(31.1f, () => state.StackFirst ? Stacks() : Spread());
        ai.Move(37.2f, () => state.StackFirst ? Spread() : Stacks());
    }

    private static IAiMove AroundPerfectAlexander() => AiMove.Create(
            new Vector2(0f, -7f), new Vector2(-4f, 6f), new Vector2(1.5f, 7f), new Vector2(0f, 9f),
            new Vector2(-1.5f, 6f), new Vector2(3f, 6f), new Vector2(-2f, 8f), new Vector2(4.8f, 7.9f))
        .NaturalOrder();

    private IAiMove ToTheMarch() => AiMove.Create(
            new Vector2(0f, -18.6f), new Vector2(0f, 13.7f),
            new Vector2(0f, 11.4f), new Vector2(0.8f, 11.4f), new Vector2(-0.8f, 11.4f),
            new Vector2(0f, 10.7f), new Vector2(0.8f, 10.7f), new Vector2(-0.8f, 10.7f))
        .Assignments(state.ByFate);

    private static IAiMove Spread() => AiMove.Create(
            new Vector2(0f, -11.3f), new Vector2(8f, -5.9f), new Vector2(0f, 0f), new Vector2(-8.7f, -6.8f),
            new Vector2(-10.6f, 4.3f), new Vector2(0f, 11.3f), new Vector2(9.5f, 9.8f), new Vector2(13.8f, 2.5f))
        .NaturalOrder();

    // Tanks and healers north, damage dealers south. With both marks on one side one of the marked
    // crosses alone: five and three still live.
    private IAiMove Stacks()
    {
        var crossing = Crossing();
        var spots = PerRole.All.Select((role, i) =>
        {
            var north = Supports.Contains(role) != (role == crossing);
            return (Vector2?)new Vector2(-0.75f + 0.5f * (i % 4), (north ? -6.7f : 7f) + (i % 2 == 0 ? -0.4f : 0.4f));
        });
        return AiMove.Create([.. spots]).NaturalOrder();
    }

    private PartyRole? Crossing()
    {
        var marked = state.StackTargets;
        if (marked.All(Supports.Contains)) return Supports.Last(marked.Contains);
        if (!marked.All(Dps.Contains)) return null;
        return marked.Contains(PhysRangedDps) ? PhysRangedDps : Dps.First(marked.Contains);
    }
}
