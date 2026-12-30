using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P1UtopianSky;

public sealed class FruP1UtopianSkySettingsWindow
{
    public FruP1UtopianSkyStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetAll();
        if (SettingsGrid.Begin("##frup1utopian"))
        {
            SettingsGrid.FightOnlyNote();
            DrawElement();
            DrawSafeLane();
            DrawRaisedImage();
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Fire = null;
        Overrides.SafeLane = null;
        Overrides.RaisedImage = null;
    }

    private void DrawElement()
    {
        var v = Overrides.Fire;
        SettingsGrid.Row(Loc.T("Element:"));
        if (ImGui.RadioButton(Loc.T("Auto##uselement"), v == null)) Overrides.Fire = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Fire (stacks)##uselement"), v == true)) Overrides.Fire = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Lightning (spread)##uselement"), v == false)) Overrides.Fire = false;
    }

    private void DrawSafeLane()
    {
        SettingsGrid.Row(Loc.T("Safe lane:"));
        if (ImGui.RadioButton(Loc.T("Auto##uslane"), Overrides.SafeLane == null)) Overrides.PickSafeLane(null);
        for (var lane = 0; lane < FruP1UtopianSkyState.Lanes; lane++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{Direction.All[lane].Name()} - {Direction.All[lane].Flip().Name()}##uslane", Overrides.SafeLane == lane))
                Overrides.PickSafeLane(lane);
        }
    }

    private void DrawRaisedImage()
    {
        SettingsGrid.Row(Loc.T("Image raising a hand:"));
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(Loc.T("Pick your own clock spot to see a raised hand behind you, or the one opposite to have your partner move first."));
        if (ImGui.RadioButton(Loc.T("Auto##usraised"), Overrides.RaisedImage == null)) Overrides.PickRaisedImage(null);
        for (var image = 0; image < FruP1UtopianSkyState.Images; image++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{Direction.All[image].Name()}##usraised", Overrides.RaisedImage == image))
                Overrides.PickRaisedImage(image);
        }
    }
}
