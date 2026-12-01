using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P2DiamondDust;

public sealed class FruP2DiamondDustSettingsWindow
{
    public FruP2DiamondDustStateOverrides Overrides { get; } = new();

    private static string[] OctantLabels => [Loc.T("Random"), Loc.T("N"), Loc.T("NE"), Loc.T("E"), Loc.T("SE"), Loc.T("S"), Loc.T("SW"), Loc.T("W"), Loc.T("NW")];
    private static string[] IcicleLabels => [Loc.T("Random"), Loc.T("N/S"), Loc.T("NE/SW"), Loc.T("E/W"), Loc.T("SE/NW")];

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetAll();
        if (SettingsGrid.Begin("##frup2diamonddust"))
        {
            SettingsGrid.FightOnlyNote();
            DrawKick();
            DrawTwin();
            DrawMarked();
            OctantRow(Loc.T("First icicles:"), "##ddicicle", IcicleLabels, Overrides.FirstIcicle, v => Overrides.FirstIcicle = v);
            OctantRow(Loc.T("Mirror:"), "##ddmirror", OctantLabels, Overrides.MirrorOctant, v => Overrides.MirrorOctant = v);
            OctantRow(Loc.T("Gaze:"), "##ddgaze", OctantLabels, Overrides.GazeOctant, v => Overrides.GazeOctant = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Axe = null;
        Overrides.Stillness = null;
        Overrides.FirstIcicle = null;
        Overrides.SupportsMarked = null;
        Overrides.MirrorOctant = null;
        Overrides.GazeOctant = null;
    }

    private void DrawMarked()
    {
        var v = Overrides.SupportsMarked;
        SettingsGrid.Row(Loc.T("Frigid Stone:"));
        if (ImGui.RadioButton(Loc.T("Auto##ddmarked"), v == null)) Overrides.SupportsMarked = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Supports##ddmarked"), v == true)) Overrides.SupportsMarked = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("DPS##ddmarked"), v == false)) Overrides.SupportsMarked = false;
    }

    private static void OctantRow(string label, string id, string[] labels, int? value, Action<int?> set)
    {
        SettingsGrid.Row(label);
        var selected = (value ?? -1) + 1;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo(id, ref selected, labels, labels.Length))
            set(selected == 0 ? null : selected - 1);
    }

    private void DrawKick()
    {
        var v = Overrides.Axe;
        SettingsGrid.Row(Loc.T("Opening kick:"));
        if (ImGui.RadioButton(Loc.T("Auto##ddkick"), v == null)) Overrides.Axe = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Axe (out)##ddkick"), v == true)) Overrides.Axe = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Scythe (in)##ddkick"), v == false)) Overrides.Axe = false;
    }

    private void DrawTwin()
    {
        var v = Overrides.Stillness;
        SettingsGrid.Row(Loc.T("Twin:"));
        if (ImGui.RadioButton(Loc.T("Auto##ddtwin"), v == null)) Overrides.Stillness = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Stillness##ddtwin"), v == true)) Overrides.Stillness = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Silence##ddtwin"), v == false)) Overrides.Stillness = false;
    }
}
