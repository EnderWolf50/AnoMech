using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P3UltimateRelativity;

public sealed class FruP3UltimateRelativitySettingsWindow
{
    private bool marksPlaced;
    private PartyRole? seat;

    public FruP3UltimateRelativityStateOverrides Overrides { get; } = new();

    // NA's strat places no marks, so the two fires of one kind are the same pick there.
    public void Show(string? region, PartyRole? playerSeat)
    {
        marksPlaced = region is "JP" or "TW";
        seat = playerSeat;
    }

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
            if (seat is { } role) DrawFire(role);
            DrawIce();
            SettingsGrid.End();
        }
    }

    // The picks a seat can take, one per mark, or one per fire where no marks are placed.
    public static IReadOnlyList<RelativityMark> Choices(PartyRole role, bool marksPlaced)
    {
        RelativityMark[] marks = role.IsDps()
            ? [RelativityMark.Attack1, RelativityMark.Attack2, RelativityMark.Ignore2, RelativityMark.Bind3]
            : [RelativityMark.Attack3, RelativityMark.Ignore1, RelativityMark.Bind1, RelativityMark.Bind2];
        return marksPlaced ? marks : marks.DistinctBy(FruP3UltimateRelativityState.MarkedDebuff).ToArray();
    }

    private void DrawFire(PartyRole role)
    {
        var choices = Choices(role, marksPlaced);
        var picked = choices.Cast<RelativityMark?>().FirstOrDefault(choice => Picked(choice!.Value));
        SettingsGrid.Row(Loc.T("Your fire:"));
        if (ImGui.RadioButton(Loc.T("Auto##urfire"), picked == null)) Overrides.PlayerMark = null;
        foreach (var choice in choices)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{FireLabel(choice, marksPlaced)}##urfire", picked == choice)) Overrides.PlayerMark = choice;
            if (marksPlaced && ImGui.IsItemHovered()) ImGui.SetTooltip(Loc.F("Marked {0}", Label(choice)));
        }
    }

    private bool Picked(RelativityMark choice) => Overrides.PlayerMark is { } mark
        && (marksPlaced ? mark == choice : FruP3UltimateRelativityState.MarkedDebuff(mark) == FruP3UltimateRelativityState.MarkedDebuff(choice));

    private void DrawIce()
    {
        var ice = Overrides.DpsIce;
        SettingsGrid.Row(Loc.T("Dark Blizzard:"));
        if (ImGui.RadioButton(Loc.T("Auto##urice"), ice == null)) Overrides.DpsIce = null;
        IceChoice(Loc.T("Early tank or healer"), false);
        IceChoice(Loc.T("Late DPS"), true);
    }

    private void IceChoice(string label, bool dps)
    {
        ImGui.SameLine();
        if (ImGui.RadioButton($"{label}##urice", Overrides.DpsIce == dps)) Overrides.DpsIce = dps;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(Loc.T("That player gets Dark Blizzard in place of the fire. Everyone else is unchanged."));
    }

    private static string FireLabel(RelativityMark mark, bool numbered) => mark switch
    {
        RelativityMark.Attack1 when numbered => Loc.T("Early fire 1"),
        RelativityMark.Attack2 when numbered => Loc.T("Early fire 2"),
        RelativityMark.Bind1 when numbered => Loc.T("Late fire 1"),
        RelativityMark.Bind2 when numbered => Loc.T("Late fire 2"),
        RelativityMark.Attack1 or RelativityMark.Attack2 or RelativityMark.Attack3 => Loc.T("Early fire"),
        RelativityMark.Ignore1 or RelativityMark.Ignore2 => Loc.T("Mid fire"),
        _ => Loc.T("Late fire"),
    };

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
