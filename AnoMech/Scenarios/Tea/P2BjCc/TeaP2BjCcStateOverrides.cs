using System;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tea.P2BjCc;

public sealed class TeaP2BjCcStateOverrides
{
    // Fight-wide; null = random.
    public bool? NisiOnDps { get; set; }
    public PartyRole? FirstWaterHealer { get; set; }
    // 0..3 = N/S, NE/SW, E/W, SE/NW.
    public int? ChakramAxis { get; set; }
    public PartyRole? IceTank { get; set; }

    // A nisi asked for puts them all on that player's half of the party.
    public PerRoleSetting<NisiLetter> Nisi { get; set; } = new();
    public PerRoleSetting<NisiLetter> Judgment { get; set; } = new();
    // The second and third go only to someone the stack before them hit.
    public PerRoleSetting<Compressed> FirstCompressed { get; set; } = new();
    public PerRoleSetting<Compressed> SecondCompressed { get; set; } = new();
    public PerRoleSetting<Compressed> ThirdCompressed { get; set; } = new();
    public PerRoleSetting<bool> Enumeration { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        var nisiSeats = PerRole.All.Where(r => Nisi[r] is not null).ToList();
        if (nisiSeats.Exists(r => r.IsDps() != (NisiOnDps ?? nisiSeats[0].IsDps())))
            conflicts.Add(Loc.F("{0} asked for a nisi, but only the tanks and healers or only the DPS start with one.", SettingsConflicts.Seats(nisiSeats)));
        foreach (var letter in Enum.GetValues<NisiLetter>())
        {
            var label = TeaP2BjCcSettingsWindow.LetterLabel(letter);
            conflicts.AtMost(1, nisiSeats.Where(r => Nisi[r] == letter).ToList(), Loc.F("nisi {0}", label));
            var judged = PerRole.All.Where(r => Judgment[r] == letter).ToLookup(r => r.IsDps());
            conflicts.AtMost(1, judged[false].ToList(), Loc.F("Final Judgment {0} on a tank or healer", label));
            conflicts.AtMost(1, judged[true].ToList(), Loc.F("Final Judgment {0} on a DPS", label));
        }
        var water = PerRole.All.Where(r => FirstCompressed[r] == Compressed.Water).ToList();
        conflicts.AtMost(1, water, Loc.T("the first Compressed Water"));
        var notHealers = water.Where(r => r is not (PartyRole.RegenHealer or PartyRole.ShieldHealer)).ToList();
        if (notHealers.Count > 0)
            conflicts.Add(Loc.F("{0} asked for the first Compressed Water, but it starts on a healer.", SettingsConflicts.Seats(notHealers)));
        if (FirstWaterHealer is { } healer && (water.Except(notHealers).Any(r => r != healer) || FirstCompressed[healer] is Compressed.Neither or Compressed.Lightning))
            conflicts.Add(Loc.F("The first Compressed Water is set to start on {0}, but the players' own choices say otherwise.", SettingsConflicts.Seats([healer])));
        var dpsOnly = PerRole.All.Where(r => !r.IsDps() && (FirstCompressed[r] == Compressed.Lightning || Enumeration[r] == true)).ToList();
        if (dpsOnly.Count > 0)
            conflicts.Add(Loc.F("{0} asked for a DPS-only marker.", SettingsConflicts.Seats(dpsOnly)));
        conflicts.AtMost(1, PerRole.All.Where(r => FirstCompressed[r] == Compressed.Lightning).ToList(), Loc.T("the first Compressed Lightning"));
        conflicts.AtMost(2, PerRole.All.Where(r => Enumeration[r] == true).ToList(), Loc.T("an Enumeration"));
        return conflicts;
    }
}
