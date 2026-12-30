using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P3HelloWorld;

// User-forced rolls for TopP3HelloWorldState; null leaves a field randomized.
public sealed class TopP3HelloWorldStateOverrides
{
    // The rot the defamations carry for the whole mechanic.
    public bool? RedDefamations { get; set; }

    // The role for the first patch; two seats start in each.
    public PerRoleSetting<HelloWorldRole> Role { get; set; } = new();

    // Headless runs pin the four patches' towers.
    internal IReadOnlyList<HelloWorldTowers>? Towers { get; set; }

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var role in Enum.GetValues<HelloWorldRole>())
            conflicts.AtMost(2, PerRole.All.Where(r => Role[r] == role).ToList(), TopP3HelloWorldSettingsWindow.RoleLabel(role));
        return conflicts;
    }
}
