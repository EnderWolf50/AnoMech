using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P4FateCalibrationBeta;

public sealed class TeaP4FateCalibrationBetaSettingsWindow
{
    public TeaP4FateCalibrationBetaStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private static string[] SideLabels => [Loc.T("Random"), Loc.T("West"), Loc.T("East")];
    private static string[] ReprobationLabels => [Loc.T("Random"), Loc.T("Stack"), Loc.T("Spread")];
    private static string[] RadiantLabels => [Loc.T("Random"), Loc.T("East"), Loc.T("West"), Loc.T("South")];
    private static string[] FateLabels => [Loc.T("Random"), .. Enum.GetValues<BetaFate>().Select(FateLabel)];

    public static string FateLabel(BetaFate fate) => fate switch
    {
        BetaFate.DarkBeacon => Loc.T("Dark beacon"),
        BetaFate.LightBeacon => Loc.T("Light beacon"),
        BetaFate.DarkUntethered => Loc.T("Dark, no tether"),
        BetaFate.LightUntethered => Loc.T("Light, no tether (Shared Sentence)"),
        BetaFate.DarkNear => Loc.T("Dark, red/green tether"),
        BetaFate.LightNear => Loc.T("Light, red/green tether"),
        BetaFate.DarkFar => Loc.T("Dark, blue tether"),
        _ => Loc.T("Light, blue tether"),
    };

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.ProjectionsMirrored = null;
            Overrides.Stack = null;
            Overrides.Radiant = null;
            if (solo) Overrides.Fate.Mine = null;
        }

        if (!SettingsGrid.Begin("##teap4beta")) return;
        SettingsGrid.Row(Loc.T("Light beacon's projection:"));
        var side = Overrides.ProjectionsMirrored is { } mirrored ? mirrored ? 2 : 1 : 0;
        SettingsGrid.ItemWidth(200);
        if (ImGui.Combo("##teap4betaside", ref side, SideLabels, SideLabels.Length))
            Overrides.ProjectionsMirrored = side == 0 ? null : side == 2;

        SettingsGrid.Row(Loc.T("Optical Sight:"));
        var reprobation = Overrides.Stack is { } stack ? stack ? 1 : 2 : 0;
        SettingsGrid.ItemWidth(200);
        if (ImGui.Combo("##teap4betastack", ref reprobation, ReprobationLabels, ReprobationLabels.Length))
            Overrides.Stack = reprobation == 0 ? null : reprobation == 1;

        SettingsGrid.Row(Loc.T("Radiant Sacrament (safe spot):"));
        var radiant = Overrides.Radiant is { } image ? (int)image + 1 : 0;
        SettingsGrid.ItemWidth(200);
        if (ImGui.Combo("##teap4betaradiant", ref radiant, RadiantLabels, RadiantLabels.Length))
            Overrides.Radiant = radiant == 0 ? null : (RadiantImage)(radiant - 1);

        if (solo) DrawPlayerRows();
        SettingsGrid.End();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button(Loc.T("Auto"))) Overrides.Fate.Clear();
        if (SettingsGrid.Begin("##teap4betaplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##teap4betaseat", editingSeat);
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
        if (ImGui.Combo("##teap4betafate", ref fate, FateLabels, FateLabels.Length))
            Overrides.Fate.Set(editingSeat, fate == 0 ? null : (BetaFate)(fate - 1));
    }
}
