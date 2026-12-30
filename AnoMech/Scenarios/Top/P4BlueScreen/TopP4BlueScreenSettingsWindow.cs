using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P4BlueScreen;

public sealed class TopP4BlueScreenSettingsWindow
{
    public TopP4BlueScreenStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) Overrides.Stack.Mine = null;
        if (SettingsGrid.Begin("##p4bluescreen"))
        {
            DrawStack();
            SettingsGrid.End();
        }
    }

    private void DrawStack()
    {
        var s = Overrides.Stack.Mine;
        SettingsGrid.PlayerRow(Loc.T("stack:"));
        if (ImGui.RadioButton(Loc.T("Auto##stack"), s == null)) Overrides.Stack.Mine = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Yes##stack"), s == true)) Overrides.Stack.Mine = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("No##stack"), s == false)) Overrides.Stack.Mine = false;
    }
}
