using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;

public sealed class DsrP5WrathOfTheHeavensSettingsWindow
{
    public DsrP5WrathOfTheHeavensStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetAll();
        if (SettingsGrid.Begin("##dsrp5woth"))
        {
            SettingsGrid.Row(Loc.T("Vedrfolnir:"));
            DrawDirections("vedrfolnir", Direction.Cardinal, Overrides.Vedrfolnir, v => Overrides.Vedrfolnir = v);
            SettingsGrid.Row(Loc.T("Ser Grinnaux:"));
            DrawChoices("grinnaux", [Loc.T("Vedrfolnir's side"), Loc.T("Across")], [true, false], Overrides.GrinnauxNearVedrfolnir, v => Overrides.GrinnauxNearVedrfolnir = v);
            SettingsGrid.Row(Loc.T("Altar Flare chases:"));
            DrawChoices("altar", [Loc.T("Ignasse's tether"), Loc.T("Vellguine's tether"), Loc.T("Blue marker")],
                [WrathPick.IgnasseTether, WrathPick.VellguineTether, WrathPick.SkywardLeap], Overrides.AltarFlareOn, v => Overrides.AltarFlareOn = v);
            SettingsGrid.PlayerRow(Loc.T("You get:"));
            DrawChoices("pick", [Loc.T("Ignasse's tether"), Loc.T("Vellguine's tether"), Loc.T("Blue marker"), Loc.T("Thunderstruck"), Loc.T("Cauterize marker"), Loc.T("Liquid Heaven"), Loc.T("Nothing")],
                [WrathPick.IgnasseTether, WrathPick.VellguineTether, WrathPick.SkywardLeap, WrathPick.Thunderstruck, WrathPick.Cauterize, WrathPick.LiquidHeaven, WrathPick.Nothing],
                Overrides.Pick.Mine, v => Overrides.Pick.Mine = v);
            SettingsGrid.PlayerRow(Loc.T("Mark (TW strat; decides the debuff):"));
            DrawChoices("mark", [Loc.T("Ignore 1"), Loc.T("Ignore 2")], [ThunderstruckMark.Ignore1, ThunderstruckMark.Ignore2],
                Overrides.Mark.Mine, v => Overrides.Mark.Mine = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Vedrfolnir = null;
        Overrides.GrinnauxNearVedrfolnir = null;
        Overrides.AltarFlareOn = null;
        Overrides.Pick.Clear();
        Overrides.Mark.Clear();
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
