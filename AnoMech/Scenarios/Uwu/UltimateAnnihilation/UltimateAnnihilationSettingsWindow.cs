using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Uwu.UltimateAnnihilation;

public class UltimateAnnihilationSettingsWindow
{
    public UltimateAnnihilationStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto")))
        {
            ResetAll();
        }

        if (SettingsGrid.Begin("##ultimateannihilation"))
        {
            DrawIfritCorner();
            DrawSearingWind();
            DrawFlamingCrush();
            SettingsGrid.End();
        }
    }

    private void DrawIfritCorner()
    {
        var v = Overrides.IfritCorner;
        SettingsGrid.Row(Loc.T("Ifrit:"));
        if (ImGui.RadioButton(Loc.T("Random##ifritcorner"), v == IfritCorner.Random)) Overrides.IfritCorner = IfritCorner.Random;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("South-east##ifritcorner"), v == IfritCorner.SouthEast)) Overrides.IfritCorner = IfritCorner.SouthEast;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("South-west##ifritcorner"), v == IfritCorner.SouthWest)) Overrides.IfritCorner = IfritCorner.SouthWest;
    }

    private void DrawSearingWind()
    {
        var v = Overrides.SearingWindOnPlayer;
        SettingsGrid.Row(Loc.T("Searing Wind (Healer Only):"));
        if (ImGui.RadioButton(Loc.T("Random##searingwind"), !v)) Overrides.SearingWindOnPlayer = false;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Me##searingwind"), v)) Overrides.SearingWindOnPlayer = true;
    }

    private void DrawFlamingCrush()
    {
        var v = Overrides.FlamingCrushOnPlayer;
        SettingsGrid.Row(Loc.T("Flaming Crush (DPS Only):"));
        if (ImGui.RadioButton(Loc.T("Random##flamingcrush"), !v)) Overrides.FlamingCrushOnPlayer = false;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Me##flamingcrush"), v)) Overrides.FlamingCrushOnPlayer = true;
    }

    private void ResetAll()
    {
        Overrides.IfritCorner = IfritCorner.Random;
        Overrides.SearingWindOnPlayer = false;
        Overrides.FlamingCrushOnPlayer = false;
    }
}
