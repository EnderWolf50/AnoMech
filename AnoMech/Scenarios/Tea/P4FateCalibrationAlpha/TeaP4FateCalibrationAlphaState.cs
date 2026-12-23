using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4FateCalibrationAlpha;

// In the order the fight passes them.
public enum AlphaSentence
{
    Defamation,
    SharedSentence,
    AggravatedAssault,
    None,
}

public sealed class TeaP4FateCalibrationAlphaState
{
    private static readonly AlphaSentence[] Deck =
    [
        AlphaSentence.Defamation, AlphaSentence.SharedSentence,
        AlphaSentence.AggravatedAssault, AlphaSentence.AggravatedAssault, AlphaSentence.AggravatedAssault,
        AlphaSentence.None, AlphaSentence.None, AlphaSentence.None,
    ];

    // True: Ordained Motion, false: Ordained Stillness.
    public bool FirstOrderMotion { get; }
    public bool SecondOrderMotion { get; }

    // West to east, any of the four.
    public int FirstOrderImage { get; }
    // The image that gives the second order instead of firing a Sacrament, west to east: always one of the middle two.
    public int SafeImage { get; }
    public IReadOnlyDictionary<PartyRole, AlphaSentence> Sentences { get; }

    // The seats by sentence: Defamation, Shared Sentence, three Aggravated Assaults, three with nothing.
    public IReadOnlyList<PartyRole> BySentence { get; }

    // Which seat's projection takes each of the eight spots east and west of Perfect Alexander, then
    // each of the eight around him.
    public IReadOnlyList<PartyRole> ProjectionSides { get; }
    public IReadOnlyList<PartyRole> ProjectionSpots { get; }

    public TeaP4FateCalibrationAlphaState(Rng rng, SimParty party, TeaP4FateCalibrationAlphaStateOverrides overrides)
    {
        FirstOrderMotion = overrides.FirstOrderMotion ?? rng.NextBool();
        SecondOrderMotion = overrides.SecondOrderMotion ?? rng.NextBool();
        FirstOrderImage = rng.Next(4);
        SafeImage = overrides.SafeImageEast ?? rng.NextBool() ? 2 : 1;
        Sentences = FateProjection.Deal(rng, Deck, overrides.Sentence.Resolve(party.PlayerRole));
        BySentence = PerRole.All.OrderBy(r => Sentences[r]).ToList();
        ProjectionSides = rng.Shuffle(PerRole.All);
        ProjectionSpots = rng.Shuffle(PerRole.All);
    }

    public IEnumerable<PartyRole> With(AlphaSentence sentence) => BySentence.Where(r => Sentences[r] == sentence);
}
