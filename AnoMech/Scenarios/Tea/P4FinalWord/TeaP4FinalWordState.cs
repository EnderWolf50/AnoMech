using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4FinalWord;

public enum FinalWordFate
{
    LightBeacon,
    DarkBeacon,
    LightFollower,
    DarkFollower,
}

public sealed class TeaP4FinalWordState
{
    private static readonly FinalWordFate[] Deck =
    [
        FinalWordFate.LightBeacon, FinalWordFate.DarkBeacon,
        FinalWordFate.LightFollower, FinalWordFate.LightFollower, FinalWordFate.LightFollower,
        FinalWordFate.DarkFollower, FinalWordFate.DarkFollower, FinalWordFate.DarkFollower,
    ];

    // True: Ordained Motion then Stillness, false: the other way round.
    public bool FirstOrderMotion { get; }
    // True: Collective Reprobation then Individual, false: the other way round.
    public bool StackFirst { get; }
    // Any two of the party.
    public IReadOnlyList<PartyRole> StackTargets { get; }
    public IReadOnlyDictionary<PartyRole, FinalWordFate> Fates { get; }

    // The seats by fate: light beacon, dark beacon, three light, three dark.
    public IReadOnlyList<PartyRole> ByFate { get; }

    public PartyRole LightBeacon => ByFate[0];
    public PartyRole DarkBeacon => ByFate[1];

    public TeaP4FinalWordState(Rng rng, SimParty party, TeaP4FinalWordStateOverrides overrides)
    {
        FirstOrderMotion = overrides.FirstOrderMotion ?? rng.NextBool();
        StackFirst = overrides.StackFirst ?? rng.NextBool();
        Fates = FateProjection.Deal(rng, Deck, overrides.Fate.Resolve(party.PlayerRole));
        ByFate = PerRole.All.OrderBy(r => Fates[r]).ToList();
        StackTargets = rng.Shuffle(PerRole.All).Take(2).ToList();
    }

    public IReadOnlyList<PartyRole> With(FinalWordFate fate) => ByFate.Where(r => Fates[r] == fate).ToList();
}
