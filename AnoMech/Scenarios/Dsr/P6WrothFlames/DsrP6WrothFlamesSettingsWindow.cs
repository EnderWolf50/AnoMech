using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P6WrothFlames;

public sealed class DsrP6WrothFlamesSettingsWindow
{
    public DsrP6WrothFlamesStateOverrides Overrides { get; } = new();

    private static readonly PartyRole[] DpsRoles = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetAll();
        if (SettingsGrid.Begin("##dsrp6wroth"))
        {
            SettingsGrid.Row(Loc.T("Second orbs:"));
            DrawDirections("orbs", Direction.Intercardinal, Overrides.SecondWave, v => Overrides.SecondWave = v);
            SettingsGrid.Row(Loc.T("Nidhogg:"));
            DrawChoices("nidhogg", [Loc.T("Hot Tail"), Loc.T("Hot Wing")], [false, true], Overrides.HotWing, v => Overrides.HotWing = v);
            SettingsGrid.Row(Loc.T("Hraesvelgr from:"));
            DrawChoices("hraes", [Loc.T("North"), Loc.T("South")], [true, false], Overrides.CauterizeFromNorth, v => Overrides.CauterizeFromNorth = v);
            SettingsGrid.Row(Loc.T("Cauterize lane:"));
            DrawChoices("lane", [Loc.T("West"), Loc.T("Centre"), Loc.T("East")], [-1, 0, 1], Overrides.CauterizeLane, v => Overrides.CauterizeLane = v);
            SettingsGrid.Row(Loc.T("Atonement on:"));
            DrawChoices("atonement", DpsRoles.Select(SettingsGrid.RoleLabel).ToArray(), DpsRoles, Overrides.Atonement, v => Overrides.Atonement = v);
            SettingsGrid.PlayerRow(Loc.T("Flames:"));
            DrawChoices("flame", [Loc.T("Spreading"), Loc.T("Entangled"), Loc.T("None")], [WrothFlame.Spreading, WrothFlame.Entangled, WrothFlame.None],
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
        if (ImGui.RadioButton(Loc.F("Auto##{0}", id), current == null)) set(null);
        foreach (var direction in directions)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{Loc.T(direction.Name())}##{id}{direction.Index()}", current == direction)) set(direction);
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
