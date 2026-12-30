using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P2MirrorMirror;

public sealed class FruP2MirrorMirrorSettingsWindow
{
    public FruP2MirrorMirrorStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetAll();
        if (SettingsGrid.Begin("##frup2mirrors"))
        {
            SettingsGrid.FightOnlyNote();
            DrawWhiteMirror();
            DrawRedMirrors();
            DrawBanish();
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.WhiteMirror = null;
        Overrides.FirstRedMirror = null;
        Overrides.Pairs = null;
    }

    private void DrawWhiteMirror()
    {
        SettingsGrid.Row(Loc.T("White mirror:"));
        if (ImGui.RadioButton(Loc.T("Auto##mmwhite"), Overrides.WhiteMirror == null)) Overrides.PickWhiteMirror(null);
        for (var mirror = 0; mirror < FruP2MirrorMirrorState.Spots; mirror++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{Direction.All[mirror].Name()}##mmwhite", Overrides.WhiteMirror == mirror))
                Overrides.PickWhiteMirror(mirror);
        }
    }

    private void DrawRedMirrors()
    {
        SettingsGrid.Row(Loc.T("Red mirrors:"));
        if (ImGui.RadioButton(Loc.T("Auto##mmred"), Overrides.FirstRedMirror == null)) Overrides.PickFirstRedMirror(null);
        for (var mirror = 0; mirror < FruP2MirrorMirrorState.Spots; mirror++)
        {
            ImGui.SameLine();
            var second = FruP2MirrorMirrorState.SecondRedMirror(mirror);
            if (ImGui.RadioButton($"{Direction.All[mirror].Name()} - {Direction.All[second].Name()}##mmred", Overrides.FirstRedMirror == mirror))
                Overrides.PickFirstRedMirror(mirror);
        }
    }

    private void DrawBanish()
    {
        var v = Overrides.Pairs;
        SettingsGrid.Row(Loc.T("Banish III:"));
        if (ImGui.RadioButton(Loc.T("Auto##mmbanish"), v == null)) Overrides.Pairs = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Pairs##mmbanish"), v == true)) Overrides.Pairs = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Spread##mmbanish"), v == false)) Overrides.Pairs = false;
    }
}
