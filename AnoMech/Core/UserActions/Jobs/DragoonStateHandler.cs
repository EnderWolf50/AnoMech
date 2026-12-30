using AnoMech.Core.Native.Implementations;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.UserActions.Jobs;

// Life of the Dragon on the Dragon Gauge, which Stardiver and Starcross check instead of the status:
// they need LotdState at exactly LotdActive. The client runs LotdTimer down itself but leaves the
// state, so it is cleared with the status. The statuses stay in the JobActions data table.
internal sealed unsafe class DragoonStateHandler : IUserActionHandler
{
    private const uint Geirskogul = 3555;
    private const ushort LifeOfTheDragon = 3177;
    private const ushort StarcrossReady = 3846;
    private const byte LotdActive = 2;
    private const short LotdMs = 20000;

    public void OnAction(ActionType actionType, uint actionId)
    {
        if (actionType == ActionType.Action && actionId == Geirskogul && PlayerJob.Current == JobId.Dragoon
            && Plugin.Game?.Player?.HasStatus(LifeOfTheDragon) == true) SetLotd(LotdMs, LotdActive);
    }

    public void OnTick(float deltaSeconds)
    {
        if (PlayerJob.Current != JobId.Dragoon || Plugin.Game?.Player is not { } player) return;
        var jgm = JobGaugeManager.Instance();
        if (jgm != null && jgm->Dragoon.LotdState != 0 && !player.HasStatus(LifeOfTheDragon))
        {
            SetLotd(0, 0);
            player.RemoveStatus(StarcrossReady);
        }
    }

    private static void SetLotd(short timer, byte state)
    {
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge == null) return;
        edit.Gauge->Dragoon.LotdTimer = timer;
        edit.Gauge->Dragoon.LotdState = state;
    }
}
