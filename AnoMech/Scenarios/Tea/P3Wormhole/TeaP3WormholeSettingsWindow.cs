using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P3Wormhole;

public sealed class TeaP3WormholeSettingsWindow
{
    public TeaP3WormholeStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private static string[] BruteJusticeLabels => [Loc.T("Random"), Loc.T("NW (4/1)"), Loc.T("NE (3/2)")];
    private static string[] PuddleLabels => [Loc.T("Random"), Loc.T("WNW + ESE"), Loc.T("WSW + ENE")];
    private static string[] NumberLabels => [Loc.T("Random"), "1", "2", "3", "4", "5", "6", "7", "8"];
    private static string[] YesNoLabels => [Loc.T("Random"), Loc.T("Yes"), Loc.T("No")];

    // Solo, the player's own rows sit in this panel; a host assigns seats from the Multiplayer window.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.BruteJusticeNorthWest = null;
            Overrides.PuddlesMirrored = null;
            if (solo)
            {
                Overrides.Number.Mine = null;
                Overrides.Enumeration.Mine = null;
            }
        }

        if (!SettingsGrid.Begin("##teap3")) return;
        SettingsGrid.Row(Loc.T("Wormhole Brute Justice:"));
        var side = Overrides.BruteJusticeNorthWest is { } northWest ? northWest ? 1 : 2 : 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teap3bj", ref side, BruteJusticeLabels, BruteJusticeLabels.Length))
            Overrides.BruteJusticeNorthWest = side == 0 ? null : side == 1;

        SettingsGrid.Row(Loc.T("Wormholes:"));
        var puddles = Overrides.PuddlesMirrored is { } mirrored ? mirrored ? 2 : 1 : 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teap3puddles", ref puddles, PuddleLabels, PuddleLabels.Length))
            Overrides.PuddlesMirrored = puddles == 0 ? null : puddles == 2;

        if (solo) DrawPlayerRows();
        SettingsGrid.End();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.Number.Clear();
            Overrides.Enumeration.Clear();
        }
        if (SettingsGrid.Begin("##teap3players"))
        {
            editingSeat = SettingsGrid.SeatRow("##teap3seat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow(Loc.T("Numbers set:"), Overrides.Number);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        SettingsGrid.Row(PerRole.SeatsActive ? Loc.T("Wormhole number:") : Loc.T("Your Wormhole number:"));
        var number = Overrides.Number.Effective(editingSeat) ?? 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teap3number", ref number, NumberLabels, NumberLabels.Length))
            Overrides.Number.Set(editingSeat, number == 0 ? null : number);

        SettingsGrid.Row(PerRole.SeatsActive ? Loc.T("Enumeration (DPS):") : Loc.T("Your Enumeration (DPS):"));
        var enumeration = Overrides.Enumeration.Effective(editingSeat) is { } yes ? yes ? 1 : 2 : 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teap3enumeration", ref enumeration, YesNoLabels, YesNoLabels.Length))
            Overrides.Enumeration.Set(editingSeat, enumeration == 0 ? null : enumeration == 1);
    }
}
