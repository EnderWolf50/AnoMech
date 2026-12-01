using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P4DarklitDragonsong;

public sealed class FruP4DarklitDragonsongSettingsWindow
{
    public FruP4DarklitDragonsongStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) Overrides.EastWing = null;
        if (SettingsGrid.Begin("##frup4darklit"))
        {
            SettingsGrid.FightOnlyNote();
            var v = Overrides.EastWing;
            SettingsGrid.Row(Loc.T("Hallowed Wings:"));
            if (ImGui.RadioButton(Loc.T("Auto##dlwing"), v == null)) Overrides.EastWing = null;
            ImGui.SameLine();
            if (ImGui.RadioButton(Loc.T("East##dlwing"), v == true)) Overrides.EastWing = true;
            ImGui.SameLine();
            if (ImGui.RadioButton(Loc.T("West##dlwing"), v == false)) Overrides.EastWing = false;
            SettingsGrid.End();
        }
    }
}
