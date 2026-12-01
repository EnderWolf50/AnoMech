using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P3UltimateRelativity;

public sealed class FruP3UltimateRelativitySettingsWindow
{
    public FruP3UltimateRelativityStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) Overrides.DpsIce = null;
        if (SettingsGrid.Begin("##frup3relativity"))
        {
            SettingsGrid.FightOnlyNote();
            var v = Overrides.DpsIce;
            SettingsGrid.Row(Loc.T("Dark Blizzard:"));
            if (ImGui.RadioButton(Loc.T("Auto##urice"), v == null)) Overrides.DpsIce = null;
            ImGui.SameLine();
            if (ImGui.RadioButton(Loc.T("Long DPS##urice"), v == true)) Overrides.DpsIce = true;
            ImGui.SameLine();
            if (ImGui.RadioButton(Loc.T("Short support##urice"), v == false)) Overrides.DpsIce = false;
            SettingsGrid.End();
        }
    }
}
