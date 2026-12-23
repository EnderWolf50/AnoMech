using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.P4FateCalibrationAlpha;

// Fate Projection alpha through to Perfect Alexander's return. The projections live the future through
// during Fate Calibration's cast; the party then gets the same orders, sentences and Sacraments.
public sealed class TeaP4FateCalibrationAlphaScenario : IScenario
{
    public string Name => "Fate Calibration α";
    public IPhase Phase => TeaZone.P4;
    public IReadOnlyList<IScenarioAi> AiStrats => [new TeaP4FateCalibrationAlphaAi()];
    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;

    private readonly TeaP4FateCalibrationAlphaSettingsWindow settingsWindow = new();
    private SimWorld world = null!;
    private SimParty party = null!;
    private TeaP4FateCalibrationAlphaState state = null!;
    private FateProjection fate = null!;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new TeaP4FateCalibrationAlphaState(world.Rng, party, settingsWindow.Overrides);
        fate = new FateProjection(world);
        DiagnosticLog.Info($"[TeaP4Alpha] Roll: orders {OrderName(state.FirstOrderMotion)} / {OrderName(state.SecondOrderMotion)}, "
                           + $"safe image {state.SafeImage + 1}, {string.Join(" ", state.Sentences.Select(s => $"{s.Key}={s.Value}"))}.");

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TeaP4FateCalibrationAlphaState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, fate.SpawnPerfectAlexander);
        world.Events.Add(0f, fate.GiveEnigmaCodex);
        world.Events.Add(1.0f, () => fate.PerfectAlexander?.Cast(ActionId.FateProjectionAlpha));
        world.Events.Add(7.2f, fate.SpawnProjections);
        world.Events.Add(9.2f, () => fate.PerfectAlexander?.Cast(ActionId.FateCalibrationAlpha));

        // UNVERIFIED: where the projections walk, and when the images come and go.
        world.Events.Add(10.7f, fate.ShowImages);
        world.Events.Add(state.FirstOrderMotion ? 14.5f : 11.0f, ProjectionsSplitEastAndWest);
        world.Events.Add(14.3f, () => SafeImage?.Cast(FateActionId.FirstOrder));
        world.Events.Add(15.4f, () => StrikeProjections(PerRole.All, state.FirstOrderMotion ? FateActionId.FirstMotion : FateActionId.FirstStillness, kill: false));
        world.Events.Add(16.6f, ProjectionsSurroundPerfectAlexander);
        world.Events.Add(21.3f, ProjectionDefamation);
        world.Events.Add(21.8f, () => StrikeProjections(state.With(AlphaSentence.SharedSentence), FateActionId.SharedSentence, kill: true));
        world.Events.Add(22.3f, () => SafeImage?.Cast(FateActionId.SecondOrder));
        world.Events.Add(22.3f, () => StrikeProjections(state.With(AlphaSentence.AggravatedAssault), FateActionId.AggravatedAssault, kill: true));
        if (!state.SecondOrderMotion) world.Events.Add(23.3f, SurvivingProjectionsWalkIn);
        world.Events.Add(24.1f, () => StrikeProjections(PerRole.All, state.SecondOrderMotion ? FateActionId.SecondMotion : FateActionId.SecondStillness, kill: true));
        world.Events.Add(24.3f, () => FiringImage(0)?.Cast(FateActionId.Sacrament));
        world.Events.Add(24.9f, () => FiringImage(1)?.Cast(FateActionId.Sacrament));
        world.Events.Add(25.4f, () => FiringImage(2)?.Cast(FateActionId.Sacrament));
        world.Events.Add(28.5f, fate.HideImages);

        world.Events.Add(34.2f, fate.PerfectAlexanderLeaves);
        world.Events.Add(36.0f, fate.ShowImages);
        world.Events.Add(38.3f, () => EnforceOrder(state.FirstOrderMotion));
        world.Events.Add(41.3f, () => Sentence(AlphaSentence.Defamation, TeaActions.PlaintOfObloquy));
        world.Events.Add(41.8f, () => Sentence(AlphaSentence.SharedSentence, TeaActions.PlaintOfSolidarity));
        world.Events.Add(42.4f, () => EnforceOrder(state.SecondOrderMotion));
        world.Events.Add(42.4f, () => Sentence(AlphaSentence.AggravatedAssault, TeaActions.PlaintOfSeverity));
        world.Events.Add(42.4f, () => FiringImage(0)?.Cast(TeaActions.SacramentAlpha));
        world.Events.Add(42.9f, () => FiringImage(1)?.Cast(TeaActions.SacramentAlpha));
        world.Events.Add(43.5f, () => FiringImage(2)?.Cast(TeaActions.SacramentAlpha));
        world.Events.Add(46.5f, fate.HideImages);
        world.Events.Add(48.6f, fate.PerfectAlexanderReturns);
    }

    private static string OrderName(bool motion) => motion ? "motion" : "stillness";

    private SimEnemy? SafeImage => fate.Images[state.SafeImage];

    private SimEnemy? FiringImage(int order) => fate.Images.Where((_, image) => image != state.SafeImage).ElementAt(order);

    // -- The projections' future --------------------------------------------------------

    private void ProjectionsSplitEastAndWest()
    {
        for (var spot = 0; spot < state.ProjectionSpots.Count; spot++)
        {
            var side = spot < 4 ? -1f : 1f;
            fate.Send(state.ProjectionSpots[spot], new Vector3(side * (12f + spot % 2 * 3f), 0f, 3f * (spot % 4) - 4.5f));
        }
    }

    private void ProjectionsSurroundPerfectAlexander()
    {
        for (var spot = 0; spot < state.ProjectionSpots.Count; spot++)
            fate.Send(state.ProjectionSpots[spot], Geometry.OnCompass(202.5f + 45f * spot, 11f));
    }

    // Defamation strikes the ground its holder's projection stands on, not the projection.
    private void ProjectionDefamation()
    {
        foreach (var role in state.With(AlphaSentence.Defamation))
            if (fate.ProjectionOf(role) is { } projection)
                fate.PerfectAlexander?.CastFromHelper(FateActionId.Defamation, at: projection.Placement());
    }

    private void SurvivingProjectionsWalkIn()
    {
        foreach (var role in PerRole.All) fate.Send(role, Vector3.Zero);
    }

    private void StrikeProjections(IEnumerable<PartyRole> roles, uint fateActionId, bool kill)
    {
        foreach (var role in roles) fate.Strike(role, fateActionId, kill);
    }

    // -- The party's ----------------------------------------------------------------------

    private void EnforceOrder(bool motion)
    {
        SafeImage?.Cast(motion ? ActionId.OrdainedMotion : ActionId.OrdainedStillness);
        foreach (var member in party.ActiveMembers().Where(m => m.IsAlive()).ToList())
        {
            var obeyed = motion ? IsMoving(member) : !IsActing(member);
            if (obeyed) fate.PerfectAlexander?.CastFromHelper(motion ? ActionId.OrdainedMotionObeyed : ActionId.OrdainedStillnessObeyed, member);
            else fate.PerfectAlexander?.CastFromHelper(motion ? TeaActions.OrdainedMotionDisobeyed : TeaActions.OrdainedStillnessDisobeyed, member);
        }
    }

    private static bool IsMoving(SimCharacter member) => member is SimPlayer player ? player.IsMoving : member.MoveDestination is not null;
    private static bool IsActing(SimCharacter member) => member is SimPlayer player ? player.IsActing : member.MoveDestination is not null;

    private void Sentence(AlphaSentence sentence, EnemyAction verdict)
    {
        foreach (var member in state.With(sentence).Select(party.Get).Where(m => m.IsAlive()).OfType<SimCharacter>().ToList())
            fate.PerfectAlexander?.CastFromHelper(verdict, member, at: member.Placement());
    }
}
