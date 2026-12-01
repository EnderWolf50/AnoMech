using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P3Apocalypse;

public sealed class FruP3ApocalypseSettingsWindow
{
    private static string[] Spokes => [Loc.T("N/S"), Loc.T("NE/SW"), Loc.T("E/W"), Loc.T("SE/NW")];

    public FruP3ApocalypseStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetAll();
        if (SettingsGrid.Begin("##frup3apocalypse"))
        {
            SettingsGrid.FightOnlyNote();
            DrawStart();
            DrawRotation();
            DrawSpiritTaker();
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Rotation = null;
        Overrides.Clockwise = null;
        Overrides.SpiritTakerTarget = null;
    }

    private void DrawStart()
    {
        SettingsGrid.Row(Loc.T("First lights:"));
        if (ImGui.RadioButton(Loc.T("Auto##apocstart"), Overrides.Rotation == null)) Overrides.Rotation = null;
        for (var i = 0; i < Spokes.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{Spokes[i]}##apocstart", Overrides.Rotation == i)) Overrides.Rotation = i;
        }
    }

    private void DrawRotation()
    {
        var v = Overrides.Clockwise;
        SettingsGrid.Row(Loc.T("Rotation:"));
        if (ImGui.RadioButton(Loc.T("Auto##apocrot"), v == null)) Overrides.Clockwise = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("CW##apocrot"), v == true)) Overrides.Clockwise = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("CCW##apocrot"), v == false)) Overrides.Clockwise = false;
    }

    private void DrawSpiritTaker()
    {
        SettingsGrid.Row(Loc.T("Spirit Taker:"));
        if (ImGui.RadioButton(Loc.T("Auto##apocspirit"), Overrides.SpiritTakerTarget == null)) Overrides.SpiritTakerTarget = null;
        foreach (var role in PerRole.All)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{SettingsGrid.RoleLabel(role)}##apocspirit", Overrides.SpiritTakerTarget == role))
                Overrides.SpiritTakerTarget = role;
        }
    }
}
