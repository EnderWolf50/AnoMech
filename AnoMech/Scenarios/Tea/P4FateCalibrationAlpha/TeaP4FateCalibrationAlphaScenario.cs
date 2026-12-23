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
    private static readonly Vector3[] ProjectionSideSpots =
    [
        new(7.3f, 0f, -0.2f), new(8.5f, 0f, 0.4f), new(6.9f, 0f, -3.1f), new(7.4f, 0f, 3f),
        new(-7.6f, 0f, 0.4f), new(-8.7f, 0f, 3f), new(-8.7f, 0f, -0.2f), new(-7.8f, 0f, -1.6f),
    ];

    public string Name => "Fate Calibration α";
    public IPhase Phase => TeaZone.P4;
    public IReadOnlyList<IScenarioAi> AiStrats => [new TeaP4FateCalibrationAlphaCaviarAi(), new TeaP4FateCalibrationAlphaAi()];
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
                           + $"given by images {state.FirstOrderImage + 1} / {state.SafeImage + 1}, {string.Join(" ", state.Sentences.Select(s => $"{s.Key}={s.Value}"))}.");

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TeaP4FateCalibrationAlphaState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, fate.SpawnPerfectAlexander);
        world.Events.Add(0f, fate.GiveEnigmaCodex);
        world.Events.Add(1.0f, () => fate.PerfectAlexander?.Cast(ActionId.FateProjectionAlpha));
        world.Events.Add(6.9f, fate.SpawnProjections);
        world.Events.Add(7.1f, fate.VisionBegins);
        world.Events.Add(7.2f, fate.ShowImages);
        world.Events.Add(9.2f, () => fate.PerfectAlexander?.Cast(ActionId.FateCalibrationAlpha));

        // The projections obey the first order. Those that live to the second break it.
        world.Events.Add(11.0f, ProjectionsSplitEastAndWest);
        world.Events.Add(14.3f, () => fate.Images[state.FirstOrderImage]?.Cast(FateActionId.FirstOrder));
        if (state.FirstOrderMotion) world.Events.Add(14.4f, ProjectionsSurroundPerfectAlexander);
        world.Events.Add(15.4f, () => StrikeProjections(PerRole.All, state.FirstOrderMotion ? FateActionId.FirstMotion : FateActionId.FirstStillness, kill: false));
        if (!state.FirstOrderMotion) world.Events.Add(15.8f, ProjectionsSurroundPerfectAlexander);
        world.Events.Add(21.3f, ProjectionDefamation);
        if (!state.SecondOrderMotion) world.Events.Add(21.7f, SurvivingProjectionsRunAcross);
        world.Events.Add(21.8f, () => StrikeProjections(state.With(AlphaSentence.SharedSentence), FateActionId.SharedSentence, kill: true));
        world.Events.Add(22.3f, () => SafeImage?.Cast(FateActionId.SecondOrder));
        world.Events.Add(22.3f, () => StrikeProjections(state.With(AlphaSentence.AggravatedAssault), FateActionId.AggravatedAssault, kill: true));
        world.Events.Add(24.1f, () => StrikeProjections(PerRole.All, state.SecondOrderMotion ? FateActionId.SecondMotion : FateActionId.SecondStillness, kill: true));
        world.Events.Add(24.3f, () => FiringImage(0)?.Cast(FateActionId.Sacrament));
        world.Events.Add(24.9f, () => FiringImage(1)?.Cast(FateActionId.Sacrament));
        world.Events.Add(25.4f, () => FiringImage(2)?.Cast(FateActionId.Sacrament));
        world.Events.Add(29.4f, fate.HideImages);

        world.Events.Add(31.3f, fate.ShowImages);
        world.Events.Add(32.2f, fate.VisionEnds);
        world.Events.Add(34.2f, fate.PerfectAlexanderLeaves);
        world.Events.Add(38.3f, () => EnforceOrder(state.FirstOrderMotion, state.FirstOrderImage));
        world.Events.Add(41.3f, () => Sentence(AlphaSentence.Defamation, TeaActions.PlaintOfObloquy));
        world.Events.Add(41.8f, () => Sentence(AlphaSentence.SharedSentence, TeaActions.PlaintOfSolidarity));
        world.Events.Add(42.4f, () => EnforceOrder(state.SecondOrderMotion, state.SafeImage));
        world.Events.Add(42.4f, () => Sentence(AlphaSentence.AggravatedAssault, TeaActions.PlaintOfSeverity));
        world.Events.Add(42.4f, () => FiringImage(0)?.Cast(TeaActions.SacramentAlpha));
        world.Events.Add(42.9f, () => FiringImage(1)?.Cast(TeaActions.SacramentAlpha));
        world.Events.Add(43.5f, () => FiringImage(2)?.Cast(TeaActions.SacramentAlpha));
        world.Events.Add(47.5f, fate.HideImages);
        world.Events.Add(48.4f, fate.PerfectAlexanderReturns);
    }

    private static string OrderName(bool motion) => motion ? "motion" : "stillness";

    private SimEnemy? SafeImage => fate.Images[state.SafeImage];

    private SimEnemy? FiringImage(int order) => fate.Images.Where((_, image) => image != state.SafeImage).ElementAt(order);

    // -- The projections' future --------------------------------------------------------

    private void ProjectionsSplitEastAndWest()
    {
        for (var spot = 0; spot < state.ProjectionSides.Count; spot++)
            fate.Send(state.ProjectionSides[spot], ProjectionSideSpots[spot]);
    }

    private void ProjectionsSurroundPerfectAlexander()
    {
        for (var spot = 0; spot < state.ProjectionSpots.Count; spot++)
            fate.Send(state.ProjectionSpots[spot], Geometry.OnCompass(22.5f + 45f * spot, 10f));
    }

    // Defamation strikes the ground its holder's projection stands on, not the projection.
    private void ProjectionDefamation()
    {
        foreach (var role in state.With(AlphaSentence.Defamation))
            if (fate.ProjectionOf(role) is { } projection)
                fate.PerfectAlexander?.CastFromHelper(FateActionId.Defamation, at: projection.Placement());
    }

    private void SurvivingProjectionsRunAcross()
    {
        foreach (var role in state.With(AlphaSentence.Defamation).Concat(state.With(AlphaSentence.None)))
            if (fate.ProjectionOf(role) is { } projection) fate.Send(role, -projection.Position);
    }

    private void StrikeProjections(IEnumerable<PartyRole> roles, uint fateActionId, bool kill)
    {
        foreach (var role in roles) fate.Strike(role, fateActionId, kill);
    }

    // -- The party's ----------------------------------------------------------------------

    private void EnforceOrder(bool motion, int image)
    {
        fate.Images[image]?.Cast(motion ? ActionId.OrdainedMotion : ActionId.OrdainedStillness);
        foreach (var member in party.ActiveMembers().Where(m => m.IsAlive()).ToList())
        {
            var obeyed = motion ? IsMoving(member) : !IsActing(member);
            if (obeyed) fate.PerfectAlexander?.CastFromHelper(motion ? ActionId.OrdainedMotionObeyed : ActionId.OrdainedStillnessObeyed, member);
            else fate.PerfectAlexander?.CastFromHelper(motion ? TeaActions.OrdainedMotionDisobeyed : TeaActions.OrdainedStillnessDisobeyed, member);
        }
    }

    // Long enough to land and jump again. UNVERIFIED how the real check treats a landing.
    private const float MotionGrace = 0.3f;

    private static bool IsMoving(SimCharacter member) => member is SimPlayer player ? player.HasMovedWithin(MotionGrace) : member.IsJumping || member.MoveDestination is not null;
    private static bool IsActing(SimCharacter member) => member is SimPlayer player ? player.IsActing : member.IsJumping || member.MoveDestination is not null;

    private void Sentence(AlphaSentence sentence, EnemyAction verdict)
    {
        foreach (var member in state.With(sentence).Select(party.Get).Where(m => m.IsAlive()).OfType<SimCharacter>().ToList())
            fate.PerfectAlexander?.CastFromHelper(verdict, member, at: member.Placement());
    }
}
