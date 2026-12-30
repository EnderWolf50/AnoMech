using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P3Intermission;

public sealed class TopP3IntermissionSettingsWindow
{
    public TopP3IntermissionStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.Hands = null;
            Overrides.Debuff.Mine = null;
            Overrides.Mark.Mine = null;
        }
        if (SettingsGrid.Begin("##p3intermission"))
        {
            SettingsGrid.Row(Loc.T("First hands:"));
            DrawChoices("hands", Overrides.Hands, TopP3IntermissionStateOverrides.Label, v => Overrides.Hands = v);
            SettingsGrid.PlayerRow(Loc.T("debuff:"));
            DrawChoices("debuff", Overrides.Debuff.Mine, TopP3IntermissionStateOverrides.Label, v => Overrides.Debuff.Mine = v);
            SettingsGrid.PlayerRow(Loc.T("Mark (TW strat; decides the debuff):"));
            DrawChoices("mark", Overrides.Mark.Mine, TopP3IntermissionStateOverrides.Label, v => Overrides.Mark.Mine = v);
            SettingsGrid.End();
        }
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
