using System;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P5Sigma;

public sealed class TopP5SigmaSettingsWindow
{
    public TopP5SigmaStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own picks sit in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button(Loc.T("Auto")))
        {
            ResetFight();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##p5sigma"))
        {
#if DEBUG
            DrawNewNorthA();
#endif
            DrawCloseFar();
            DrawTowerNorthFlip();
#if DEBUG
            DrawNewNorthB();
#endif
            DrawSpinnerRotation();
            DrawOmegaFForm();
            if (solo)
            {
                DrawHelloWorld();
                DrawDynamis();
                DrawMark();
            }
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetPerPlayer();
        if (SettingsGrid.Begin("##p5sigmaplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##sigmaseat", editingSeat);
            DrawHelloWorld();
            DrawDynamis();
            DrawMark();
            SettingsGrid.ForcedRecapRow(Loc.T("Hello World set:"), Overrides.HelloWorld);
            SettingsGrid.ForcedRecapRow(Loc.T("Dynamis set:"), Overrides.Dynamis);
            SettingsGrid.ForcedRecapRow(Loc.T("Marks set:"), Overrides.Mark);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void ResetFight()
    {
#if DEBUG
        Overrides.NewNorthA = null;
        Overrides.NewNorthB = null;
#endif
        Overrides.CloseFarTether = null;
        Overrides.TowerNorthFlip = null;
        Overrides.SpinnerRotation = null;
        Overrides.OmegaFForm = null;
    }

    private void ResetPerPlayer()
    {
        Overrides.HelloWorld.Clear();
        Overrides.Dynamis.Clear();
        Overrides.Mark.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.HelloWorld.Mine = null;
        Overrides.Dynamis.Mine = null;
        Overrides.Mark.Mine = null;
    }

#if DEBUG
    private void DrawNewNorthA()
    {
        SettingsGrid.Row("New north (A — sigma resolve):");
        if (ImGui.RadioButton("Auto##northA", Overrides.NewNorthA == null)) Overrides.NewNorthA = null;
        foreach (var d in Direction.All)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{d.Name()}##northA", Overrides.NewNorthA == d)) Overrides.NewNorthA = d;
        }
    }
#endif

    private void DrawCloseFar()
    {
        var v = Overrides.CloseFarTether;
        SettingsGrid.Row(Loc.T("Tether range:"));
        if (ImGui.RadioButton(Loc.T("Auto##cf"),  v == null))            Overrides.CloseFarTether = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Mid##cf"), v == GlitchType.Mid))  Overrides.CloseFarTether = GlitchType.Mid;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Far##cf"),   v == GlitchType.Far))    Overrides.CloseFarTether = GlitchType.Far;
    }

    private void DrawTowerNorthFlip()
    {
        var v = Overrides.TowerNorthFlip;
        SettingsGrid.Row(Loc.T("Tower-north flip:"));
        if (ImGui.RadioButton(Loc.T("Auto##flip"), v == null))  Overrides.TowerNorthFlip = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Yes##flip"),  v == true))  Overrides.TowerNorthFlip = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("No##flip"),   v == false)) Overrides.TowerNorthFlip = false;
    }

#if DEBUG
    private void DrawNewNorthB()
    {
        SettingsGrid.Row("New north (B — second half):");
        if (ImGui.RadioButton("Auto##northB", Overrides.NewNorthB == null)) Overrides.NewNorthB = null;
        foreach (var d in Direction.All)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{d.Name()}##northB", Overrides.NewNorthB == d)) Overrides.NewNorthB = d;
        }
    }
#endif

    private void DrawSpinnerRotation()
    {
        var v = Overrides.SpinnerRotation;
        SettingsGrid.Row(Loc.T("Spinner rotation:"));
        if (ImGui.RadioButton(Loc.T("Auto##spin"), v == null))                       Overrides.SpinnerRotation = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("CW##spin"),   v == Rotation.Clockwise))         Overrides.SpinnerRotation = Rotation.Clockwise;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("CCW##spin"),  v == Rotation.CounterClockwise))  Overrides.SpinnerRotation = Rotation.CounterClockwise;
    }

    private void DrawOmegaFForm()
    {
        var v = Overrides.OmegaFForm;
        SettingsGrid.Row(Loc.T("Omega-F form:"));
        if (ImGui.RadioButton(Loc.T("Auto##form"),       v == null))                  Overrides.OmegaFForm = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Leg blades##form"), v == OmegaAttack.Legs))  Overrides.OmegaFForm = OmegaAttack.Legs;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Staff##form"),      v == OmegaAttack.Staff))      Overrides.OmegaFForm = OmegaAttack.Staff;
    }

    private void DrawHelloWorld()
    {
        var h = Overrides.HelloWorld.Effective(editingSeat);
        SettingsGrid.PlayerRow(Loc.T("Hello World:"));
        if (ImGui.RadioButton(Loc.T("Auto##hw"), h == null)) Overrides.HelloWorld.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Near##hw"), h == HelloWorldOption.Near)) Overrides.HelloWorld.Set(editingSeat, HelloWorldOption.Near);
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Far##hw"),  h == HelloWorldOption.Far))  Overrides.HelloWorld.Set(editingSeat, HelloWorldOption.Far);
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("None##hw"), h == HelloWorldOption.No))   Overrides.HelloWorld.Set(editingSeat, HelloWorldOption.No);
    }

    private void DrawMark()
    {
        var m = Overrides.Mark.Effective(editingSeat);
        SettingsGrid.PlayerRow(Loc.T("Mark (TW strat; sets Dynamis, no Hello World):"));
        if (ImGui.RadioButton(Loc.T("Auto##mark"), m == null)) Overrides.Mark.Set(editingSeat, null);
        foreach (var mark in Enum.GetValues<SigmaMark>())
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{TopP5SigmaStateOverrides.Label(mark)}##mark", m == mark)) Overrides.Mark.Set(editingSeat, mark);
        }
    }

    private void DrawDynamis()
    {
        var d = Overrides.Dynamis.Effective(editingSeat);
        SettingsGrid.PlayerRow(Loc.T("start with Dynamis:"));
        if (ImGui.RadioButton(Loc.T("Auto##dyn"), d == null))  Overrides.Dynamis.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Yes##dyn"),  d == true))  Overrides.Dynamis.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("No##dyn"),   d == false)) Overrides.Dynamis.Set(editingSeat, false);
    }
}
