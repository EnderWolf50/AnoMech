using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P3Nidhogg;

public sealed class DsrP3NidhoggSettingsWindow
{
    public DsrP3NidhoggStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button(Loc.T("Auto")))
        {
            ResetAll();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##dsrp3nidhogg"))
        {
            SettingsGrid.Row(Loc.T("Arrows on:"));
            DrawChoices("arrows", ["1 & 2", "3", "2 & 3", "1", "1 & 3", "2"], [0, 1, 2, 3, 4, 5], Overrides.ArrowPattern, v => Overrides.ArrowPattern = v);
            SettingsGrid.Row(Loc.T("First wheels:"));
            DrawChoices("wheel1", [Loc.T("Out first"), Loc.T("In first")], [true, false], Overrides.FirstOutFirst, v => Overrides.FirstOutFirst = v);
            SettingsGrid.Row(Loc.T("Second wheels:"));
            DrawChoices("wheel2", [Loc.T("Out first"), Loc.T("In first")], [true, false], Overrides.SecondOutFirst, v => Overrides.SecondOutFirst = v);
            SettingsGrid.Row(Loc.T("Tower counts:"));
            DrawChoices("towers", ["2-2-2-2", "1-1-2-4", "1-1-3-3", "1-2-2-3"], [0, 1, 2, 3], Overrides.CounterTowerShape, v => Overrides.CounterTowerShape = v);
            SettingsGrid.Row(Loc.T("Tethered tower:"));
            DrawChoices("tether", [Loc.T("NE"), Loc.T("SE"), Loc.T("SW"), Loc.T("NW")], [0, 1, 2, 3], Overrides.TetherTower, v => Overrides.TetherTower = v);
            SettingsGrid.Row(Loc.T("Drachenlance on:"));
            DrawChoices("lance", PerRole.All.Select(SettingsGrid.RoleLabel).ToArray(), PerRole.All, Overrides.FirstDrachenlanceTarget, v => Overrides.FirstDrachenlanceTarget = v);
            if (solo) DrawPlayerRows();
            SettingsGrid.End();
        }
        if (solo) SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetPerPlayer();
        if (SettingsGrid.Begin("##dsrp3nidhoggplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##dsrp3nidhoggseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow(Loc.T("Numbers set:"), Overrides.Order);
            SettingsGrid.ForcedRecapRow(Loc.T("Jumps set:"), Overrides.Jump);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        SettingsGrid.PlayerRow(Loc.T("number:"));
        DrawChoices("order", ["1", "2", "3"], [1, 2, 3], Overrides.Order.Effective(editingSeat), v => Overrides.Order.Set(editingSeat, v));
        SettingsGrid.PlayerRow(Loc.T("jump:"));
        DrawChoices("jump", [Loc.T("High Jump"), Loc.T("Up arrow"), Loc.T("Down arrow")], [JumpKind.High, JumpKind.Forward, JumpKind.Backward],
            Overrides.Jump.Effective(editingSeat), v => Overrides.Jump.Set(editingSeat, v));
    }

    private void ResetAll()
    {
        Overrides.ArrowPattern = null;
        Overrides.FirstOutFirst = null;
        Overrides.SecondOutFirst = null;
        Overrides.CounterTowerShape = null;
        Overrides.TetherTower = null;
        Overrides.FirstDrachenlanceTarget = null;
    }

    private void ResetPerPlayer()
    {
        Overrides.Order.Clear();
        Overrides.Jump.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.Order.Mine = null;
        Overrides.Jump.Mine = null;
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
