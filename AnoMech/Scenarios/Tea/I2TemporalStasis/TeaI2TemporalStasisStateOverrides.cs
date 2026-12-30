using System;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tea.I2TemporalStasis;

public sealed class TeaI2TemporalStasisStateOverrides
{
    // Fight-wide; null = random.
    public bool? BruteJusticeEast { get; set; }

    public PerRoleSetting<StasisDebuff> Debuff { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var debuff in Enum.GetValues<StasisDebuff>())
        {
            var label = TeaI2TemporalStasisSettingsWindow.DebuffLabel(debuff);
            var holders = PerRole.All.Where(r => Debuff[r] == debuff).ToLookup(r => r.IsDps());
            conflicts.AtMost(1, holders[false].ToList(), Loc.F("{0} on a tank or healer", label));
            conflicts.AtMost(1, holders[true].ToList(), Loc.F("{0} on a DPS", label));
        }
        return conflicts;
    }
}
