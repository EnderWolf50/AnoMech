using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P6AlphaOmega;

public sealed class TopP6AlphaOmegaSettingsWindow
{
    public TopP6AlphaOmegaStateOverrides Overrides { get; private set; } = new();

    private static readonly AlphaOmegaStart[] Starts = Enum.GetValues<AlphaOmegaStart>();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) Overrides = new();
        if (!SettingsGrid.Begin("##p6alphaomega")) return;
        DrawStart();
        UnlessTheStartIsPast(AlphaOmegaStart.CosmoArrow1, () => DrawCosmoArrow(0, Loc.T("First Cosmo Arrow:")));
        UnlessTheStartIsPast(AlphaOmegaStart.UnlimitedWaveCannon1, () => DrawExaflares(0, Loc.T("First exaflares:")));
        UnlessTheStartIsPast(AlphaOmegaStart.CosmoArrow2, () => DrawCosmoArrow(1, Loc.T("Second Cosmo Arrow:")));
        UnlessTheStartIsPast(AlphaOmegaStart.UnlimitedWaveCannon2, () => DrawExaflares(1, Loc.T("Second exaflares:")));
        UnlessTheStartIsPast(AlphaOmegaStart.CosmoMeteor, DrawMeteorDuty);
        SettingsGrid.End();
    }

    private void UnlessTheStartIsPast(AlphaOmegaStart mechanic, Action draw)
    {
        ImGui.BeginDisabled(Overrides.Start > mechanic);
        draw();
        ImGui.EndDisabled();
    }

    private void DrawStart()
    {
        SettingsGrid.Row(Loc.T("Start at:"));
        var index = (int)Overrides.Start;
        SettingsGrid.ItemWidth(260);
        if (ImGui.Combo("##alphaomegastart", ref index, Starts.Select(Label).ToArray(), Starts.Length))
            Overrides.Start = Starts[index];
    }

    private static string Label(AlphaOmegaStart start) => start switch
    {
        AlphaOmegaStart.CosmoArrow1 => Loc.T("Cosmo Arrow 1"),
        AlphaOmegaStart.UnlimitedWaveCannon1 => Loc.T("Unlimited Wave Cannon 1"),
        AlphaOmegaStart.WaveCannon1 => Loc.T("Wave Cannon 1"),
        AlphaOmegaStart.CosmoArrow2 => Loc.T("Cosmo Arrow 2 and Wave Cannon 2"),
        AlphaOmegaStart.UnlimitedWaveCannon2 => Loc.T("Unlimited Wave Cannon 2"),
        AlphaOmegaStart.CosmoMeteor => Loc.T("Cosmo Meteor"),
        AlphaOmegaStart.MagicNumber => Loc.T("Magic Number"),
        _ => Loc.T("The beginning"),
    };

    private void DrawCosmoArrow(int cast, string label)
    {
        var v = Overrides.ArrowsInFirst[cast];
        SettingsGrid.Row(label);
        ImGui.PushID(cast);
        if (ImGui.RadioButton(Loc.T("Auto##cosmo"), v == null)) Overrides.ArrowsInFirst[cast] = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("In##cosmo"), v == true)) Overrides.ArrowsInFirst[cast] = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Out##cosmo"), v == false)) Overrides.ArrowsInFirst[cast] = false;
        ImGui.PopID();
    }

    private void DrawExaflares(int cast, string label)
    {
        SettingsGrid.Row(label);
        ImGui.PushID(cast);
        var index = Overrides.ExaflareStarts[cast] is { } start ? start.Index() + 1 : 0;
        SettingsGrid.ItemWidth(80);
        string[] starts = [Loc.T("Auto"), .. Direction.All.Select(d => d.Name())];
        if (ImGui.Combo("##exaflarestart", ref index, starts, starts.Length))
            Overrides.ExaflareStarts[cast] = index == 0 ? null : Direction.All[index - 1];
        var v = Overrides.ExaflaresClockwise[cast];
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Auto##spin"), v == null)) Overrides.ExaflaresClockwise[cast] = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("CW##spin"), v == true)) Overrides.ExaflaresClockwise[cast] = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("CCW##spin"), v == false)) Overrides.ExaflaresClockwise[cast] = false;
        ImGui.PopID();
    }

    private void DrawMeteorDuty()
    {
        var v = Overrides.MeteorDuty.Mine;
        SettingsGrid.Row(Loc.T("Cosmo Meteor's end, on you:"));
        if (ImGui.RadioButton(Loc.T("Auto##meteorduty"), v == null)) Overrides.MeteorDuty.Mine = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Flare##meteorduty"), v == MeteorDuty.Flare)) Overrides.MeteorDuty.Mine = MeteorDuty.Flare;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Stack##meteorduty"), v == MeteorDuty.Stack)) Overrides.MeteorDuty.Mine = MeteorDuty.Stack;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Neither##meteorduty"), v == MeteorDuty.None)) Overrides.MeteorDuty.Mine = MeteorDuty.None;
    }
}
