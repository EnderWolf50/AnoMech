using AnoMech.Core.Native.Implementations;
using AnoMech.Core.SimObjects;
using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Core.UserActions.Jobs;

// Samurai's Sen (Setsu/Getsu/Ka bitfield) and Kaeshi (Tsubame-gaeshi mirror) — the non-scalar
// state a plain ResourceGauge can't hold. Sen count drives the Iaijutsu button
// (1→Higanbana, 2→Tenka Goken, 3→Midare Setsugekka) via GetAdjustedActionId; Kaeshi drives the
// Tsubame-gaeshi mirror. Kenki, statuses, and Meditation stay in the JobActions data table.
//
// This is the reference example for a per-job state handler: gate on job, switch on the executed
// action id, write the gauge struct through a JobGaugeEdit, and combo-gate anything the sheet marks a combo
// bonus (read PRE-advance combo via PlayerCombo — so state handlers run before ActionEffectHandler).
internal sealed unsafe class SamuraiStateHandler : IUserActionHandler
{
    internal const ushort MeikyoShisui = 1233, Meditate = 1231, ThirdEye = 1232, Tengentsu = 3853, TengentsuForesight = 3854;
    private const uint MeditateAction = 7497, Hagakure = 7495;
    private const int KenkiPerSen = 10, KenkiOnBlockedHit = 10, KenkiPerMeditatePulse = 10;
    private const float MeditatePulse = 3f;

    private ActionChannel? meditating;
    private float untilPulse;

    internal static bool IsComboWeaponskill(uint actionId)
        => actionId is >= 7477 and <= 7485 or 25780 or 36963;

    // Meikyo Shisui meets every combo condition.
    internal static bool IgnoresComboOrder(uint actionId)
        => IsComboWeaponskill(actionId) && JobActions.HeldAtPress(MeikyoShisui);

    internal static int SenCount(SenFlags sen) => System.Numerics.BitOperations.PopCount((uint)sen);

    public void OnAction(ActionType actionType, uint actionId)
    {
        if (actionType != ActionType.Action) return;
        if (PlayerJob.Current != JobId.Samurai) return;
        EndMeditate();
        if (actionId == MeditateAction && Plugin.Game?.Player is { } player)
        {
            meditating = ActionChannel.From(player);
            untilPulse = MeditatePulse;
        }
        using var edit = JobGaugeEdit.Begin();
        var jgm = edit.Gauge;
        if (jgm == null) return;

        switch (actionId)
        {
            // Sen generators — only on a valid combo finisher (off-combo grants no Sen):
            case 7480 when Combo(actionId): jgm->Samurai.SenFlags |= SenFlags.Setsu; break;   // Yukikaze
            case 7481 when Combo(actionId): jgm->Samurai.SenFlags |= SenFlags.Getsu; break;   // Gekko
            case 7482 when Combo(actionId): jgm->Samurai.SenFlags |= SenFlags.Ka;    break;   // Kasha
            case 7484 when Combo(actionId): jgm->Samurai.SenFlags |= SenFlags.Getsu; break;   // Mangetsu (AoE)
            case 7485 when Combo(actionId): jgm->Samurai.SenFlags |= SenFlags.Ka;    break;   // Oka (AoE)
            // Iaijutsu — consume all Sen and arm the matching Kaeshi mirror:
            case 7489: jgm->Samurai.SenFlags = SenFlags.None; jgm->Samurai.Kaeshi = KaeshiAction.Higanbana; break;   // Higanbana
            case 7488: jgm->Samurai.SenFlags = SenFlags.None; jgm->Samurai.Kaeshi = KaeshiAction.Goken; break;       // Tenka Goken
            case 7487: jgm->Samurai.SenFlags = SenFlags.None; jgm->Samurai.Kaeshi = KaeshiAction.Setsugekka; break;  // Midare Setsugekka
            case 36965: jgm->Samurai.SenFlags = SenFlags.None; jgm->Samurai.Kaeshi = KaeshiAction.Goken; break;      // Tendo Goken
            case 36966: jgm->Samurai.SenFlags = SenFlags.None; jgm->Samurai.Kaeshi = KaeshiAction.Setsugekka; break; // Tendo Setsugekka
            case 25781: jgm->Samurai.Kaeshi = KaeshiAction.Namikiri; break;   // Ogi Namikiri (no Sen)
            case Hagakure:
                JobActions.SamKenki.Add(jgm, KenkiPerSen * SenCount(jgm->Samurai.SenFlags));
                jgm->Samurai.SenFlags = SenFlags.None;
                break;
            // Kaeshi mirrors consume the armed Kaeshi:
            case 16485 or 16486 or 25782 or 36967 or 36968: jgm->Samurai.Kaeshi = default; break;   // Kaeshi: Goken / Setsugekka / Namikiri, Tendo Kaeshi: Goken / Setsugekka
        }
    }

    public void OnScenarioStart() => meditating = null;
    public void OnSessionEnd() => meditating = null;
    public void OnCastStart(ActionType actionType, uint actionId) => EndMeditate();

    // Meditate builds Kenki, and Meditation in combat, until the player moves, turns or acts.
    public void OnTick(float deltaSeconds)
    {
        if (meditating is not { } origin || Plugin.Game is not { Player: { } player } game) return;
        if (PlayerJob.Current != JobId.Samurai || origin.IsInterrupted(player) || !player.HasStatus(Meditate))
        {
            EndMeditate();
            return;
        }
        untilPulse -= game.Paused ? 0f : deltaSeconds * game.EventTimeScale;
        if (untilPulse > 0f) return;
        untilPulse += MeditatePulse;
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge == null) return;
        JobActions.SamKenki.Add(edit.Gauge, KenkiPerMeditatePulse);
        if (Plugin.Condition[ConditionFlag.InCombat]) JobActions.SamMeditation.Add(edit.Gauge, 1);
    }

    // The first hit under Third Eye or Tengentsu ends it and pays Kenki; Tengentsu's leaves its Foresight.
    internal static void OnDamageTaken(SimCharacter target)
    {
        if (target is not SimPlayer player) return;
        var tengentsu = player.HasStatus(Tengentsu);
        if (!tengentsu && !player.HasStatus(ThirdEye)) return;
        player.RemoveStatus(tengentsu ? Tengentsu : ThirdEye);
        if (tengentsu) player.AddStatus(TengentsuForesight, 9f);
        if (PlayerJob.Current != JobId.Samurai) return;
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge != null) JobActions.SamKenki.Add(edit.Gauge, KenkiOnBlockedHit);
    }

    private void EndMeditate()
    {
        if (meditating == null) return;
        meditating = null;
        Plugin.Game?.Player?.RemoveStatus(Meditate);
    }

    private static bool Combo(uint actionId) => PlayerCombo.IsActiveContinuation(actionId);
}
