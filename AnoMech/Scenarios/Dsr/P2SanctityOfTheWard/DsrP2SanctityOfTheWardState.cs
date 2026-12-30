using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard;

public enum SwordMark
{
    One,
    Two,
    None,
}

// Ser Zephirin lands on an intercardinal, Thordan on any of the eight points with the eye 90° or more
// away; both paladins charge the same way round. Any two players take the one and two swords, two of
// one role the meteors. Of the first eight towers five or six are on the outside, 30° apart: one or
// two in each quarter around a cardinal. The rest are inside, on the intercardinals.
public sealed class DsrP2SanctityOfTheWardState
{
    public Direction Zephirin { get; }
    public bool Clockwise { get; }
    public Direction Thordan { get; }
    public Direction Eye { get; }
    public PartyRole OneSword { get; }
    public PartyRole TwoSwords { get; }
    public IReadOnlyList<PartyRole> Meteors { get; }
    // Hiemal Storm drops on the four DPS or on the tanks and healers.
    public bool HiemalStormOnDps { get; }
    // Hours on a clock face, 0 north.
    public IReadOnlyList<int> OuterTowers { get; }
    public IReadOnlyList<Direction> InnerTowers { get; }

    public bool MeteorsOnly { get; }
    public float MeteorsStartAt => MeteorsOnly ? 0f : 25f;

    public DsrP2SanctityOfTheWardState(Rng rng, PartyRole playerRole, DsrP2SanctityOfTheWardStateOverrides overrides)
    {
        MeteorsOnly = overrides.MeteorsOnly ?? false;
        Zephirin = overrides.Zephirin ?? rng.NextIntercardinal();
        Clockwise = overrides.Clockwise ?? rng.NextBool();
        Thordan = overrides.Thordan ?? rng.NextDirection();
        Eye = Thordan.Rotate(overrides.EyeOffset ?? 2 + rng.Next(5));

        var roles = Enum.GetValues<PartyRole>();
        var swords = overrides.Sword.Resolve(playerRole);
        (OneSword, TwoSwords) = rng.Shuffle(roles.SelectMany(one => roles.Where(two => two != one).Select(two => (One: one, Two: two))))
            .MaxBy(deal => swords.Count(s => s.Value == (s.Role == deal.One ? SwordMark.One : s.Role == deal.Two ? SwordMark.Two : SwordMark.None)));
        var meteors = overrides.Meteor.Resolve(playerRole);
        Meteors = rng.Shuffle(roles.SelectMany(a => roles.Where(b => a < b && IsSupport(a) == IsSupport(b)).Select(b => new[] { a, b })))
            .MaxBy(pair => meteors.Count(m => m.Value == pair.Contains(m.Role)))!;

        var layouts = OuterTowerLayouts.Where(hours => overrides.BothMeteorsOnOneSide != true || BothOnOneSide(hours)).ToList();
        OuterTowers = layouts[rng.Next(layouts.Count)];
        InnerTowers = rng.Shuffle(Direction.Intercardinal).Take(8 - OuterTowers.Count).ToList();
        HiemalStormOnDps = rng.NextBool();
    }

    public static bool IsSupport(PartyRole role) => role < PartyRole.MeleeDpsA;

    public const float OuterTowerRadius = 18f;
    public const float InnerTowerRadius = 6f;

    // The hours a cardinal's quarter holds.
    public static bool IsInQuarter(int hour, Direction cardinal) => (hour - cardinal.Index() / 2 * 3 + 13) % 12 <= 2;

    // Every spread of five or six towers with one or two in each quarter.
    private static readonly IReadOnlyList<int[]> OuterTowerLayouts = Enumerable.Range(0, 1 << 12)
        .Select(mask => Enumerable.Range(0, 12).Where(hour => (mask >> hour & 1) == 1).ToArray())
        .Where(hours => hours.Length is 5 or 6 && Direction.Cardinal.All(cardinal => hours.Count(hour => IsInQuarter(hour, cardinal)) is 1 or 2))
        .ToList();

    // The north and south quarters hold one tower each, both east or both west of the centre line.
    private static bool BothOnOneSide(int[] hours)
    {
        var north = hours.Where(hour => IsInQuarter(hour, Direction.N)).ToArray();
        var south = hours.Where(hour => IsInQuarter(hour, Direction.S)).ToArray();
        return (north, south) is ([1], [5]) or ([11], [7]);
    }

    // Where a paladin starts and where each of the three charges ends. Ser Janlenoux mirrors Ser
    // Adelphel through the centre.
    public IReadOnlyList<Vector3> ChargePath(bool adelphel)
    {
        var x = Clockwise == adelphel ? 1f : -1f;
        var z = adelphel ? 1f : -1f;
        return [new(5f * x, 0f, 0f), new(0f, 0f, 21f * z), new(-19.4f * x, 0f, -8f * z), new(14.8f * x, 0f, -14.8f * z)];
    }
}
