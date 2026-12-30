using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Uwu.PrimalRoulette;

public class PrimalRouletteSettingsWindow
{
    public PrimalRouletteStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.Order = PrimalOrder.Random;
            Overrides.PlayerViscous = ViscousTurn.Random;
        }

        if (SettingsGrid.Begin("##primalroulette"))
        {
            DrawOrder();
            DrawViscous();
            SettingsGrid.End();
        }
    }

    private void DrawOrder()
    {
        var v = Overrides.Order;
        SettingsGrid.Row(Loc.T("Primals:"));
        if (ImGui.RadioButton(Loc.T("Random##primalorder"), v == PrimalOrder.Random)) Overrides.Order = PrimalOrder.Random;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Ifrit, Garuda, Titan##primalorder"), v == PrimalOrder.IfritGarudaTitan)) Overrides.Order = PrimalOrder.IfritGarudaTitan;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Garuda, Ifrit, Titan##primalorder"), v == PrimalOrder.GarudaIfritTitan)) Overrides.Order = PrimalOrder.GarudaIfritTitan;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Titan, Ifrit, Garuda##primalorder"), v == PrimalOrder.TitanIfritGaruda)) Overrides.Order = PrimalOrder.TitanIfritGaruda;
    }

    private void DrawViscous()
    {
        var v = Overrides.PlayerViscous;
        SettingsGrid.Row(Loc.T("My Viscous Aetheroplasm:"));
        if (ImGui.RadioButton(Loc.T("Random##viscousturn"), v == ViscousTurn.Random)) Overrides.PlayerViscous = ViscousTurn.Random;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("First##viscousturn"), v == ViscousTurn.First)) Overrides.PlayerViscous = ViscousTurn.First;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Second##viscousturn"), v == ViscousTurn.Second)) Overrides.PlayerViscous = ViscousTurn.Second;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Third##viscousturn"), v == ViscousTurn.Third)) Overrides.PlayerViscous = ViscousTurn.Third;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("None##viscousturn"), v == ViscousTurn.None)) Overrides.PlayerViscous = ViscousTurn.None;
    }
}
