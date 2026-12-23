using System;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tea.P4FateCalibrationBeta;

public sealed class TeaP4FateCalibrationBetaStateOverrides
{
    // Fight-wide; null = random.
    public bool? ProjectionsMirrored { get; set; }
    public bool? Stack { get; set; }
    public RadiantImage? Radiant { get; set; }

    public PerRoleSetting<BetaFate> Fate { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var fate in Enum.GetValues<BetaFate>())
            conflicts.AtMost(1, PerRole.All.Where(r => Fate[r] == fate).ToList(), TeaP4FateCalibrationBetaSettingsWindow.FateLabel(fate));
        return conflicts;
    }
}
