using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P4CrystallizeTime;

public sealed class FruP4CrystallizeTimeSettingsWindow
{
    private static (string Label, CrystallizeDebuff[]? Debuffs)[] PlayerChoices =>
    [
        (Loc.T("Random"), null),
        (Loc.T("Red + Ice"), [CrystallizeDebuff.RedIce]),
        (Loc.T("Red + Aero"), [CrystallizeDebuff.RedAero]),
        (Loc.T("Blue + Darkness"), [CrystallizeDebuff.BlueDarkness]),
        (Loc.T("Blue + Ice / Water / Eruption"), [CrystallizeDebuff.BlueIce, CrystallizeDebuff.BlueWater, CrystallizeDebuff.BlueEruption]),
    ];

    private const int RedIceChoice = 1;

    private int selected;
    private bool taiwan;

    public FruP4CrystallizeTimeStateOverrides Overrides { get; } = new();

    // Taiwan's strat takes the Attack marks, and stands the same whichever corner is safe. A row that
    // isn't shown forces nothing.
    public void ShowRegion(string? region)
    {
        taiwan = region == "TW";
        if (taiwan) Overrides.Corner = null;
        else Overrides.PlayerMark = null;
        if (!taiwan || selected != RedIceChoice) Overrides.PlayerIsLoneIce = null;
        if (Overrides.PlayerIsLoneIce != null) Overrides.SlowNorthwest = null;
    }

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) Reset();
        if (SettingsGrid.Begin("##frup4crystallize"))
        {
            SettingsGrid.FightOnlyNote();
            SettingsGrid.Row(Loc.T("Your debuffs:"));
            SettingsGrid.ItemWidth(300);
            var labels = Array.ConvertAll(PlayerChoices, c => c.Label);
            if (ImGui.Combo("##ctplayer", ref selected, labels, labels.Length)) Select(selected);

            if (taiwan && selected == RedIceChoice) DrawRedIce();
            if (taiwan) DrawMark();
            if (Overrides.PlayerIsLoneIce == null) DrawSlow();
            if (!taiwan) DrawCorner();
            SettingsGrid.End();
        }
    }

    // The pick decides which hourglasses are slowed.
    private void DrawRedIce()
    {
        var lone = Overrides.PlayerIsLoneIce;
        SettingsGrid.Row(Loc.T("Your red ice:"));
        if (ImGui.RadioButton(Loc.T("Auto##ctredice"), lone == null)) Overrides.PlayerIsLoneIce = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Sprints north##ctredice"), lone == true)) Overrides.PlayerIsLoneIce = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Walks to Eruption##ctredice"), lone == false)) Overrides.PlayerIsLoneIce = false;
    }

    private void DrawSlow()
    {
        var slow = Overrides.SlowNorthwest;
        SettingsGrid.Row(Loc.T("Slowed hourglasses:"));
        if (ImGui.RadioButton(Loc.T("Auto##ctslow"), slow == null)) Overrides.SlowNorthwest = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("NW + SE##ctslow"), slow == true)) Overrides.SlowNorthwest = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("NE + SW##ctslow"), slow == false)) Overrides.SlowNorthwest = false;
    }

    private void DrawMark()
    {
        var mark = Overrides.PlayerMark;
        SettingsGrid.Row(Loc.T("Your Attack mark:"));
        if (ImGui.RadioButton(Loc.T("Auto##ctmark"), mark == null)) Overrides.PlayerMark = null;
        for (var number = 1; number <= 4; number++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{number}##ctmark", mark == number)) Overrides.PlayerMark = number;
        }
    }

    private void DrawCorner()
    {
        var corner = Overrides.Corner;
        SettingsGrid.Row(Loc.T("Last safe corner:"));
        if (ImGui.RadioButton(Loc.T("Auto##ctcorner"), corner == null)) Overrides.Corner = null;
        foreach (var choice in Enum.GetValues<CrystallizeCorner>())
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{CornerLabel(choice)}##ctcorner", corner == choice)) Overrides.Corner = choice;
        }
    }

    private static string CornerLabel(CrystallizeCorner corner) => corner switch
    {
        CrystallizeCorner.NW => Loc.T("NW"),
        CrystallizeCorner.NE => Loc.T("NE"),
        CrystallizeCorner.SE => Loc.T("SE"),
        _ => Loc.T("SW"),
    };

    private void Select(int index)
    {
        selected = index;
        Overrides.PlayerDebuffs = PlayerChoices[index].Debuffs;
    }

    private void Reset()
    {
        Select(0);
        Overrides.PlayerIsLoneIce = null;
        Overrides.PlayerMark = null;
        Overrides.SlowNorthwest = null;
        Overrides.Corner = null;
    }
}
