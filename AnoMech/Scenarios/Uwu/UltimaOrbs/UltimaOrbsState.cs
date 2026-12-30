using System.Collections.Generic;
using System.Numerics;

namespace AnoMech.Scenarios.Uwu.UltimaOrbs;

public class UltimaOrbsState
{
    // Two orbs `HalfGap` either side of `Midpoint` when they appear, closing in until they fuse.
    public readonly record struct OrbPair(Vector2 Midpoint, float HalfGap, float FusesAfter);

    // Each pair's distance comes from how many soaked the matching orb of Ultimate Annihilation: three
    // soaked the first and one each of the rest, so only the north-west pair starts far apart.
    public static readonly OrbPair NorthEast = new(new(8.2f, -8.2f), 2.4f, 4f);
    public static readonly OrbPair SouthEast = new(new(8.2f, 8.2f), 2.4f, 4f);
    public static readonly OrbPair SouthWest = new(new(-8.2f, 8.2f), 2.4f, 4f);
    public static readonly OrbPair NorthWest = new(new(-8.2f, -8.2f), 5.6f, 12f);

    public IReadOnlyList<OrbPair> OrbPairs { get; } = [NorthEast, SouthEast, SouthWest, NorthWest];
}
