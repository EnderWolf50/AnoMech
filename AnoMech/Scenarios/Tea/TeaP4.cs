using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea;

// What all of Perfect Alexander's mechanics share.
public static class TeaP4
{
    public static SimEnemy? SpawnPerfectAlexander(SimWorld world) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.PerfectAlexander, NameId: BNpcNameId.PerfectAlexander, Level: Level,
        Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
        Placement: new Placement(Vector3.Zero, 0f)));

    // The codex from Inception is what lets the party see its projections.
    public static void GiveEnigmaCodex(SimWorld world)
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive())) member.AddStatus(StatusId.EnigmaCodex);
    }

    // Ordained Motion or Stillness, judged on everyone alive.
    public static void EnforceOrder(SimEnemy? alexander, SimParty party, bool motion)
    {
        foreach (var member in party.ActiveMembers().Where(m => m.IsAlive()).ToList())
        {
            var obeyed = motion ? IsMoving(member) : !IsActing(member);
            if (obeyed) alexander?.CastFromHelper(motion ? ActionId.OrdainedMotionObeyed : ActionId.OrdainedStillnessObeyed, member);
            else alexander?.CastFromHelper(motion ? TeaActions.OrdainedMotionDisobeyed : TeaActions.OrdainedStillnessDisobeyed, member);
        }
    }

    // Long enough to land and jump again. UNVERIFIED how the real check treats a landing.
    private const float MotionGrace = 0.3f;

    private static bool IsMoving(SimCharacter member) => member is SimPlayer player ? player.HasMovedWithin(MotionGrace) : member.IsJumping || member.MoveDestination is not null;
    private static bool IsActing(SimCharacter member) => member is SimPlayer player ? player.IsActing : member.IsJumping || member.MoveDestination is not null;
}
