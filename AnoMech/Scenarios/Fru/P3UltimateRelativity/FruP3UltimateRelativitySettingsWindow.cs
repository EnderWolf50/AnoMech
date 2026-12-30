using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P3UltimateRelativity;

public sealed class FruP3UltimateRelativitySettingsWindow
{
    public FruP3UltimateRelativityStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.DpsIce = null;
            Overrides.PlayerMark = null;
        }
        if (SettingsGrid.Begin("##frup3relativity"))
        {
            SettingsGrid.FightOnlyNote();
            var v = Overrides.DpsIce;
            SettingsGrid.Row(Loc.T("Dark Blizzard:"));
            if (ImGui.RadioButton(Loc.T("Auto##urice"), v == null)) Overrides.DpsIce = null;
            ImGui.SameLine();
            if (ImGui.RadioButton(Loc.T("Long DPS##urice"), v == true)) Overrides.DpsIce = true;
            ImGui.SameLine();
            if (ImGui.RadioButton(Loc.T("Short support##urice"), v == false)) Overrides.DpsIce = false;

            var mark = Overrides.PlayerMark;
            SettingsGrid.Row(Loc.T("Your mark, tank or healer:"));
            if (ImGui.RadioButton(Loc.T("Auto##urmark"), mark == null)) Overrides.PlayerMark = null;
            MarkChoices(RelativityMark.Attack3, RelativityMark.Ignore1, RelativityMark.Bind1, RelativityMark.Bind2);
            SettingsGrid.Row(Loc.T("Your mark, DPS:"));
            if (ImGui.RadioButton(Loc.T("Auto##urmarkdps"), mark == null)) Overrides.PlayerMark = null;
            MarkChoices(RelativityMark.Attack1, RelativityMark.Attack2, RelativityMark.Ignore2, RelativityMark.Bind3);
            SettingsGrid.End();
        }
    }

    private void MarkChoices(params RelativityMark[] marks)
    {
        foreach (var mark in marks)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{Label(mark)}##urmark", Overrides.PlayerMark == mark)) Overrides.PlayerMark = mark;
        }
    }

    public static string Label(RelativityMark mark) => mark switch
    {
        RelativityMark.Attack1 => Loc.T("Attack 1"),
        RelativityMark.Attack2 => Loc.T("Attack 2"),
        RelativityMark.Attack3 => Loc.T("Attack 3"),
        RelativityMark.Ignore1 => Loc.T("Ignore 1"),
        RelativityMark.Ignore2 => Loc.T("Ignore 2"),
        RelativityMark.Bind1 => Loc.T("Bind 1"),
        RelativityMark.Bind2 => Loc.T("Bind 2"),
        _ => Loc.T("Bind 3"),
    };
}
