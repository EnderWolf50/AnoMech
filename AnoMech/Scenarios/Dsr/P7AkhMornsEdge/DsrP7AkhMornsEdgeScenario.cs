using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using Actions = AnoMech.Scenarios.Dsr.DsrActions;

namespace AnoMech.Scenarios.Dsr.P7AkhMornsEdge;

// DSR P7's three Akh Morn's Edges back to back: three towers hit five, six, then seven times, with
// Flames or Ice of Ascalon as the first hit lands. What the fight puts between them, Trinity and
// Gigaflare's Edge included, is left out.
public sealed class DsrP7AkhMornsEdgeScenario : IScenario
{
    public string Name => "Akh Morn's Edge";
    public IPhase Phase => DsrZone.P7;
    public float BgmSecondsAtStart => 20.2f;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP7AkhMornsEdge116TwAi(), new DsrP7AkhMornsEdge332TwAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP7AkhMornsEdgeSettingsWindow settingsWindow = new();

    private static readonly uint[] TowerIds =
    [
        ActionId.AkhMornsEdgeFrontRight, ActionId.AkhMornsEdgeFrontLeft, ActionId.AkhMornsEdgeBack,
        ActionId.AkhMornsEdgeFollowUp, ActionId.AkhMornsEdgeBackFollowUp,
    ];

    private SimWorld world = null!;
    private SimEnemy? thordan;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        var state = new DsrP7AkhMornsEdgeState(world.Rng, settingsWindow.Overrides);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP7AkhMornsEdgeState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, SpawnThordan);
        foreach (var round in state.Rounds)
        {
            world.Events.Add(round.CastAt, CastAkhMornsEdge);
            world.Events.Add(round.CastAt + 0.97f, () => GlowSword(round));
            world.Events.Add(round.CastAt + 6.73f, () => thordan?.RemoveStatus(StatusId.AscalonGlow));
            world.Events.Add(round.CastAt + 6.78f, () => thordan?.CastFromHelper(round.FlamesOfAscalon ? Actions.FlamesOfAscalon : Actions.IceOfAscalon));
            for (var hit = 1; hit < round.Hits; hit++)
                world.Events.Add(round.HitAt(hit), HitTowersAgain);
        }
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        foreach (var id in TowerIds)
            Towers.ResolveTower(world, resolved, id, Actions.AkhMornsEdgeFail, minSoakers: 1);
    }

    private void SpawnThordan()
    {
        thordan = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.DragonKingThordan,
            NameId: BNpcNameId.DragonKingThordan,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, MathF.PI),
            LayoutId: LayoutId.DragonKingThordan));
    }

    private void CastAkhMornsEdge()
    {
        thordan?.Cast(ActionId.AkhMornsEdge, animationLock: 1.1f);
        HitTower(Actions.AkhMornsEdgeFrontRight, EdgeTower.FrontRight);
        HitTower(Actions.AkhMornsEdgeFrontLeft, EdgeTower.FrontLeft);
        HitTower(Actions.AkhMornsEdgeBack, EdgeTower.Back);
    }

    private void HitTowersAgain()
    {
        HitTower(Actions.AkhMornsEdgeFollowUp, EdgeTower.FrontRight);
        HitTower(Actions.AkhMornsEdgeFollowUp, EdgeTower.FrontLeft);
        HitTower(Actions.AkhMornsEdgeBackFollowUp, EdgeTower.Back);
    }

    private void HitTower(EnemyAction action, EdgeTower tower) =>
        thordan?.CastFromHelper(action, at: new Placement(DsrP7AkhMornsEdgeState.SpotIn(tower, DsrP7AkhMornsEdgeState.TowerDistance), 0f));

    private void GlowSword(EdgeRound round) =>
        thordan?.AddStatus(StatusId.AscalonGlow, statusParam: round.FlamesOfAscalon ? StatusId.FlamesOfAscalonGlow : StatusId.IceOfAscalonGlow);
}
