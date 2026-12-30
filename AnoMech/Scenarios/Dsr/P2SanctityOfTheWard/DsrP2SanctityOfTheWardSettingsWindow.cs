using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard;

public sealed class DsrP2SanctityOfTheWardSettingsWindow
{
    public DsrP2SanctityOfTheWardStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetAll();
        if (SettingsGrid.Begin("##dsrp2sanctity"))
        {
            SettingsGrid.Row(Loc.T("Play:"));
            DrawChoices("play", Loc.T("Both halves"), [Loc.T("Meteors only")], [true], Overrides.MeteorsOnly, v => Overrides.MeteorsOnly = v);
            SettingsGrid.PlayerRow(Loc.T("Swords:"));
            DrawChoices("sword", Loc.T("Auto"), [Loc.T("One"), Loc.T("Two"), Loc.T("None")], [SwordMark.One, SwordMark.Two, SwordMark.None], Overrides.Sword.Mine, v => Overrides.Sword.Mine = v);
            SettingsGrid.Row(Loc.T("Zephirin lands:"));
            DrawDirections("zephirin", Direction.Intercardinal, Overrides.Zephirin, v => Overrides.Zephirin = v);
            SettingsGrid.Row(Loc.T("Paladins charge:"));
            DrawChoices("charge", Loc.T("Auto"), [Loc.T("Clockwise"), Loc.T("Counterclockwise")], [true, false], Overrides.Clockwise, v => Overrides.Clockwise = v);
            SettingsGrid.Row(Loc.T("Thordan lands:"));
            DrawDirections("thordan", Direction.All, Overrides.Thordan, v => Overrides.Thordan = v);
            SettingsGrid.Row(Loc.T("Eye:"));
            DrawChoices("eye", Loc.T("Auto"),
                [Loc.T("90° clockwise"), Loc.T("135° clockwise"), Loc.T("Across Thordan"), Loc.T("135° counterclockwise"), Loc.T("90° counterclockwise")],
                [2, 3, 4, 5, 6], Overrides.EyeOffset, v => Overrides.EyeOffset = v);
            SettingsGrid.PlayerRow(Loc.T("Meteor:"));
            DrawChoices("meteor", Loc.T("Auto"), [Loc.T("Meteor"), Loc.T("No meteor")], [true, false], Overrides.Meteor.Mine, v => Overrides.Meteor.Mine = v);
            SettingsGrid.Row(Loc.T("North and south towers:"));
            DrawChoices("towers", Loc.T("Auto"), [Loc.T("One each, 120° apart")], [true], Overrides.BothMeteorsOnOneSide, v => Overrides.BothMeteorsOnOneSide = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.MeteorsOnly = null;
        Overrides.Zephirin = null;
        Overrides.Clockwise = null;
        Overrides.Thordan = null;
        Overrides.EyeOffset = null;
        Overrides.Sword.Clear();
        Overrides.Meteor.Clear();
        Overrides.BothMeteorsOnOneSide = null;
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

    private static void DrawChoices<T>(string id, string none, string[] labels, T[] values, T? current, Action<T?> set) where T : struct
    {
        if (ImGui.RadioButton($"{none}##{id}", current == null)) set(null);
        for (var i = 0; i < labels.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{labels[i]}##{id}{i}", current is { } c && c.Equals(values[i]))) set(values[i]);
        }
    }
}
