using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;

public sealed class DsrP5DeathOfTheHeavensSettingsWindow
{
    public DsrP5DeathOfTheHeavensStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetAll();
        if (SettingsGrid.Begin("##dsrp5doth"))
        {
            SettingsGrid.Row(Loc.T("Darkscale lands:"));
            DrawDirections("darkscale", Direction.Cardinal, Overrides.Darkscale, v => Overrides.Darkscale = v);
            SettingsGrid.Row(Loc.T("Guerrique lands:"));
            DrawChoices("guerrique", [Loc.T("Far side"), Loc.T("Darkscale's side")], [false, true], Overrides.GuerriqueNearDarkscale, v => Overrides.GuerriqueNearDarkscale = v);
            SettingsGrid.Row(Loc.T("Thordan lands:"));
            DrawDirections("thordan", Direction.All, Overrides.Thordan, v => Overrides.Thordan = v);
            SettingsGrid.Row(Loc.T("Eye:"));
            DrawChoices("eye", [Loc.T("Across Thordan"), Loc.T("45° counterclockwise"), Loc.T("45° clockwise")], [0, -1, 1], Overrides.EyeOffset, v => Overrides.EyeOffset = v);
            SettingsGrid.PlayerRow(Loc.T("Doom:"));
            DrawChoices("doom", [Loc.T("Doom"), Loc.T("No Doom")], [true, false], Overrides.Doomed.Mine, v => Overrides.Doomed.Mine = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Darkscale = null;
        Overrides.GuerriqueNearDarkscale = null;
        Overrides.Thordan = null;
        Overrides.EyeOffset = null;
        Overrides.Doomed.Clear();
    }

    private static void DrawDirections(string id, IReadOnlyList<Direction> directions, Direction? current, Action<Direction?> set)
    {
        if (ImGui.RadioButton(Loc.F("Auto##{0}", id), current == null)) set(null);
        foreach (var direction in directions)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{direction.Name()}##{id}{direction.Index()}", current == direction)) set(direction);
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
