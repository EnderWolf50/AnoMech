using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P1TurnOfTheHeavens;

public sealed class FruP1TurnOfTheHeavensSettingsWindow
{
    public FruP1TurnOfTheHeavensStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetAll();
        if (SettingsGrid.Begin("##frup1heavens"))
        {
            SettingsGrid.FightOnlyNote();
            DrawCyclonicBreak();
            DrawElement();
            DrawSafeSide();
            DrawPlayerTether();
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Pairs = null;
        Overrides.Fire = null;
        Overrides.SafeEast = null;
        Overrides.PlayerTethered = null;
    }

    private void DrawCyclonicBreak()
    {
        var v = Overrides.Pairs;
        SettingsGrid.Row(Loc.T("Cyclonic Break:"));
        if (ImGui.RadioButton(Loc.T("Auto##thcyclonic"), v == null)) Overrides.Pairs = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Fire (pairs)##thcyclonic"), v == true)) Overrides.Pairs = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Lightning (spread)##thcyclonic"), v == false)) Overrides.Pairs = false;
    }

    private void DrawElement()
    {
        var v = Overrides.Fire;
        SettingsGrid.Row(Loc.T("Large halos:"));
        if (ImGui.RadioButton(Loc.T("Auto##thelement"), v == null)) Overrides.Fire = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Fire##thelement"), v == true)) Overrides.Fire = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Lightning##thelement"), v == false)) Overrides.Fire = false;
    }

    private void DrawSafeSide()
    {
        var v = Overrides.SafeEast;
        SettingsGrid.Row(Loc.T("Safe side:"));
        if (ImGui.RadioButton(Loc.T("Auto##thsafe"), v == null)) Overrides.SafeEast = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("West##thsafe"), v == false)) Overrides.SafeEast = false;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("East##thsafe"), v == true)) Overrides.SafeEast = true;
    }

    private void DrawPlayerTether()
    {
        var v = Overrides.PlayerTethered;
        SettingsGrid.Row(Loc.T("Your tether:"));
        if (ImGui.RadioButton(Loc.T("Auto##thtether"), v == null)) Overrides.PlayerTethered = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Yes##thtether"), v == true)) Overrides.PlayerTethered = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("No##thtether"), v == false)) Overrides.PlayerTethered = false;
    }
}
