using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P4BlueScreen;

public class TopP4BlueScreenAi : IScenarioAi<TopP4BlueScreenState>
{
    private const float StackHuddle = 0.7f;
    private const float InsideTheRepeater = 0.68f;

    public virtual string Name => "NAUR";
    public virtual string Group => "NA";

    private TopP4BlueScreenState state = null!;

    public void Run(TopP4BlueScreenState s, SimWorld world)
    {
        state = s;
        var ai = new AiManager(world);
        ai.Move(0.8f, Lineup);
        ai.Move(24.7f, () => Stacks(0), jitter: StackHuddle);
        ai.Move(29.75f, Lineup);
        ai.Move(34.75f, () => StacksInsideTheRepeater(1));
        ai.Move(36.2f, () => Stacks(1), jitter: StackHuddle);
        ai.Move(39.9f, Lineup);
        ai.Move(45.1f, () => Stacks(2), jitter: StackHuddle);
        ai.Move(51.55f, BlueScreenHuddle);
    }

    protected virtual IReadOnlyList<PartyRole> WestAndEastFromTheNorth =>
    [
        PartyRole.MainTank, PartyRole.OffTank,
        PartyRole.CasterDps, PartyRole.PhysRangedDps,
        PartyRole.RegenHealer, PartyRole.ShieldHealer,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB,
    ];

    protected virtual Vector2 EastStack => new(4.8f, 13.5f);

    protected virtual IAiMove Lineup()
    {
        return AiMove.Create(
                         new(-13.4f, -5.5f),
                         new(12.8f, -5.2f),
                         new(-14.2f, 0.1f),
                         new(13.8f, 0f),
                         new(-12.3f, 5.4f),
                         new(12.3f, 5.3f),
                         new(-9.9f, 9.9f),
                         new(9.4f, 9.4f)
                     )
                     .Assignments(WestAndEastFromTheNorth);
    }

    protected virtual IAiMove BlueScreenHuddle()
    {
        return AiMove.Create(
                         new(-0.9f, 7.3f),
                         new(6.1f, 4.8f),
                         new(-3.9f, 9.3f),
                         new(0f, 8.7f),
                         new(-2.8f, 7.2f),
                         new(1.1f, 8.1f),
                         new(-3f, 8.4f),
                         new(3.6f, 7.7f)
                     )
                     .Assignments(WestAndEastFromTheNorth);
    }

    protected IAiMove StacksInsideTheRepeater(int waveCannon) => StacksAt(InsideTheRepeater, waveCannon);

    private IAiMove Stacks(int waveCannon) => StacksAt(1f, waveCannon);

    private IAiMove StacksAt(float distance, int waveCannon)
    {
        var east = EastStack * distance;
        var west = east with { X = -east.X };
        return AiMove.Create(west, east, west, east, west, east, west, east)
                     .Assignments(WestAndEastFromTheNorth)
                     .ApplySwaps(s => SplitSameSideStacks(s, state.StackTargets[waveCannon]));
    }

    private static void SplitSameSideStacks(IAiRoles s, RoleList targets)
    {
        const int westMelee = 6;
        const int eastMelee = 7;
        var pos0 = s.PositionOf(targets[0]);
        var pos1 = s.PositionOf(targets[1]);
        if ((pos0 + pos1) % 2 != 0) return;
        var southmost = Math.Max(pos0, pos1);
        s.ByPosition(southmost, southmost % 2 == 0 ? eastMelee : westMelee);
    }
}
