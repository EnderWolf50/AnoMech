using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P3HelloWorld;

public sealed class TopP3HelloWorldSettingsWindow
{
    public TopP3HelloWorldStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private static string[] ColorLabels => [Loc.T("Random"), Loc.T("Red"), Loc.T("Blue")];
    private static string[] RoleLabels => [Loc.T("Random"), .. Enum.GetValues<HelloWorldRole>().Select(RoleLabel)];

    public static string RoleLabel(HelloWorldRole role) => role switch
    {
        HelloWorldRole.Defamation => Loc.T("Defamation"),
        HelloWorldRole.Remote => Loc.T("Blue tether"),
        HelloWorldRole.Stack => Loc.T("Stack"),
        _ => Loc.T("Red/green tether"),
    };

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.RedDefamations = null;
            if (solo) Overrides.Role.Mine = null;
        }

        if (!SettingsGrid.Begin("##topp3helloworld")) return;
        SettingsGrid.Row(Loc.T("Defamation rot:"));
        var color = Overrides.RedDefamations is { } red ? red ? 1 : 2 : 0;
        SettingsGrid.ItemWidth(200);
        if (ImGui.Combo("##topp3helloworldrot", ref color, ColorLabels, ColorLabels.Length))
            Overrides.RedDefamations = color == 0 ? null : color == 1;
        if (solo) DrawPlayerRows();
        SettingsGrid.End();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button(Loc.T("Auto"))) Overrides.Role.Clear();
        if (SettingsGrid.Begin("##topp3helloworldplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##topp3helloworldseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow(Loc.T("First patches set:"), Overrides.Role);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        SettingsGrid.PlayerRow(Loc.T("first patch:"));
        var role = Overrides.Role.Effective(editingSeat) is { } set ? (int)set + 1 : 0;
        SettingsGrid.ItemWidth(200);
        if (ImGui.Combo("##topp3helloworldrole", ref role, RoleLabels, RoleLabels.Length))
            Overrides.Role.Set(editingSeat, role == 0 ? null : (HelloWorldRole)(role - 1));
    }
}
