using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.I2TemporalStasis;

public sealed class TeaI2TemporalStasisSettingsWindow
{
    public TeaI2TemporalStasisStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private static string[] SideLabels => [Loc.T("Random"), Loc.T("West"), Loc.T("East")];
    private static string[] DebuffLabels => [Loc.T("Random"), .. Enum.GetValues<StasisDebuff>().Select(DebuffLabel)];

    public static string DebuffLabel(StasisDebuff debuff) => debuff switch
    {
        StasisDebuff.AggravatedAssault => Loc.T("Aggravated Assault"),
        StasisDebuff.HouseArrest => Loc.T("House Arrest"),
        StasisDebuff.RestrainingOrder => Loc.T("Restraining Order"),
        _ => Loc.T("Nothing"),
    };

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.BruteJusticeEast = null;
            if (solo) Overrides.Debuff.Mine = null;
        }

        if (!SettingsGrid.Begin("##teai2")) return;
        SettingsGrid.Row(Loc.T("Brute Justice:"));
        var side = Overrides.BruteJusticeEast is { } east ? east ? 2 : 1 : 0;
        SettingsGrid.ItemWidth(200);
        if (ImGui.Combo("##teai2side", ref side, SideLabels, SideLabels.Length))
            Overrides.BruteJusticeEast = side == 0 ? null : side == 2;

        if (solo) DrawPlayerRows();
        SettingsGrid.End();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button(Loc.T("Auto"))) Overrides.Debuff.Clear();
        if (SettingsGrid.Begin("##teai2players"))
        {
            editingSeat = SettingsGrid.SeatRow("##teai2seat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow(Loc.T("Debuffs set:"), Overrides.Debuff);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        SettingsGrid.Row(PerRole.SeatsActive ? Loc.T("Debuff:") : Loc.T("Your debuff:"));
        var debuff = Overrides.Debuff.Effective(editingSeat) is { } set ? (int)set + 1 : 0;
        SettingsGrid.ItemWidth(200);
        if (ImGui.Combo("##teai2debuff", ref debuff, DebuffLabels, DebuffLabels.Length))
            Overrides.Debuff.Set(editingSeat, debuff == 0 ? null : (StasisDebuff)(debuff - 1));
    }
}
