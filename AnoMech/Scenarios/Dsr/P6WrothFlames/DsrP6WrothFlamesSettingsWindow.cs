using System;
using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P6WrothFlames;

public sealed class DsrP6WrothFlamesSettingsWindow
{
    public DsrP6WrothFlamesStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##dsrp6wroth"))
        {
            SettingsGrid.Row("Second orbs:");
            DrawDirections("orbs", Direction.Intercardinal, Overrides.SecondWave, v => Overrides.SecondWave = v);
            SettingsGrid.Row("Nidhogg:");
            DrawChoices("nidhogg", ["Hot Tail", "Hot Wing"], [false, true], Overrides.HotWing, v => Overrides.HotWing = v);
            SettingsGrid.Row("Hraesvelgr from:");
            DrawChoices("hraes", ["North", "South"], [true, false], Overrides.CauterizeFromNorth, v => Overrides.CauterizeFromNorth = v);
            SettingsGrid.Row("Cauterize lane:");
            DrawChoices("lane", ["West", "Centre", "East"], [-1, 0, 1], Overrides.CauterizeLane, v => Overrides.CauterizeLane = v);
            SettingsGrid.Row("Atonement on:");
            DrawChoices("atonement", ["M1", "M2", "R", "C"],
                [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps], Overrides.Atonement, v => Overrides.Atonement = v);
            SettingsGrid.PlayerRow("Flames:");
            DrawChoices("flame", ["Spreading", "Entangled", "None"], [WrothFlame.Spreading, WrothFlame.Entangled, WrothFlame.None],
                Overrides.Flame.Mine, v => Overrides.Flame.Mine = v);
            DrawMark();
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.SecondWave = null;
        Overrides.HotWing = null;
        Overrides.CauterizeFromNorth = null;
        Overrides.CauterizeLane = null;
        Overrides.Atonement = null;
        Overrides.Flame.Clear();
        Overrides.Mark.Clear();
    }

    private void DrawMark()
    {
        var mine = Overrides.Mark.Mine;
        SettingsGrid.PlayerRow(Loc.T("Mark (TW strat; decides the debuff):"));
        if (ImGui.RadioButton(Loc.T("Auto##mark"), mine == null)) Overrides.Mark.Mine = null;
        foreach (var mark in Enum.GetValues<WrothMark>())
        {
            if (mark != WrothMark.Bind1) ImGui.SameLine();
            if (ImGui.RadioButton($"{DsrP6WrothFlamesStateOverrides.Label(mark)}##mark", mine == mark)) Overrides.Mark.Mine = mark;
        }
    }

    private static void DrawDirections(string id, IReadOnlyList<Direction> directions, Direction? current, Action<Direction?> set)
    {
        if (ImGui.RadioButton($"Auto##{id}", current == null)) set(null);
        foreach (var direction in directions)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{direction.Name()}##{id}{direction.Index()}", current == direction)) set(direction);
        }
    }

    private static void DrawChoices<T>(string id, string[] labels, T[] values, T? current, Action<T?> set) where T : struct
    {
        if (ImGui.RadioButton($"Auto##{id}", current == null)) set(null);
        for (var i = 0; i < labels.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{labels[i]}##{id}{i}", current is { } c && c.Equals(values[i]))) set(values[i]);
        }
    }
}
