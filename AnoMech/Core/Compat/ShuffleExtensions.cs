using System;
using System.Collections.Generic;
using System.Linq;

// Stands in for .NET 10's Enumerable.Shuffle, which the net9.0 target of the API13 SDK lacks.
// Global namespace so every call site picks it up without a using. Same contract: a new
// randomly-ordered sequence from Random.Shared, source left untouched.
internal static class ShuffleExtensions
{
    public static IEnumerable<T> Shuffle<T>(this IEnumerable<T> source)
    {
        var buffer = source.ToArray();
        Random.Shared.Shuffle(buffer);
        return buffer;
    }
}
