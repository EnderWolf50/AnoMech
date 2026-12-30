using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P2BjCc;

public sealed class TeaP2BjCcSettingsWindow
{
    public TeaP2BjCcStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private static string[] NisiHalfLabels => [Loc.T("Random"), Loc.T("Supports"), Loc.T("DPS")];
    private static readonly PartyRole[] Healers = [PartyRole.RegenHealer, PartyRole.ShieldHealer];
    private static readonly PartyRole[] Tanks = [PartyRole.MainTank, PartyRole.OffTank];
    private static string[] AxisLabels => [Loc.T("Random"), Loc.T("N/S"), Loc.T("NE/SW"), Loc.T("E/W"), Loc.T("SE/NW")];
    private static string[] LetterLabels => [Loc.T("Random"), .. Enum.GetValues<NisiLetter>().Select(LetterLabel)];
    private static string[] CompressedLabels => [Loc.T("Random"), Loc.T("Neither"), Loc.T("Water"), Loc.T("Lightning")];
    private static string[] YesNoLabels => [Loc.T("Random"), Loc.T("Yes"), Loc.T("No")];

    public static string LetterLabel(NisiLetter letter) => letter switch
    {
        NisiLetter.Alpha => Loc.T("α (blue)"),
        NisiLetter.Beta => Loc.T("β (orange)"),
        NisiLetter.Gamma => Loc.T("γ (purple)"),
        _ => Loc.T("δ (green)"),
    };

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.NisiOnDps = null;
            Overrides.FirstWaterHealer = null;
            Overrides.ChakramAxis = null;
            Overrides.IceTank = null;
            if (solo)
            {
                Overrides.Nisi.Mine = null;
                Overrides.Judgment.Mine = null;
                Overrides.FirstCompressed.Mine = null;
                Overrides.SecondCompressed.Mine = null;
                Overrides.ThirdCompressed.Mine = null;
                Overrides.Enumeration.Mine = null;
            }
        }

        if (!SettingsGrid.Begin("##teap2")) return;
        // A player's own nisi decides which half starts with them.
        ImGui.BeginDisabled(solo && Overrides.Nisi.Mine is not null);
        Overrides.NisiOnDps = Choice(Loc.T("Nisis on:"), "##teap2nisihalf", NisiHalfLabels, Overrides.NisiOnDps is { } dps ? dps ? 1 : 0 : null) is { } half ? half == 1 : null;
        ImGui.EndDisabled();
        Overrides.FirstWaterHealer = RoleChoice(Loc.T("First Compressed Water:"), "##teap2water", Healers, Overrides.FirstWaterHealer);
        Overrides.ChakramAxis = Choice(Loc.T("Steam Chakrams:"), "##teap2chakrams", AxisLabels, Overrides.ChakramAxis);
        Overrides.IceTank = RoleChoice(Loc.T("Ice missile on:"), "##teap2ice", Tanks, Overrides.IceTank);
        if (solo) DrawPlayerRows();
        SettingsGrid.End();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.Nisi.Clear();
            Overrides.Judgment.Clear();
            Overrides.FirstCompressed.Clear();
            Overrides.SecondCompressed.Clear();
            Overrides.ThirdCompressed.Clear();
            Overrides.Enumeration.Clear();
        }
        if (SettingsGrid.Begin("##teap2players"))
        {
            editingSeat = SettingsGrid.SeatRow("##teap2seat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        LetterRow(Loc.T("Nisi:"), "##teap2nisi", Overrides.Nisi);
        LetterRow(Loc.T("Final Judgment:"), "##teap2judgment", Overrides.Judgment);
        CompressedRow(Loc.T("First Compressed:"), "##teap2compressed1", Overrides.FirstCompressed, Loc.T("Water starts on a healer, lightning on a DPS."));
        CompressedRow(Loc.T("Second Compressed:"), "##teap2compressed2", Overrides.SecondCompressed, Loc.T("Only if the stack before it hits you."));
        CompressedRow(Loc.T("Third Compressed:"), "##teap2compressed3", Overrides.ThirdCompressed, Loc.T("Only if the stack before it hits you."));
        var enumeration = Choice(Loc.T("Enumeration (DPS):"), "##teap2enumeration", YesNoLabels,
            Overrides.Enumeration.Effective(editingSeat) is { } yes ? yes ? 0 : 1 : null);
        Overrides.Enumeration.Set(editingSeat, enumeration is { } index ? index == 0 : null);
    }

    private void LetterRow(string label, string id, PerRoleSetting<NisiLetter> setting)
        => setting.Set(editingSeat, (NisiLetter?)Choice(label, id, LetterLabels, (int?)setting.Effective(editingSeat)));

    private void CompressedRow(string label, string id, PerRoleSetting<Compressed> setting, string tooltip)
    {
        setting.Set(editingSeat, (Compressed?)Choice(label, id, CompressedLabels, (int?)setting.Effective(editingSeat)));
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
    }

    private static PartyRole? RoleChoice(string label, string id, PartyRole[] roles, PartyRole? value)
    {
        var labels = roles.Select(SettingsGrid.RoleLabel).Prepend(Loc.T("Random")).ToArray();
        return Choice(label, id, labels, value is { } role ? Array.IndexOf(roles, role) : null) is { } index ? roles[index] : null;
    }

    // `labels` start with Random, which is null; the first choice after it is 0.
    private static int? Choice(string label, string id, string[] labels, int? value)
    {
        SettingsGrid.Row(label);
        var index = value + 1 ?? 0;
        SettingsGrid.ItemWidth(140);
        ImGui.Combo(id, ref index, labels, labels.Length);
        return index == 0 ? null : index - 1;
    }
}
