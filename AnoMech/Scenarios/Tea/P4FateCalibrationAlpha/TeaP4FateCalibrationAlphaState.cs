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

    // The image that orders instead of firing a Sacrament, west to east: always one of the middle two.
    public int SafeImage { get; }
    public IReadOnlyDictionary<PartyRole, AlphaSentence> Sentences { get; }

    // The seats by sentence: Defamation, Shared Sentence, three Aggravated Assaults, three with nothing.
    public IReadOnlyList<PartyRole> BySentence { get; }

    // Which of the eight spots around Perfect Alexander each seat's projection takes.
    public IReadOnlyList<PartyRole> ProjectionSpots { get; }

    public TeaP4FateCalibrationAlphaState(Rng rng, SimParty party, TeaP4FateCalibrationAlphaStateOverrides overrides)
    {
        FirstOrderMotion = overrides.FirstOrderMotion ?? rng.NextBool();
        SecondOrderMotion = overrides.SecondOrderMotion ?? rng.NextBool();
        SafeImage = overrides.SafeImageEast ?? rng.NextBool() ? 2 : 1;
        Sentences = FateProjection.Deal(rng, Deck, overrides.Sentence.Resolve(party.PlayerRole));
        BySentence = PerRole.All.OrderBy(r => Sentences[r]).ToList();
        ProjectionSpots = rng.Shuffle(PerRole.All);
    }

    public IEnumerable<PartyRole> With(AlphaSentence sentence) => BySentence.Where(r => Sentences[r] == sentence);
}
