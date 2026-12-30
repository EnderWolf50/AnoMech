using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.UserActions.Jobs;

// Red Mage rules that depend on more than the action pressed. The gauges and statuses themselves stay
// in the JobActions data table.
internal sealed unsafe class RedMageStateHandler : IUserActionHandler
{
    internal const ushort Acceleration = 1238, Manafication = 1971, Prefulgence = 3878;
    private const uint Vercure = 7514, Verraise = 7523;
    private const uint Verholy = 7526, PrefulgenceAction = 37007;
    private const int ImbalanceLimit = 30;

    // Acceleration makes these instant and sure of their proc: Verthunder / Veraero, Scatter / Impact and their upgrades.
    internal static bool UsesAcceleration(uint actionId) => actionId is 7505 or 7507 or 7509 or 25855 or 25856 or 16526;

    internal static bool IsEnchantedMelee(uint actionId)
        => actionId is 7527 or 7528 or 7529 or 45960 or 45961 or 45962 or 7530 or 37002 or 37003 or 16528;

    // Past a lead of 30, the colour behind gains half.
    internal static int GainFor(int amount, int own, int other)
        => amount > 0 && other - own > ImbalanceLimit ? amount / 2 : amount;

    // Verflare and Verholy are sure of their proc when their own colour is the lower.
    internal static bool FinisherProcIsSure(uint actionId)
    {
        var jgm = JobGaugeManager.Instance();
        if (jgm == null) return false;
        var (white, black) = (jgm->RedMage.WhiteMana, jgm->RedMage.BlackMana);
        return actionId == Verholy ? white < black : black < white;
    }

    public void OnAction(ActionType actionType, uint actionId)
    {
        if (actionType != ActionType.Action || PlayerJob.Current != JobId.RedMage || Plugin.Game?.Player is not { } player) return;
        if (JobActions.HeldAtPress(Manafication) && !player.HasStatus(Manafication)
            && PlayerJob.Level >= Natives.Data.Action(PrefulgenceAction)?.ClassJobLevel)
            player.AddStatus(Prefulgence, 30f);
    }

    // Manafication loses a stack to each magic attack on the GCD.
    internal sealed class MagicAttackPredicate : IActionPredicate
    {
        public bool Matches(uint actionId)
            => IsEnchantedMelee(actionId) || actionId is not (Vercure or Verraise) && Natives.Data.Action(actionId)?.ActionCategory == 2;
    }
}
