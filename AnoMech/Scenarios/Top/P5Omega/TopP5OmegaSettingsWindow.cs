using System;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P5Omega;

public sealed class TopP5OmegaSettingsWindow
{
    public TopP5OmegaStateOverrides Overrides { get; } = new();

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
        if (SettingsGrid.Begin("##p5omega"))
        {
            DrawAttack(Loc.T("First F attack:"),  "1f", OmegaAttack.Legs,   Loc.T("Legs"),   OmegaAttack.Staff,  Loc.T("Staff"),
                       () => Overrides.FirstFAttack,  v => Overrides.FirstFAttack  = v);
            DrawAttack(Loc.T("First M attack:"),  "1m", OmegaAttack.Sword,  Loc.T("Sword"),  OmegaAttack.Shield, Loc.T("Shield"),
                       () => Overrides.FirstMAttack,  v => Overrides.FirstMAttack  = v);
            DrawAttack(Loc.T("Second F attack:"), "2f", OmegaAttack.Legs,   Loc.T("Legs"),   OmegaAttack.Staff,  Loc.T("Staff"),
                       () => Overrides.SecondFAttack, v => Overrides.SecondFAttack = v);
            DrawAttack(Loc.T("Second M attack:"), "2m", OmegaAttack.Sword,  Loc.T("Sword"),  OmegaAttack.Shield, Loc.T("Shield"),
                       () => Overrides.SecondMAttack, v => Overrides.SecondMAttack = v);
            DrawWaveCannon();
            DrawMonitorSide();
            DrawBeetleSpawn();
            if (solo)
            {
                DrawExtraDynamis();
                DrawHelloWorldOrder();
                DrawHelloWorldType();
            }
            SettingsGrid.End();
        }
        if (solo) DrawForceButtons();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button(Loc.T("Auto"))) ResetPerPlayer();
        if (SettingsGrid.Begin("##p5omegaplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##omegaseat", editingSeat);
            DrawExtraDynamis();
            DrawHelloWorldOrder();
            DrawHelloWorldType();
            SettingsGrid.ForcedRecapRow(Loc.T("Hello World set:"), Overrides.HelloWorldOrder);
            SettingsGrid.ForcedRecapRow(Loc.T("Extra dynamis set:"), Overrides.ExtraDynamis);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
        DrawForceButtons();
    }

    private void ResetFight()
    {
        Overrides.FirstFAttack = null;
        Overrides.FirstMAttack = null;
        Overrides.SecondFAttack = null;
        Overrides.SecondMAttack = null;
        Overrides.FirstWaveCannonFront = null;
        Overrides.MonitorSide = null;
        Overrides.BettleSpawnDirection = null;
    }

    private void ResetPerPlayer()
    {
        Overrides.ExtraDynamis.Clear();
        Overrides.HelloWorldOrder.Clear();
        Overrides.HelloWorldType.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.ExtraDynamis.Mine = null;
        Overrides.HelloWorldOrder.Mine = null;
        Overrides.HelloWorldType.Mine = null;
    }

    private static void DrawAttack(string label, string suffix,
                                   OmegaAttack optionA, string nameA,
                                   OmegaAttack optionB, string nameB,
                                   Func<OmegaAttack?> get, Action<OmegaAttack?> set)
    {
        var v = get();
        SettingsGrid.Row(label);
        if (ImGui.RadioButton(Loc.F("Auto##{0}", suffix),    v == null))     set(null);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{nameA}##{suffix}", v == optionA))  set(optionA);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{nameB}##{suffix}", v == optionB))  set(optionB);
    }

    private void DrawWaveCannon()
    {
        var v = Overrides.FirstWaveCannonFront;
        SettingsGrid.Row(Loc.T("Diffuse Wave Cannon:"));
        if (ImGui.RadioButton(Loc.T("Auto##wc"),       v == null))  Overrides.FirstWaveCannonFront = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Horizontal##wc"), v == false)) Overrides.FirstWaveCannonFront = false;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Vertical##wc"),   v == true))  Overrides.FirstWaveCannonFront = true;
    }

    private void DrawMonitorSide()
    {
        var v = Overrides.MonitorSide;
        SettingsGrid.Row(Loc.T("Monitor side:"));
        if (ImGui.RadioButton(Loc.T("Auto##mon"),  v == null))               Overrides.MonitorSide = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Left##mon"),  v == MonitorSide.Left))   Overrides.MonitorSide = MonitorSide.Left;
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Right##mon"), v == MonitorSide.Right))  Overrides.MonitorSide = MonitorSide.Right;
    }

    private void DrawBeetleSpawn()
    {
        SettingsGrid.Row(Loc.T("Beetle spawn:"));
        if (ImGui.RadioButton(Loc.T("Auto##beetle"), Overrides.BettleSpawnDirection == null)) Overrides.BettleSpawnDirection = null;
        foreach (var d in Direction.Cardinal)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{d.Name()}##beetle", Overrides.BettleSpawnDirection == d)) Overrides.BettleSpawnDirection = d;
        }
    }

    private void DrawExtraDynamis()
    {
        var v = Overrides.ExtraDynamis.Effective(editingSeat);
        SettingsGrid.PlayerRow(Loc.T("extra dynamis stack:"));
        if (ImGui.RadioButton(Loc.T("Auto##dyn"), v == null))  Overrides.ExtraDynamis.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("No##dyn"),   v == false)) Overrides.ExtraDynamis.Set(editingSeat, false);
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Yes##dyn"),  v == true))  Overrides.ExtraDynamis.Set(editingSeat, true);
    }

    private void DrawHelloWorldOrder()
    {
        var v = Overrides.HelloWorldOrder.Effective(editingSeat);
        SettingsGrid.PlayerRow(Loc.T("Hello World order:"));
        if (ImGui.RadioButton(Loc.T("Auto##hwo"),   v == null))                          SetOrder(null);
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Any##hwo"),    v == HelloWorldOrderOption.Any))     SetOrder(HelloWorldOrderOption.Any);
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("First##hwo"),  v == HelloWorldOrderOption.First))   SetOrder(HelloWorldOrderOption.First);
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Second##hwo"), v == HelloWorldOrderOption.Second))  SetOrder(HelloWorldOrderOption.Second);
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("None##hwo"),   v == HelloWorldOrderOption.None))    SetOrder(HelloWorldOrderOption.None);
    }

    private void DrawHelloWorldType()
    {
        var v = Overrides.HelloWorldType.Effective(editingSeat);
        SettingsGrid.PlayerRow(Loc.T("Hello World type:"));
        if (ImGui.RadioButton(Loc.T("Auto##hwt"), v == null))                        Overrides.HelloWorldType.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Near##hwt"), v == HelloWorldTypeOption.Near))   Overrides.HelloWorldType.Set(editingSeat, HelloWorldTypeOption.Near);
        ImGui.SameLine();
        if (ImGui.RadioButton(Loc.T("Far##hwt"),  v == HelloWorldTypeOption.Far))    Overrides.HelloWorldType.Set(editingSeat, HelloWorldTypeOption.Far);
    }

    private void SetOrder(HelloWorldOrderOption? option) => Overrides.HelloWorldOrder.Set(editingSeat, option);

    private void DrawForceButtons()
    {
        var who = PerRole.SeatsActive ? $" ({SettingsGrid.RoleLabel(editingSeat)})" : "";
        if (ImGui.Button(Loc.F("Force take monitor{0}", who)))
        {
            Overrides.ExtraDynamis.Set(editingSeat, true);
            SetOrder(HelloWorldOrderOption.Second);
        }
        ImGui.SameLine();
        if (ImGui.Button(Loc.F("Force take tether{0}", who)))
        {
            Overrides.ExtraDynamis.Set(editingSeat, true);
            SetOrder(HelloWorldOrderOption.First);
        }
    }
}
