using System;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P7AkhMornsEdge;

public sealed class DsrP7AkhMornsEdgeSettingsWindow
{
    public DsrP7AkhMornsEdgeStateOverrides Overrides { get; } = new();

    private static readonly PartyRole[] Tanks = [PartyRole.MainTank, PartyRole.OffTank];

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetAll();
        if (SettingsGrid.Begin("##dsrp7akhmorn"))
        {
            SettingsGrid.Row(Loc.T("Play:"));
            DrawChoices("round", Loc.T("All three"), ["1", "2", "3"], [1, 2, 3], Overrides.Round, v => Overrides.Round = v);
            SettingsGrid.Row(Loc.T("Sword:"));
            DrawChoices("ascalon", Loc.T("Auto"), [Loc.T("Flames (out)"), Loc.T("Ice (in)")], [true, false], Overrides.FlamesOfAscalon, v => Overrides.FlamesOfAscalon = v);
            SettingsGrid.Row(Loc.T("Invulnerable 2nd time (116):"));
            DrawChoices("invulnerable", Loc.T("Auto"), [SettingsGrid.RoleLabel(Tanks[0]), SettingsGrid.RoleLabel(Tanks[1])], Tanks,
                Overrides.SecondInvulnerable, v => Overrides.SecondInvulnerable = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Round = null;
        Overrides.FlamesOfAscalon = null;
        Overrides.SecondInvulnerable = null;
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
