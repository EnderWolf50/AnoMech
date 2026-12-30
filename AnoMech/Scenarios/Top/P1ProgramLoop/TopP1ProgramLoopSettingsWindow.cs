using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P1ProgramLoop;

public sealed class TopP1ProgramLoopSettingsWindow
{
    public TopP1ProgramLoopStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private static string[] NumberLabels => [Loc.T("Random"), "1", "2", "3", "4"];

    // Solo, the player's own number sits in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        if (PerRole.SeatsActive) return;
        if (ImGui.Button(Loc.T("Auto"))) Overrides.Number.Mine = null;
        if (SettingsGrid.Begin("##topprogramloop"))
        {
            DrawPlayerRows();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button(Loc.T("Auto"))) Overrides.Number.Clear();
        if (SettingsGrid.Begin("##topprogramloopplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##topplseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow(Loc.T("Numbers set:"), Overrides.Number);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        SettingsGrid.Row(PerRole.SeatsActive ? Loc.T("number:") : Loc.T("Your number:"));
        var number = Overrides.Number.Effective(editingSeat) ?? 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##topplnumber", ref number, NumberLabels, NumberLabels.Length))
            Overrides.Number.Set(editingSeat, number == 0 ? null : number);
    }
}
