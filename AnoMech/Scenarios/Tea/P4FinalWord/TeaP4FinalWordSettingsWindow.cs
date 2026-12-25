using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P4FinalWord;

public sealed class TeaP4FinalWordSettingsWindow
{
    public TeaP4FinalWordStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private static string[] OrderLabels => [Loc.T("Random"), Loc.T("Ordained Motion"), Loc.T("Ordained Stillness")];
    private static string[] ReprobationLabels => [Loc.T("Random"), Loc.T("Stack"), Loc.T("Spread")];
    private static string[] FateLabels => [Loc.T("Random"), .. Enum.GetValues<FinalWordFate>().Select(FateLabel)];

    public static string FateLabel(FinalWordFate fate) => fate switch
    {
        FinalWordFate.LightBeacon => Loc.T("Light beacon"),
        FinalWordFate.DarkBeacon => Loc.T("Dark beacon"),
        FinalWordFate.LightFollower => Loc.T("Light, walks to the light beacon"),
        _ => Loc.T("Dark, walks away from the dark beacon"),
    };

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.FirstOrderMotion = null;
            Overrides.StackFirst = null;
            if (solo) Overrides.Fate.Mine = null;
        }

        if (!SettingsGrid.Begin("##teap4word")) return;
        Overrides.FirstOrderMotion = Choice(Loc.T("First order:"), "##teap4wordorder", OrderLabels, Overrides.FirstOrderMotion);
        Overrides.StackFirst = Choice(Loc.T("First Optical Sight:"), "##teap4wordstack", ReprobationLabels, Overrides.StackFirst);
        if (solo) DrawPlayerRows();
        SettingsGrid.End();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button(Loc.T("Auto"))) Overrides.Fate.Clear();
        if (SettingsGrid.Begin("##teap4wordplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##teap4wordseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow(Loc.T("Fates set:"), Overrides.Fate);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        SettingsGrid.Row(PerRole.SeatsActive ? Loc.T("Fate:") : Loc.T("Your fate:"));
        var fate = Overrides.Fate.Effective(editingSeat) is { } set ? (int)set + 1 : 0;
        SettingsGrid.ItemWidth(200);
        if (ImGui.Combo("##teap4wordfate", ref fate, FateLabels, FateLabels.Length))
            Overrides.Fate.Set(editingSeat, fate == 0 ? null : (FinalWordFate)(fate - 1));
    }

    private static bool? Choice(string label, string id, string[] labels, bool? value)
    {
        SettingsGrid.Row(label);
        var index = value is { } first ? first ? 1 : 2 : 0;
        SettingsGrid.ItemWidth(200);
        ImGui.Combo(id, ref index, labels, labels.Length);
        return index == 0 ? null : index == 1;
    }
}
