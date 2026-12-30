using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P1Pantokrator;

public sealed class TopP1PantokratorSettingsWindow
{
    public TopP1PantokratorStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private static string[] NumberLabels => [Loc.T("Random"), "1", "2", "3", "4"];

    private static string[] FlameLabels =>
    [
        Loc.T("Random"), Loc.T("N and S"), Loc.T("NNE and SSW"), Loc.T("ENE and WSW"),
        Loc.T("E and W"), Loc.T("ESE and WNW"), Loc.T("SSE and NNW"),
    ];

    // Solo, the player's own number sits in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.FirstFlames = null;
            Overrides.Clockwise = null;
            if (!PerRole.SeatsActive) Overrides.Number.Mine = null;
        }
        if (SettingsGrid.Begin("##toppantokrator"))
        {
            DrawFirstFlames();
            DrawRotation();
            if (!PerRole.SeatsActive) DrawPlayerRows();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button(Loc.T("Auto"))) Overrides.Number.Clear();
        if (SettingsGrid.Begin("##toppantokratorplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##toppkseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow(Loc.T("Numbers set:"), Overrides.Number);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawFirstFlames()
    {
        SettingsGrid.Row(Loc.T("First flames:"));
        var choice = Overrides.FirstFlames + 1 ?? 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##toppkflames", ref choice, FlameLabels, FlameLabels.Length))
            Overrides.FirstFlames = choice == 0 ? null : choice - 1;
    }

    private void DrawRotation()
    {
        var v = Overrides.Clockwise;
        SettingsGrid.Row(Loc.T("Rotation:"));
        if (ImGui.RadioButton(Loc.T("Auto##toppkrot"), v == null)) Overrides.Clockwise = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("CW##toppkrot"), v == true)) Overrides.Clockwise = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("CCW##toppkrot"), v == false)) Overrides.Clockwise = false;
    }

    private void DrawPlayerRows()
    {
        SettingsGrid.Row(PerRole.SeatsActive ? Loc.T("number:") : Loc.T("Your number:"));
        var number = Overrides.Number.Effective(editingSeat) ?? 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##toppknumber", ref number, NumberLabels, NumberLabels.Length))
            Overrides.Number.Set(editingSeat, number == 0 ? null : number);
    }
}
