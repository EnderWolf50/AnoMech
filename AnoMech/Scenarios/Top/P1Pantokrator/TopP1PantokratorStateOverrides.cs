using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P1Pantokrator;

public sealed class TopP1PantokratorStateOverrides
{
    // 0..5, steps of 30° clockwise from north; null = random.
    public int? FirstFlames { get; set; }
    public bool? Clockwise { get; set; }

    // The three of the first Wave Cannons, then the three of the second; null = random.
    internal IReadOnlyList<PartyRole>? WaveCannonTargets { get; set; }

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
