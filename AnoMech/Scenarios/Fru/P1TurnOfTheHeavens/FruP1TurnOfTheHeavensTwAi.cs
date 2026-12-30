using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.P1TurnOfTheHeavens.FruP1TurnOfTheHeavensState;

namespace AnoMech.Scenarios.Fru.P1TurnOfTheHeavens;

public sealed class FruP1TurnOfTheHeavensTwAi(bool mainTankYields) : IScenarioAi<FruP1TurnOfTheHeavensState>
{
    public string Name => mainTankYields ? "JP · Mana · MT goes south when both tanks are tethered" : "JP · Mana";
    public string Group => "TW";

    private static readonly PartyRole[] NorthToSouth =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];

    private static readonly PartyRole[] ConesClockwise =
    [
        PartyRole.MainTank, PartyRole.CasterDps, PartyRole.ShieldHealer, PartyRole.MeleeDpsB,
        PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.RegenHealer, PartyRole.PhysRangedDps,
    ];

    private const float LaneZ = 5.3f;

    private FruP1TurnOfTheHeavensState state = null!;
    private SimWorld world = null!;
    private HashSet<PartyRole> north = [];

    public void Run(FruP1TurnOfTheHeavensState runState, SimWorld runWorld)
    {
        state = runState;
        world = runWorld;
        north = NorthStack();
        var ai = new AiManager(world);

        ai.Move(0.5f, () => ByRole(role => ConeSpot(role, 0f, 8f)), arrivalTime: ConesAt(0) - 0.5f);
        ai.Move(ConesAt(0) + 0.15f, () => ByRole(HalfStep));
        ai.Move(ConesAt(1) + 0.15f, () => ByRole(role => ConeSpot(role, 0f, 8f)));
        ai.Move(ConesAt(2) + 0.15f, () => ByRole(HalfStep));
        ai.Move(ConesAt(3) + 0.15f, () => ByRole(role => new(0f, 0f, IsInMainTankGroup(role) ? -13f : 13f)), jitter: 1.2f);
        ai.Move(BurnoutAt + 0.5f, () => ByRole(QueueSpot));
        ai.Move(FireLineAt + 0.3f, () => ByRole(role => Lane(role, 2.2f)), jitter: 0.15f);
        ai.Move(PushEndsAt + 0.05f, () => ByRole(role => Lane(role, 4.8f)));
        ai.Move(FettersAt + 0.2f, () => ByRole(StackSpot));
    }

    private static Vector3 ConeSpot(PartyRole role, float halfSteps, float radius)
        => new Direction((Array.IndexOf(ConesClockwise, role) + halfSteps / 2f) * MathF.PI / 4f).Apply(new Vector3(0f, 0f, -radius));

    private Vector3? HalfStep(PartyRole role)
    {
        if (state.Pairs) return ConeSpot(role, role.IsDps() ? 1f : -1f, 7f);
        var staysClose = role is PartyRole.MainTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;
        return ConeSpot(role, 1f, staysClose ? 9f : 11f);
    }

    private static bool IsInMainTankGroup(PartyRole role)
        => role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;

    private static bool IsTank(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank;

    private HashSet<PartyRole> NorthStack()
    {
        var stack = NorthToSouth.Take(4).ToHashSet();
        var tethered = NorthToSouth.Where(role => state.Tethered.Contains(role)).ToList();
        if (tethered.All(stack.Contains)) Swap(mainTankYields && tethered.All(IsTank) ? PartyRole.MainTank : tethered[1], PartyRole.MeleeDpsA);
        else if (!tethered.Any(stack.Contains)) Swap(PartyRole.MainTank, tethered[0]);
        return stack;

        void Swap(PartyRole goesSouth, PartyRole goesNorth)
        {
            stack.Remove(goesSouth);
            stack.Add(goesNorth);
        }
    }

    private Vector3? QueueSpot(PartyRole role)
    {
        var queue = NorthToSouth.OrderBy(other => north.Contains(other) ? 0 : 1).ToList();
        return OnSafeSide(10f, -7f + 2f * queue.IndexOf(role));
    }

    private Vector3? Lane(PartyRole role, float fromMiddle) => OnSafeSide(fromMiddle, north.Contains(role) ? -LaneZ : LaneZ);

    private Vector3 OnSafeSide(float fromMiddle, float z) => new(state.SafeEast ? fromMiddle : -fromMiddle, 0f, z);

    private Vector3? StackSpot(PartyRole role)
    {
        if (state.Tethered.Contains(role)) return null;
        var held = NorthToSouth.Single(other => state.Tethered.Contains(other) && north.Contains(other) == north.Contains(role));
        return world.Party.Get(held) is { } member && member.IsAlive() ? member.Position with { X = member.Position.X * 0.8f } : Lane(role, 4.8f);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>()
                .Select(role => at(role) is { } spot ? new Vector2(spot.X, spot.Z) : (Vector2?)null).ToArray())
            .NaturalOrder();
}
