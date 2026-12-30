using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P2StrengthOfTheWard;

public sealed class DsrP2StrengthOfTheWardSettingsWindow
{
    public DsrP2StrengthOfTheWardStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetAll();
        if (SettingsGrid.Begin("##dsrp2strength"))
        {
            SettingsGrid.Row(Loc.T("Line without a knight:"));
            DrawDirections("safeline", DsrP2StrengthOfTheWardState.Lines, line => $"{line.Name()}-{line.Flip().Name()}", Overrides.SafeLine, v => Overrides.SafeLine = v);
            SettingsGrid.Row(Loc.T("Guerrique lands:"));
            DrawDirections("guerrique", Direction.All, point => point.Name(), Overrides.Guerrique, v => Overrides.Guerrique = v);
            SettingsGrid.Row(Loc.T("Thordan leaps:"));
            DrawDirections("thordan", Direction.All, point => point.Name(), Overrides.Thordan, v => Overrides.Thordan = v);
            SettingsGrid.PlayerRow(Loc.T("Blue marker (never on a tank):"));
            DrawChoices("marker", [Loc.T("Blue marker"), Loc.T("No marker")], [StrengthMarker.Blue, StrengthMarker.None], Overrides.Marker.Mine, v => Overrides.Marker.Mine = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.SafeLine = null;
        Overrides.Guerrique = null;
        Overrides.Thordan = null;
        Overrides.Marker.Clear();
    }

    private static void DrawDirections(string id, IReadOnlyList<Direction> directions, Func<Direction, string> label, Direction? current, Action<Direction?> set)
    {
        if (ImGui.RadioButton(Loc.F("Auto##{0}", id), current == null)) set(null);
        foreach (var direction in directions)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{label(direction)}##{id}{direction.Index()}", current == direction)) set(direction);
        }
    }

    private static void DrawChoices<T>(string id, string[] labels, T[] values, T? current, Action<T?> set) where T : struct
    {
        if (ImGui.RadioButton(Loc.F("Auto##{0}", id), current == null)) set(null);
        for (var i = 0; i < labels.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{labels[i]}##{id}{i}", current is { } c && c.Equals(values[i]))) set(values[i]);
        }
    }
}
