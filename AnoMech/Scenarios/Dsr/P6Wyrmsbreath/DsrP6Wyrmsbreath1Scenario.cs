using System.Collections.Generic;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using Actions = AnoMech.Scenarios.Dsr.DsrActions;

namespace AnoMech.Scenarios.Dsr.P6Wyrmsbreath;

// DSR P6's first Wyrmsbreath, then the first Mortal Vow and Akh Afah's two stacks. Akh Afah's check
// that both dragons' HP stay close is left out.
public sealed class DsrP6Wyrmsbreath1Scenario() : DsrP6WyrmsbreathScenario(second: false)
{
    public override string Name => "Wyrmsbreath 1";
    public override float BgmSecondsAtStart => 6.6f;

    public override IReadOnlyList<IScenarioAi> AiStrats => [new DsrP6Wyrmsbreath1TwAi()];

    protected override void RunAfterBreaths()
    {
        world.Events.Add(19.35f, PlaceMortalVow);
        world.Events.Add(22.52f, () => nidhogg?.Cast(ActionId.AkhAfahNidhogg, animationLock: 3.1f));
        world.Events.Add(22.52f, () => hraesvelgr?.Cast(ActionId.AkhAfahHraesvelgr, animationLock: 3.1f));
        world.Events.Add(30.71f, AkhAfah);
    }

    public override void OnActionResolved(ActionResolved resolved)
    {
        if (resolved.Action.ActionId == ActionId.MortalVow && resolved.Hits.Count > 1)
            world.Fail(Loc.F("Mortal Vow caught {0} players; the others got Suppuration", resolved.Hits.Count));
    }

    private void PlaceMortalVow()
    {
        if (world.Party.Get(state.MortalVow) is { } holder && holder.IsAlive())
            nidhogg?.CastFromHelper(Actions.MortalVow, holder);
    }

    private void AkhAfah()
    {
        if (world.Party.Get(state.NidhoggAkhAfah) is { } nidhoggs && nidhoggs.IsAlive())
            nidhogg?.CastFromHelper(Actions.AkhAfahNidhogg, nidhoggs);
        if (world.Party.Get(state.HraesvelgrAkhAfah) is { } hraesvelgrs && hraesvelgrs.IsAlive())
            hraesvelgr?.CastFromHelper(Actions.AkhAfahHraesvelgr, hraesvelgrs);
    }
}
