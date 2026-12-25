using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tea.P4FinalWord;

public sealed class TeaP4FinalWordStateOverrides
{
    // Fight-wide; null = random.
    public bool? FirstOrderMotion { get; set; }
    public bool? StackFirst { get; set; }

    public PerRoleSetting<FinalWordFate> Fate { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        AtMost(1, FinalWordFate.LightBeacon);
        AtMost(1, FinalWordFate.DarkBeacon);
        AtMost(3, FinalWordFate.LightFollower);
        AtMost(3, FinalWordFate.DarkFollower);
        return conflicts;

        void AtMost(int places, FinalWordFate fate)
            => conflicts.AtMost(places, PerRole.All.Where(r => Fate[r] == fate).ToList(), TeaP4FinalWordSettingsWindow.FateLabel(fate));
    }
}
