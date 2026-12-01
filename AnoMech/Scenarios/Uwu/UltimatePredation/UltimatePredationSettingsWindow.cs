using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Uwu.UltimatePredation;

public class UltimatePredationSettingsWindow
{
    public UltimatePredationStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto")))
        {
            ResetAll();
        }

        if (SettingsGrid.Begin("##ultimatepredation"))
        {
            SettingsGrid.FightOnlyNote();
            DrawCenterDodge();
            SettingsGrid.End();
        }
    }

    private void DrawCenterDodge()
    {
        var v = Overrides.CenterDodge;
        SettingsGrid.Row(Loc.T("Boss Positions:"));
        if (ImGui.RadioButton(Loc.T("Random##centerdodge"), v == null)) Overrides.CenterDodge = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Center Dodge##centerdodge"), v == true)) Overrides.CenterDodge = true;
    }

    private void ResetAll()
    {
        Overrides.CenterDodge = null;
    }
}
