using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace AnoMech.Scenarios.Fru.P2MirrorMirror;

// A white mirror and two red ones, a quarter turn apart, on the clock spots. The white one repeats
// the Usurper's kick and cones with her, the red ones 10s later; Banish follows as pairs or spreads.
public sealed class FruP2MirrorMirrorState
{
    public const int Spots = 8;
    public const float MirrorRadius = 20f;

    public const float CastAt = 3f;
    public const float MirrorsShowAt = CastAt + 5.08f;
    public const float KickCastAt = CastAt + 11.14f;
    public const float KickAt = CastAt + 17.11f;
    public const float WhiteKickAt = CastAt + 17.24f;
    public const float WhiteConesAt = CastAt + 17.81f;
    public const float UsurperConesAt = CastAt + 17.94f;
    public const float RedKicksAt = CastAt + 27.15f;
    public const float RedConesAt = CastAt + 27.83f;
    public const float BanishCastAt = CastAt + 28.26f;
    public const float BanishAt = CastAt + 33.33f;

    public int WhiteMirror { get; }
    // The second is a quarter turn clockwise of the first.
    public IReadOnlyList<int> RedMirrors { get; }
    public bool Pairs { get; }

    public FruP2MirrorMirrorState(Rng rng, FruP2MirrorMirrorStateOverrides overrides)
    {
        var spots = Enumerable.Range(0, Spots);
        WhiteMirror = overrides.WhiteMirror
                      ?? rng.NextObj(spots.Where(spot => overrides.FirstRedMirror is not { } red || !RedPair(red).Contains(spot)).ToArray());
        RedMirrors = RedPair(overrides.FirstRedMirror ?? rng.NextObj(spots.Where(red => !RedPair(red).Contains(WhiteMirror)).ToArray()));
        Pairs = overrides.Pairs ?? rng.NextBool();
    }

    public static int SecondRedMirror(int first) => (first + 2) % Spots;

    private static int[] RedPair(int first) => [first, SecondRedMirror(first)];

    public static Vector3 MirrorPosition(int mirror) => Direction.All[mirror].Apply(new Vector3(0f, 0f, -MirrorRadius));
}
