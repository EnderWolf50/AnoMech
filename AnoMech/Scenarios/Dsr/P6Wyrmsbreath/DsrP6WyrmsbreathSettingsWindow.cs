using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P6Wyrmsbreath;

public sealed class DsrP6WyrmsbreathSettingsWindow(bool second)
{
    public DsrP6WyrmsbreathStateOverrides Overrides { get; } = new();

    private static readonly PartyRole[] DpsRoles = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetAll();
        if (SettingsGrid.Begin("##dsrp6wyrmsbreath"))
        {
            SettingsGrid.Row(Loc.T("Glowing:"));
            DrawChoices("glow", [Loc.T("Nidhogg"), Loc.T("Hraesvelgr"), Loc.T("Both")], [GlowingDragons.Nidhogg, GlowingDragons.Hraesvelgr, GlowingDragons.Both],
                Overrides.Glowing, v => Overrides.Glowing = v);
            if (second)
            {
                SettingsGrid.Row(Loc.T("Nidhogg dives:"));
                DrawChoices("dive", [Loc.T("West"), Loc.T("East")], [false, true], Overrides.NidhoggDivesEast, v => Overrides.NidhoggDivesEast = v);
            }
            else
            {
                SettingsGrid.Row(Loc.T("Mortal Vow on:"));
                DrawChoices("vow", DpsRoles.Select(SettingsGrid.RoleLabel).ToArray(), DpsRoles, Overrides.MortalVow, v => Overrides.MortalVow = v);
            }
            SettingsGrid.PlayerRow(Loc.T("Line (not tanks):"));
            DrawChoices("line", [Loc.T("Fire (Nidhogg)"), Loc.T("Ice (Hraesvelgr)")], [BreathLine.Fire, BreathLine.Ice],
                Overrides.Line.Mine, v => Overrides.Line.Mine = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Glowing = null;
        Overrides.MortalVow = null;
        Overrides.NidhoggDivesEast = null;
        Overrides.Line.Clear();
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
