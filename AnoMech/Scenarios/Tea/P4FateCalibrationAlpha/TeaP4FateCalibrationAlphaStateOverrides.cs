using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tea.P4FateCalibrationAlpha;

public sealed class TeaP4FateCalibrationAlphaStateOverrides
{
    // Fight-wide; null = random.
    public bool? FirstOrderMotion { get; set; }
    public bool? SecondOrderMotion { get; set; }
    public bool? SafeImageEast { get; set; }

    public PerRoleSetting<AlphaSentence> Sentence { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        AtMost(1, AlphaSentence.Defamation, Loc.T("Defamation"));
        AtMost(1, AlphaSentence.SharedSentence, Loc.T("Shared Sentence"));
        AtMost(3, AlphaSentence.AggravatedAssault, Loc.T("Aggravated Assault"));
        AtMost(3, AlphaSentence.None, Loc.T("no sentence"));
        return conflicts;

        void AtMost(int places, AlphaSentence sentence, string what)
            => conflicts.AtMost(places, PerRole.All.Where(r => Sentence[r] == sentence).ToList(), what);
    }
}
