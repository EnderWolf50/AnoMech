using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P4DarklitDragonsong;

public sealed class FruP4DarklitDragonsongSettingsWindow
{
    public FruP4DarklitDragonsongStateOverrides Overrides { get; } = new();

    private bool swapsByDpsWestToEast;

    // A row that isn't shown forces nothing.
    public void ShowRegion(string? region)
    {
        swapsByDpsWestToEast = region is "JP" or "TW";
        if (!swapsByDpsWestToEast || Overrides.PlayerChained != false) Overrides.PlayerSwaps = null;
    }

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.PlayerChained = null;
            Overrides.PlayerSwaps = null;
            Overrides.UsurperNorth = null;
            Overrides.EastWing = null;
        }
        if (SettingsGrid.Begin("##frup4darklit"))
        {
            SettingsGrid.FightOnlyNote();
            DrawPlayer();
            var north = Overrides.UsurperNorth;
            SettingsGrid.Row(Loc.T("Usurper appears:"));
            if (ImGui.RadioButton(Loc.T("Auto##dlspawn"), north == null)) Overrides.UsurperNorth = null;
            ImGui.SameLine();
            if (ImGui.RadioButton(Loc.T("North##dlspawn"), north == true)) Overrides.UsurperNorth = true;
            ImGui.SameLine();
            if (ImGui.RadioButton(Loc.T("South##dlspawn"), north == false)) Overrides.UsurperNorth = false;
            var v = Overrides.EastWing;
            SettingsGrid.Row(Loc.T("Hallowed Wings:"));
            if (ImGui.RadioButton(Loc.T("Auto##dlwing"), v == null)) Overrides.EastWing = null;
            ImGui.SameLine();
            if (ImGui.RadioButton(Loc.T("East##dlwing"), v == true)) Overrides.EastWing = true;
            ImGui.SameLine();
            if (ImGui.RadioButton(Loc.T("West##dlwing"), v == false)) Overrides.EastWing = false;
            SettingsGrid.End();
        }
    }

    private void DrawPlayer()
    {
        var chained = Overrides.PlayerChained;
        SettingsGrid.Row(Loc.T("Your part:"));
        if (ImGui.RadioButton(Loc.T("Auto##dlpart"), chained == null)) Overrides.PlayerChained = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Chain (tower)##dlpart"), chained == true)) Overrides.PlayerChained = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("No chain (cone)##dlpart"), chained == false)) Overrides.PlayerChained = false;

        if (!swapsByDpsWestToEast || Overrides.PlayerChained != false) return;
        var swaps = Overrides.PlayerSwaps;
        SettingsGrid.Row(Loc.T("You swap for Dark Water:"));
        if (ImGui.RadioButton(Loc.T("Auto##dlswap"), swaps == null)) Overrides.PlayerSwaps = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Yes##dlswap"), swaps == true)) Overrides.PlayerSwaps = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("No##dlswap"), swaps == false)) Overrides.PlayerSwaps = false;
    }
}
