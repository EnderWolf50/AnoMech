using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.Top.P1ProgramLoop;

// Two towers beside the cardinals (0 = N, clockwise) `A` and `B`, both on the same side of theirs.
public sealed record LoopTowers(int A, int B, bool Clockwise)
{
    private const float Out = 12f;
    private const float Aside = 3f;

    // Both in clockwise order from north.
    public IReadOnlyList<int> Cardinals { get; } = Enumerable.Range(0, 4).Where(c => c == A || c == B).ToList();
    public IReadOnlyList<int> FreeCardinals { get; } = Enumerable.Range(0, 4).Where(c => c != A && c != B).ToList();

    public Vector3 Position(int cardinal) => Direction.Cardinal[cardinal].Apply(new Vector3(Clockwise ? Aside : -Aside, 0f, -Out));

    public uint LayoutId(int cardinal) => Clockwise ? EObjId.LoopTowerLayoutIds[cardinal].Clockwise : EObjId.LoopTowerLayoutIds[cardinal].CounterClockwise;
}

public sealed class TopP1ProgramLoopState
{
    private static readonly (int A, int B)[][] Pairings = [[(0, 1), (2, 3)], [(0, 2), (1, 3)], [(0, 3), (1, 2)]];

    // Two seats for each In Line number, from 1.
    private readonly RoleList inLine;

    public IReadOnlyList<LoopTowers> Towers { get; }
    public IReadOnlyList<PartyRole> FirstTetherHolders { get; }

    public TopP1ProgramLoopState(Rng rng, SimParty party, TopP1ProgramLoopStateOverrides overrides)
    {
        inLine = new RoleListBuilder
        {
            Slots = overrides.Number.Resolve(party.PlayerRole).ToDictionary(r => r.Role, r => new[] { 2 * r.Value - 2, 2 * r.Value - 1 }),
        }.Build(rng, party);
        Towers = overrides.Towers ?? RollTowers(rng);
        FirstTetherHolders = overrides.FirstTetherHolders ?? rng.Shuffle(PerRole.All).Take(2).ToList();
    }

    public IReadOnlyList<PartyRole> WithNumber(int number) => [inLine[2 * number - 2], inLine[2 * number - 1]];

    // All eight spots, each once: the two clockwise sets share out the cardinals, and so do the two others.
    private static List<LoopTowers> RollTowers(Rng rng)
        => rng.Shuffle(new[] { true, false }.SelectMany(clockwise => rng.NextObj(Pairings).Select(pair => new LoopTowers(pair.A, pair.B, clockwise)))).ToList();
}
