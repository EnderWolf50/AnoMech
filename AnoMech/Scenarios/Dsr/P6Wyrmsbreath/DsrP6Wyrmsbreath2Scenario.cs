using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using Actions = AnoMech.Scenarios.Dsr.DsrActions;

namespace AnoMech.Scenarios.Dsr.P6Wyrmsbreath;

// DSR P6's second Wyrmsbreath: this time everyone keeps their element, and the dragons' side by side
// Cauterize cancels it once it has turned into Pyretic or Deep Freeze. The Mortal Vow a DPS carries
// through it is left out.
public sealed class DsrP6Wyrmsbreath2Scenario() : DsrP6WyrmsbreathScenario(second: true)
{
    public override string Name => "Wyrmsbreath 2";
    public override float BgmSecondsAtStart => 126.95f;

    public override IReadOnlyList<IScenarioAi> AiStrats => [new DsrP6Wyrmsbreath2TwAi()];

    protected override void RunAfterBreaths()
    {
        world.Events.Add(17.20f, DragonsTakeOff);
        world.Events.Add(18.50f, DragonsLandNorth);
        world.Events.Add(19.70f, () => nidhogg?.Cast(Actions.NidhoggCauterize));
        world.Events.Add(19.70f, () => hraesvelgr?.Cast(Actions.HraesvelgrCauterizeCancelsPyretic));
        world.Events.Add(24.70f, HideDragons);
    }

    // Whoever cancelled their element at the breaths has nothing left against the dive, whose burn or frostbite then stays.
    public override void OnActionResolved(ActionResolved resolved)
    {
        ushort? keeps = resolved.Action.ActionId switch
        {
            ActionId.NidhoggCauterize => StatusId.DeepFreeze,
            ActionId.HraesvelgrCauterize => StatusId.Pyretic,
            _ => null,
        };
        if (keeps is not { } element) return;
        foreach (var member in resolved.Hits.Except(resolved.Killed).Where(m => !((ISimPartyMember)m).Role.IsTank() && !m.HasStatus(element)))
            world.Fail(Loc.F("{0} met Cauterize without Pyretic or Deep Freeze; don't cancel the second breath", SettingsGrid.RoleLabel(((ISimPartyMember)member).Role)));
    }

    private void DragonsTakeOff()
    {
        HideDragons();
        nidhogg?.PlayActionTimeline(ActionTimelineId.WarpStart);
        hraesvelgr?.PlayActionTimeline(ActionTimelineId.WarpStart);
    }

    private void HideDragons()
    {
        nidhogg?.SetTargetable(false);
        hraesvelgr?.SetTargetable(false);
    }

    private void DragonsLandNorth()
    {
        Land(nidhogg, state.NidhoggDivesEast ? DsrP6WyrmsbreathState.CauterizeLane : -DsrP6WyrmsbreathState.CauterizeLane);
        Land(hraesvelgr, state.NidhoggDivesEast ? -DsrP6WyrmsbreathState.CauterizeLane : DsrP6WyrmsbreathState.CauterizeLane);
    }

    private static void Land(SimEnemy? dragon, float lane)
    {
        dragon?.TeleportTo(new Placement(new Vector3(lane, 0f, -34f), 0f));
        dragon?.SetTargetable(true);
        dragon?.PlayActionTimeline(ActionTimelineId.WarpEnd);
    }
}
