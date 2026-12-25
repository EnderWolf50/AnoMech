using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.P4FinalWord;

// Perfect Alexander's first mechanic, up to Fate Projection alpha: the Final Word's march between
// two opposite orders, then a stack and a spread.
public sealed class TeaP4FinalWordScenario : IScenario
{
    private const float DecidedSeconds = 10f;

    public string Name => "The Final Word";
    public IPhase Phase => TeaZone.P4;
    public IReadOnlyList<IScenarioAi> AiStrats => [new TeaP4FinalWordCaviarAi()];
    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;

    private readonly TeaP4FinalWordSettingsWindow settingsWindow = new();
    private SimWorld world = null!;
    private SimParty party = null!;
    private TeaP4FinalWordState state = null!;
    private SimEnemy? alexander;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new TeaP4FinalWordState(world.Rng, party, settingsWindow.Overrides);
        alexander = null;
        var march = new ForcedMarch(party, () => alexander, state.LightBeacon, state.DarkBeacon,
            state.With(FinalWordFate.LightFollower), state.With(FinalWordFate.DarkFollower));
        DiagnosticLog.Info($"[TeaP4FinalWord] Roll: {(state.FirstOrderMotion ? "motion" : "stillness")} first, {(state.StackFirst ? "stack" : "spread")} first, "
                           + $"stacks on {string.Join(" and ", state.StackTargets)}, {string.Join(" ", state.Fates.Select(f => $"{f.Key}={f.Value}"))}.");

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TeaP4FinalWordState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, () => alexander = TeaP4.SpawnPerfectAlexander(world));
        world.Events.Add(0f, () => TeaP4.GiveEnigmaCodex(world));
        world.Events.Add(1.0f, () => alexander?.Cast(ActionId.FinalWord));
        world.Events.Add(5.7f, DecideFates);
        world.Events.Add(8.1f, () => CastOrder(state.FirstOrderMotion));
        world.Events.Add(12.2f, () => TeaP4.EnforceOrder(alexander, party, state.FirstOrderMotion));
        world.Events.Add(15.7f, march.Order);
        world.Events.Add(16.7f, march.March);
        world.Events.Add(19.3f, () => CastOrder(!state.FirstOrderMotion));
        world.Events.Add(20.8f, march.Judge);
        world.Events.Add(23.4f, () => TeaP4.EnforceOrder(alexander, party, !state.FirstOrderMotion));

        world.Events.Add(30.5f, () => OpticalSight(state.StackFirst));
        world.Events.Add(35.6f, () => Reprobation(state.StackFirst));
        world.Events.Add(36.6f, () => OpticalSight(!state.StackFirst));
        world.Events.Add(41.7f, () => Reprobation(!state.StackFirst));
    }

    private void DecideFates()
    {
        foreach (var (role, fate) in state.Fates)
            if (party.Get(role) is { } member && member.IsAlive())
                member.AddStatus(fate switch
                {
                    FinalWordFate.LightBeacon => StatusId.ContactRegulationDecided,
                    FinalWordFate.DarkBeacon => StatusId.EscapeDetectionDecided,
                    FinalWordFate.LightFollower => StatusId.ContactProhibitionDecided,
                    _ => StatusId.EscapeProhibitionDecided,
                }, DecidedSeconds);
    }

    private void CastOrder(bool motion) => alexander?.Cast(motion ? ActionId.OrdainedMotionCast : ActionId.OrdainedStillnessCast);

    private void OpticalSight(bool stack)
    {
        foreach (var member in Marked(stack)) member.AttachLockonVfx(stack ? LockonId.OpticalSightStack : LockonId.OpticalSightSpread);
        alexander?.Cast(stack ? ActionId.OpticalSightStackCast : ActionId.OpticalSightSpreadCast);
    }

    private void Reprobation(bool stack)
    {
        foreach (var member in Marked(stack))
            alexander?.CastFromHelper(stack ? TeaActions.FinalWordCollectiveReprobation : TeaActions.IndividualReprobation, member, at: member.Placement());
    }

    private List<SimCharacter> Marked(bool stack)
        => (stack ? state.StackTargets : PerRole.All).Select(party.Get).OfType<SimCharacter>().Where(m => m.IsAlive()).ToList();
}
