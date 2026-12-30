using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P1FallOfFaith;

public sealed class FruP1FallOfFaithSettingsWindow
{
    public FruP1FallOfFaithStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetAll();
        if (SettingsGrid.Begin("##frup1faith"))
        {
            SettingsGrid.FightOnlyNote();
            DrawPlayerTether();
            for (var tether = 0; tether < FruP1FallOfFaithState.Tethers; tether++) DrawElement(tether);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.PlayerTether = null;
        Array.Clear(Overrides.Fire);
    }

    private void DrawPlayerTether()
    {
        var v = Overrides.PlayerTether;
        SettingsGrid.Row(Loc.T("Your tether:"));
        if (ImGui.RadioButton(Loc.T("Auto##faithtether"), v == null)) Overrides.PlayerTether = null;
        for (var tether = FallOfFaithTether.First; tether <= FallOfFaithTether.Fourth; tether++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{(int)tether + 1}##faithtether", v == tether)) Overrides.PlayerTether = tether;
        }
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("None##faithtether"), v == FallOfFaithTether.None)) Overrides.PlayerTether = FallOfFaithTether.None;
    }

    private void DrawElement(int tether)
    {
        var v = Overrides.Fire[tether];
        SettingsGrid.Row(Loc.F("Tether {0}:", tether + 1));
        ImGui.PushID(tether);
        if (ImGui.RadioButton(Loc.T("Auto##faithelement"), v == null)) Overrides.Fire[tether] = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Fire##faithelement"), v == true)) Overrides.Fire[tether] = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Lightning##faithelement"), v == false)) Overrides.Fire[tether] = false;
        ImGui.PopID();
    }
}
