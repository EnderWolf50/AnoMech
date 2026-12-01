using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P5ParadiseRegained;

public sealed class FruP5ParadiseRegainedSettingsWindow
{
    public FruP5ParadiseRegainedStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetAll();
        if (SettingsGrid.Begin("##frup5paradise"))
        {
            SettingsGrid.FightOnlyNote();
            DrawWings();
            DrawSecondTower();
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Rotation = null;
        Overrides.EastSecond = null;
        Overrides.DarkFirst = null;
    }

    private void DrawWings()
    {
        var v = Overrides.DarkFirst;
        SettingsGrid.Row(Loc.T("First wing:"));
        if (ImGui.RadioButton(Loc.T("Auto##prwing"), v == null)) Overrides.DarkFirst = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Dark##prwing"), v == true)) Overrides.DarkFirst = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Light##prwing"), v == false)) Overrides.DarkFirst = false;
    }

    private void DrawSecondTower()
    {
        var v = Overrides.EastSecond;
        SettingsGrid.Row(Loc.T("Second tower:"));
        if (ImGui.RadioButton(Loc.T("Auto##prtower"), v == null)) Overrides.EastSecond = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("East##prtower"), v == true)) Overrides.EastSecond = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("West##prtower"), v == false)) Overrides.EastSecond = false;
    }
}
