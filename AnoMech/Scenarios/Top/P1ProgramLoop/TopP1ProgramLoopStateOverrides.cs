using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P1ProgramLoop;

public sealed class TopP1ProgramLoopStateOverrides
{
    // The four sets in order, and who the tethers first appear on; null = random.
    internal IReadOnlyList<LoopTowers>? Towers { get; set; }
    internal IReadOnlyList<PartyRole>? FirstTetherHolders { get; set; }

    // --- Per player: everyone has their own ---------------------------------------------
    // 1..4, for two seats each.
    public PerRoleSetting<int> Number { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var number in Enumerable.Range(1, 4))
            conflicts.AtMost(2, PerRole.All.Where(r => Number[r] == number).ToList(), Loc.F("number {0}", number));
        return conflicts;
    }
}
