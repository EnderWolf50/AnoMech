using System;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Core.UserActions.Jobs;

// The parts of the Darkside Gauge a scalar can't hold. Darkside, Dark Arts and Living Shadow are gauge
// fields, not statuses: Shadowbringer needs DarksideTimer running, and Dark Arts makes Edge / Flood free.
internal sealed unsafe class DarkKnightStateHandler : IUserActionHandler
{
    internal const ushort BloodWeapon = 742, Delirium = 1972, ScarletDelirium = 3836, BlackestNight = 1178;
    private const uint LivingShadow = 16472;
    private const float DarksideGrant = 30f, DarksideMax = 60f, ShadowSeconds = 20f;
    private const int BloodWeaponBlood = 10, BloodWeaponBloodLevel = 66;

    private static readonly AnyGcdPredicate Gcd = new();
    private float darkside, shadow;

    // Flood and Edge of Darkness, and of Shadow.
    internal static bool GrantsDarkside(uint actionId) => actionId is 16466 or 16467 or 16469 or 16470;

    internal static float ExtendDarkside(float remaining) => Math.Min(DarksideMax, remaining + DarksideGrant);

    public void OnScenarioStart() => darkside = shadow = 0f;
    public void OnSessionEnd() => darkside = shadow = 0f;

    public void OnAction(ActionType actionType, uint actionId, ulong targetId)
    {
        if (actionType != ActionType.Action || PlayerJob.Current != JobId.DarkKnight || Plugin.Game?.Player is not { } player) return;
        var bloodWeaponHit = PlayerJob.Level >= BloodWeaponBloodLevel && JobActions.HeldAtPress(BloodWeapon) && Gcd.Matches(actionId)
            && ActionTargets.Hostile(new ActionContext(actionId, targetId, player, Random.Shared)).Count > 0;
        if (GrantsDarkside(actionId)) darkside = ExtendDarkside(darkside);
        if (actionId == LivingShadow) shadow = ShadowSeconds;

        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge == null) return;
        if (GrantsDarkside(actionId)) edit.Gauge->DarkKnight.DarkArtsState = 0;
        if (bloodWeaponHit) JobActions.DrkBlood.Add(edit.Gauge, BloodWeaponBlood);
        WriteTimers(ref edit.Gauge->DarkKnight);
    }

    public void OnTick(float deltaSeconds)
    {
        if (PlayerJob.Current != JobId.DarkKnight || Plugin.Game is not { } game || (darkside <= 0f && shadow <= 0f)) return;
        var elapsed = game.Paused ? 0f : deltaSeconds * game.EventTimeScale;
        darkside = Math.Max(0f, darkside - elapsed);
        shadow = Math.Max(0f, shadow - elapsed);
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge != null) WriteTimers(ref edit.Gauge->DarkKnight);
    }

    // The Blackest Night used up by a hit, on whoever the player put it, readies Dark Arts.
    internal static void OnShieldSpent(SimCharacter target, SimStatus status)
    {
        if (status.StatusId != BlackestNight || PlayerJob.Current != JobId.DarkKnight || Plugin.Game?.Player is not { } player) return;
        if (!IsOwn(status, target, player)) return;
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge != null) edit.Gauge->DarkKnight.DarkArtsState = 1;
    }

    internal static bool IsOwn(SimStatus status, SimCharacter target, SimPlayer player)
        => ReferenceEquals(target, player) ? status.SourceObject == default : status.SourceObject == player.GameObjectId;

    private void WriteTimers(ref DarkKnightGauge gauge)
    {
        gauge.DarksideTimer = (ushort)(darkside * 1000f);
        gauge.ShadowTimer = (ushort)(shadow * 1000f);
    }
}
