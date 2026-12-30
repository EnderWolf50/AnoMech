using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.UserActions;

// How using an action participates in the player's linear combo right now.
internal enum ComboRole { None, Starter, Continuation }

// Queries the player's live linear-combo state (ActionManager.Combo) against the Action
// sheet's ActionCombo chain. Shared by the combo and resource-gen handlers (resource
// gen is combo-gated). Reads the PRE-advance state, so callers that also advance the
// combo (ActionEffectHandler) must query before firing. Combo routes (Gnashing Fang etc.) use
// a separate system and aren't covered.
//
// All id comparisons go through GetAdjustedActionId: an action that upgrades with level
// (Hakaze->Gyofu, Split Shot->Heated Split Shot) is pressed as the upgraded id, but the
// sheet records combos against the base id — adjusting both sides makes them match
// regardless of which form the game stored, so upgraded chains combo like any other.
internal static unsafe class PlayerCombo
{
    // Actions the sheet doesn't chain but the game combos as another: RDM's enchanted melee, whose swap
    // is gone by the time the press resolves, having spent the mana it read; Verholy, which leads
    // into Scorch as Verflare does though the sheet names only Verflare; and DRG's Raiden Thrust and
    // Draconian Fury, whose swap is gone with the Draconian Fire they spend.
    private static readonly Dictionary<uint, uint> ComboForms = new()
    {
        [7527] = 7504, [45960] = 7504, // Enchanted Riposte
        [7528] = 7512, [45961] = 7512, // Enchanted Zwerchhau
        [7529] = 7516, [45962] = 7516, // Enchanted Redoublement
        [7411] = 2866, [7412] = 2868, [7413] = 2873, // Heated Machinist combo
        [7526] = 7525,                 // Verholy
        [16479] = 75, [25770] = 86,    // Raiden Thrust, Draconian Fury
    };

    // The ids the server's combo marker carries where it isn't the action's own (combat logs), which
    // the client compares with the sheet's to light the next button.
    private static readonly Dictionary<uint, uint> MarkerIds = new()
    {
        [7527] = 7504, [45960] = 7504, // Enchanted Riposte
        [7528] = 7512, [45961] = 7512, // Enchanted Zwerchhau
    };

    internal static uint MarkerId(uint actionId) => MarkerIds.GetValueOrDefault(actionId, actionId);

    // The second action a step combos from, where the sheet has room for one: Drakesbane follows Fang
    // and Claw (the sheet's) and Wheeling Thrust.
    private static readonly Dictionary<uint, uint> OtherPrerequisites = new() { [36952] = 3556 };

    private static uint ComboId(uint actionId) => ComboForms.GetValueOrDefault(actionId, actionId);

    // The hotbar's ActionCombo rows point to the base shot IDs at every sync level.
    internal static (uint Action, float Remaining)? MachinistNextState(uint actionId, ComboRole role)
        => (ComboId(actionId), role) switch
        {
            (2866, ComboRole.Starter) => (2866u, 30f),
            (2868, ComboRole.Continuation) => (2868u, 30f),
            (2873, _) or (2868, ComboRole.None) => (0u, 0f),
            _ => null,
        };

    // The action `actionId` combos from (0 = it isn't a continuation), and whether it leaves a running
    // combo alone.
    private static (uint Prerequisite, bool PreservesCombo) SheetOf(uint actionId)
    {
        var sheet = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>();
        return sheet.TryGetRow(actionId, out var row) ? (row.ActionCombo.RowId, row.PreservesCombo) : (0, true);
    }

    internal static bool Preserves(uint actionId) => SheetOf(actionId).PreservesCombo;

    // Classifies how using `actionId` now participates in a linear combo: Continuation
    // (correctly follows the active combo, so it gets its bonus), Starter (begins one, ending any
    // other), or None (leaves the combo alone, or a continuation used out of order → doesn't advance).
    public static ComboRole RoleOf(uint actionId)
    {
        var am = ActionManager.Instance();
        if (am == null) return ComboRole.None;

        if (PlayerJob.Current == JobId.Viper && Jobs.ViperBasicCombo.RoleOf(actionId, am->Combo.Action, am->Combo.Timer) is { } viper) return viper;
        // The server marks every action the sheet doesn't say preserves the combo, and none that it does:
        // Gnashing Fang, Scarlet Delirium, Vicewinder and Confiteor run their routes beside the basic
        // combo, a Red Mage's spells end it (combat logs, 877 actions without a marker and 511 with).
        if (Preserves(actionId)) return ComboRole.None;
        actionId = ComboId(actionId);
        var prereq = SheetOf(actionId).Prerequisite;
        if (prereq != 0 && PlayerJob.Current == JobId.Samurai && Jobs.SamuraiStateHandler.IgnoresComboOrder(actionId))
            return ComboRole.Continuation;
        if (prereq != 0)
            return am->Combo.Timer > 0f && (Follows(actionId, prereq, am->Combo.Action)
                    || am->GetAdjustedActionId(am->Combo.Action) == am->GetAdjustedActionId(prereq))
                ? ComboRole.Continuation : ComboRole.None;
        return ComboRole.Starter;
    }

    // True while using `actionId` correctly continues the active combo (gets its bonus).
    public static bool IsActiveContinuation(uint actionId) => RoleOf(actionId) == ComboRole.Continuation;

    internal static void Seed(uint actionId, float remaining)
    {
        var am = ActionManager.Instance();
        if (am == null) return;
        am->Combo.Action = remaining > 0f ? actionId : 0;
        am->Combo.Timer = System.Math.Max(0f, remaining);
    }

    // Whether `actionId` combos from `previous` by id alone, level upgrades aside.
    internal static bool Follows(uint actionId, uint prerequisite, uint previous)
        => ComboId(previous) == ComboId(prerequisite)
            || OtherPrerequisites.TryGetValue(actionId, out var other) && previous == other;
}
