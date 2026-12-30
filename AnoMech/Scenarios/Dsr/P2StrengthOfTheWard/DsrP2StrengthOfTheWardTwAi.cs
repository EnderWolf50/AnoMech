using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P2StrengthOfTheWard;

public sealed class DsrP2StrengthOfTheWardTwAi : IScenarioAi<DsrP2StrengthOfTheWardState>
{
    public string Name => "Tuufless: MT group's safe end W to NE; Thordan north, blue markers W/S/E, the rest N, tank tethers crossed";
    public string Group => "TW";

    private const float InsideTheSecondRing = 5f;
    private const float OutsideTheSecondRing = 12.8f;
    private const float MercyBaitRadius = 3f;
    private const float WaitingForTheOtherTankEnds = 32.0f;

    private static readonly PartyRole[] MainTankGroup = [PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];

    private static readonly Vector2[] BlueMarkerSpots = [new(-19.6f, 1.6f), new(0f, 20.2f), new(19.6f, 1.6f)];
    private static readonly Vector2[] BlueMarkerTowers = [new(-12f, 0f), new(0f, 12f), new(12f, 0f)];
    private static readonly Vector2[] NorthTowers = [new(-8.49f, -8.49f), new(0f, -12f), new(8.49f, -8.49f)];
    private static readonly Vector2 NorthStack = new(0f, -19.8f);
    private static readonly Vector2 WestKnightsTetherCrossed = new(4.8f, -18.9f);
    private static readonly Vector2 EastKnightsTetherCrossed = new(-4.8f, -18.9f);

    private DsrP2StrengthOfTheWardState state = null!;
    private SimWorld world = null!;

    public void Run(DsrP2StrengthOfTheWardState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.5f, () => ByRole(AroundThordan));
        ai.Move(11.2f, () => ByRole(SafeEndSpread), jitter: 0.1f, arrivalTime: 17.0f);
        ai.Move(18.95f, () => ByRole(ClearOfTheSecondRing), jitter: 0.1f);
        ai.Move(20.65f, () => ByRole(MercyBait), jitter: 0.1f);
        ai.Move(23.55f, () => ByRole(StepAsideFromMercy), jitter: 0.1f);
        foreach (var time in new[] { 26.2f, 27.0f, 27.8f, 28.6f, 29.4f })
            ai.Move(time, () => ByRole(Among(state.BlueMarked, BlueMarkerSpots)));
        foreach (var time in new[] { 26.2f, 27.0f, 27.8f })
            ai.Move(time, () => ByRole(Among(Unmarked, NorthTowers)));
        ai.Move(26.2f, () => ByRole(TanksWaitBetweenKnightsAndStack));
        ai.Move(28.8f, () => ByRole(role => Unmarked.Contains(role) ? Rel(NorthStack) : null));
        foreach (var time in new[] { 30.3f, 30.9f, 31.5f, 32.1f, 32.7f, 33.3f, 33.9f })
            ai.Move(time, () => ByRole(role => TakeThenCrossTheTether(role, time)), jitter: 0.1f);
        foreach (var time in new[] { 35.3f, 35.8f, 36.4f })
        {
            ai.Move(time, () => ByRole(Among(state.BlueMarked, BlueMarkerTowers)));
            ai.Move(time, () => ByRole(Among(Unmarked, NorthTowers)));
        }
    }

    private IReadOnlyList<PartyRole> Unmarked =>
        Enum.GetValues<PartyRole>().Where(role => !DsrP2StrengthOfTheWardState.IsTank(role) && !state.IsBlueMarked(role)).ToList();

    private Vector3 Rel(Vector2 spot) => state.Thordan.Apply(new Vector3(spot.X, 0f, spot.Y));

    private static Vector3? AroundThordan(PartyRole role) =>
        role == PartyRole.MainTank ? new Vector3(0f, 0f, 5f) : Compass.AtBearing(((int)role - 4) * 15f * MathF.PI / 180f, 5f);

    private static bool IsMainTankGroupsEnd(Direction end) => end.Index() is Compass.W or Compass.NW or Compass.N or Compass.NE;

    private Direction EndOf(PartyRole role) =>
        IsMainTankGroupsEnd(state.SafeLine) == MainTankGroup.Contains(role) ? state.SafeLine : state.SafeLine.Flip();

    private Vector3? SafeEndSpread(PartyRole role) => EndOf(role).Apply(role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => new Vector3(0f, 0f, -19.6f),
        PartyRole.RegenHealer or PartyRole.ShieldHealer => new Vector3(0f, 0f, -13.4f),
        PartyRole.PhysRangedDps or PartyRole.CasterDps => new Vector3(-5.7f, 0f, -18.8f),
        _ => new Vector3(5.7f, 0f, -18.8f),
    });

    private Vector3? ClearOfTheSecondRing(PartyRole role)
    {
        if (world.Party.Get(role) is not { } member) return null;
        var guerrique = state.Guerrique.Apply(new Vector3(0f, 0f, -DsrP2StrengthOfTheWardScenario.GuerriqueRadius));
        var fromGuerrique = member.Position - guerrique;
        var distance = fromGuerrique.Length();
        return guerrique + fromGuerrique / distance * (distance < OutsideTheSecondRing ? InsideTheSecondRing : OutsideTheSecondRing);
    }

    private Vector3? MercyBait(PartyRole role) => EndOf(role).Apply(new Vector3(0f, 0f, -MercyBaitRadius));

    private Vector3? StepAsideFromMercy(PartyRole role) => EndOf(role).Rotate(2).Apply(new Vector3(0f, 0f, -MercyBaitRadius));

    private Func<PartyRole, Vector3?> Among(IReadOnlyList<PartyRole> three, IReadOnlyList<Vector2> spots)
    {
        var closest = new[] { (0, 1, 2), (0, 2, 1), (1, 0, 2), (1, 2, 0), (2, 0, 1), (2, 1, 0) }
            .Select(order => new[] { spots[order.Item1], spots[order.Item2], spots[order.Item3] })
            .MinBy(order => three.Zip(order).Sum(pair => world.Party.Get(pair.First) is { } member ? Vector3.Distance(member.Position, Rel(pair.Second)) : 0f))!;
        return role => three.Contains(role) ? Rel(closest[three.ToList().IndexOf(role)]) : null;
    }

    private Vector3? TanksWaitBetweenKnightsAndStack(PartyRole role) => role switch
    {
        PartyRole.MainTank => Rel(new Vector2(-5f, -13f)),
        PartyRole.OffTank => Rel(new Vector2(5f, -13f)),
        _ => null,
    };

    private Vector3? TakeThenCrossTheTether(PartyRole role, float time)
    {
        if (!DsrP2StrengthOfTheWardState.IsTank(role) || world.Party.Get(role) is not { } tank) return null;
        if (state.ShieldBashes.FirstOrDefault(bash => bash.KeptBy == role) is { } mine)
            return time > WaitingForTheOtherTankEnds || state.ShieldBashes.All(bash => bash.KeptBy is not null)
                ? Rel(IsFromTheWestKnight(mine) ? WestKnightsTetherCrossed : EastKnightsTetherCrossed)
                : null;
        return state.ShieldBashes.Where(bash => bash.KeptBy is null)
            .OrderBy(bash => IsFromTheWestKnight(bash) == (role == PartyRole.MainTank) ? 0 : 1)
            .FirstOrDefault() is { Tether.B: { } holder } free
            ? OnTheBeam(free.Knight.Position, holder.Position, tank.Position)
            : null;
    }

    private bool IsFromTheWestKnight(ShieldBash bash) => Vector3.Dot(bash.Knight.Position, Rel(new Vector2(1f, 0f))) < 0f;

    private static Vector3 OnTheBeam(Vector3 knight, Vector3 holder, Vector3 from)
    {
        var beam = holder - knight;
        var along = Vector3.Dot(from - knight, beam) / beam.LengthSquared();
        return knight + beam * Math.Clamp(along, 0.2f, 0.85f);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
