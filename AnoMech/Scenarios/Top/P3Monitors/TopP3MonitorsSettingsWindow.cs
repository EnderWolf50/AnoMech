using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P3Monitors;

public sealed class TopP3MonitorsSettingsWindow
{
    public TopP3MonitorsStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.OmegaSide = null;
            Overrides.Monitor.Mine = null;
            Overrides.Side.Mine = null;
            Overrides.Mark.Mine = null;
        }
        if (SettingsGrid.Begin("##p3monitors"))
        {
            SettingsGrid.Row(Loc.T("Omega's monitor:"));
            DrawChoices("omega", Overrides.OmegaSide, side => side == MonitorSide.Left ? Loc.T("West") : Loc.T("East"), v => Overrides.OmegaSide = v);
            SettingsGrid.PlayerRow(Loc.T("monitor:"));
            DrawMonitor();
            SettingsGrid.PlayerRow(Loc.T("monitor side:"));
            DrawChoices("side", Overrides.Side.Mine, TopP3MonitorsStateOverrides.Label, v => Overrides.Side.Mine = v);
            SettingsGrid.PlayerRow(Loc.T("Mark (TW strat; decides the debuff):"));
            DrawChoices("mark", Overrides.Mark.Mine, TopP3MonitorsStateOverrides.Label, v => Overrides.Mark.Mine = v);
            SettingsGrid.End();
        }
    }

    private void DrawMonitor()
    {
        var monitor = Overrides.Monitor.Mine;
        if (ImGui.RadioButton(Loc.T("Auto##mon"), monitor == null)) Overrides.Monitor.Mine = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Yes##mon"), monitor == true)) Overrides.Monitor.Mine = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("No##mon"), monitor == false)) Overrides.Monitor.Mine = false;
    }

    private static void DrawChoices<T>(string id, T? current, Func<T, string> label, Action<T?> set) where T : struct, Enum
    {
        if (ImGui.RadioButton(Loc.F("Auto##{0}", id), current == null)) set(null);
        foreach (var value in Enum.GetValues<T>())
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{label(value)}##{id}", current is { } c && c.Equals(value))) set(value);
        }
    }
}
