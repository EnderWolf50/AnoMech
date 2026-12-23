using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.P4FateCalibrationBeta.BetaFate;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.P4FateCalibrationBeta;

// Fate Projection beta through to Perfect Alexander's return. The projections live the future through
// during Fate Calibration's cast; the party then gets the same march, tethers, jumps and Sacrament.
public sealed class TeaP4FateCalibrationBetaScenario : IScenario
{
    private const int LightOrb = 0x84;
    private const int DarkOrb = 0x85;

    private const float MarchLength = 20f;
    private const float MarchSpeed = 5f;
    private const float OrderSeconds = 5f;

    // Light must not reach its beacon and dark must not get this far from its own: read off which
    // marches the fight lets live.
    private const float LightContact = 1.5f;
    private const float DarkEscape = 27.7f;

    private const float HouseArrestLength = 5f;
    private const float RestrainingOrderLength = 30f;

    // An image is on its landing spot this long into its jump.
    private const float JumpLands = 0.93f;

    private static readonly BetaFate[] LightFollowers = [LightUntethered, LightNear, LightFar];
    private static readonly BetaFate[] DarkFollowers = [DarkUntethered, DarkNear, DarkFar];

    public string Name => "Fate Calibration β";
    public IPhase Phase => TeaZone.P4;
    public IReadOnlyList<IScenarioAi> AiStrats => [new TeaP4FateCalibrationBetaCaviarAi(), new TeaP4FateCalibrationBetaAi()];
    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;

    private readonly TeaP4FateCalibrationBetaSettingsWindow settingsWindow = new();
    private SimWorld world = null!;
    private SimParty party = null!;
    private TeaP4FateCalibrationBetaState state = null!;
    private FateProjection fate = null!;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new TeaP4FateCalibrationBetaState(world.Rng, party, settingsWindow.Overrides);
        fate = new FateProjection(world);
        DiagnosticLog.Info($"[TeaP4Beta] Roll: light beacon's projection {(state.ProjectionsMirrored ? "east" : "west")}, "
                           + $"{(state.Stack ? "stack" : "spread")}, Radiant Sacrament {state.Radiant}, {string.Join(" ", state.Fates.Select(f => $"{f.Key}={f.Value}"))}.");

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TeaP4FateCalibrationBetaState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, fate.SpawnPerfectAlexander);
        world.Events.Add(0f, () => state.RadiantAlexander = fate.Images[state.RadiantImageIndex]);
        world.Events.Add(0f, fate.GiveEnigmaCodex);
        world.Events.Add(1.0f, () => fate.PerfectAlexander?.Cast(ActionId.FateProjectionBeta));
        world.Events.Add(6.9f, fate.SpawnProjections);
        world.Events.Add(7.1f, fate.VisionBegins);
        world.Events.Add(7.2f, fate.ShowImages);
        world.Events.Add(9.2f, () => fate.PerfectAlexander?.Cast(ActionId.FateCalibrationBeta));

        world.Events.Add(10.5f, ProjectionsGather);
        world.Events.Add(14.3f, ProjectionsTakeTheirPlaces);
        world.Events.Add(19.2f, ProjectionsLightUp);
        world.Events.Add(19.3f, ProjectionsMarch);
        world.Events.Add(21.0f, () => StrikeProjection(DarkFar, FateActionId.DarkRetribution));
        world.Events.Add(22.2f, () => StrikeProjection(DarkNear, FateActionId.DarkRetribution));
        world.Events.Add(22.2f, () => StrikeProjection(LightNear, FateActionId.LightRetribution));
        world.Events.Add(22.2f, () => StrikeProjection(LightFar, FateActionId.LightRetribution));
        world.Events.Add(23.4f, () => StrikeProjection(LightUntethered, FateActionId.SharedSentence));
        world.Events.Add(24.3f, ImagesJumpOnProjections);
        world.Events.Add(25.3f, () => fate.ProjectionOf(state.Holder(DarkUntethered))?.Defeat(0.5f));
        world.Events.Add(29.8f, () => StayingImage?.Cast(state.Stack ? FateActionId.OpticalSightStack : FateActionId.OpticalSightSpread));
        world.Events.Add(31.1f, BeaconsWalkIn);
        world.Events.Add(31.9f, () =>
        {
            foreach (var beacon in (BetaFate[])[LightBeacon, DarkBeacon])
                StrikeProjection(beacon, state.Stack ? FateActionId.CollectiveReprobation : FateActionId.IndividualReprobation);
        });
        world.Events.Add(35.3f, () => state.RadiantAlexander?.Cast(FateActionId.RadiantSacrament));
        world.Events.Add(40.3f, fate.HideImages);

        world.Events.Add(44.3f, fate.ShowImages);
        world.Events.Add(45.2f, fate.VisionEnds);
        world.Events.Add(47.2f, fate.PerfectAlexanderLeaves);
        world.Events.Add(49.3f, OrderTheMarch);
        world.Events.Add(50.3f, March);
        world.Events.Add(54.4f, JudgeTheMarch);
        world.Events.Add(56.4f, JudgeTheTethers);
        world.Events.Add(56.4f, () =>
        {
            if (Living(LightUntethered) is { } holder)
                fate.PerfectAlexander?.CastFromHelper(TeaActions.PlaintOfSolidarity, holder, at: holder.Placement());
        });
        world.Events.Add(57.4f, ImagesJumpOnTheFarthest);
        world.Events.Add(61.4f, () => StayingImage?.Cast(state.Stack ? ActionId.OpticalSightStack : ActionId.OpticalSightSpread));
        world.Events.Add(63.4f, Reprobation);
        world.Events.Add(68.4f, () => state.RadiantAlexander?.Cast(TeaActions.RadiantSacrament));
        world.Events.Add(72.3f, fate.HideImages);
        world.Events.Add(73.4f, fate.PerfectAlexanderReturns);
    }

    private SimEnemy? StayingImage => fate.Images[state.StayingImage];

    private SimCharacter? Living(BetaFate which) => party.Get(state.Holder(which)) is { } member && member.IsAlive() ? member : null;

    // -- The projections' future --------------------------------------------------------

    // All with the light beacon west; the other future is its mirror image.
    private Vector3 ProjectionGathering(BetaFate which) => Mirror(which switch
    {
        DarkBeacon => new Vector3(-7.6f, 0f, 7.5f),
        LightBeacon => new Vector3(6.5f, 0f, 7.5f),
        DarkUntethered => new Vector3(-3.8f, 0f, 7.4f),
        LightUntethered => new Vector3(10.4f, 0f, 7.3f),
        DarkNear => new Vector3(-6.9f, 0f, 7.9f),
        LightNear => new Vector3(7.3f, 0f, 7.9f),
        DarkFar => new Vector3(-8.8f, 0f, 5.7f),
        _ => new Vector3(5.4f, 0f, 5.7f),
    });

    private Vector3 ProjectionStart(BetaFate which) => Mirror(which switch
    {
        DarkBeacon => new Vector3(-7.3f, 0f, 17.5f),
        LightBeacon => new Vector3(-17.5f, 0f, 7.3f),
        DarkUntethered => new Vector3(-4.6f, 0f, 16.4f),
        LightUntethered => new Vector3(9.3f, 0f, -3.9f),
        DarkNear => new Vector3(-6.9f, 0f, 7.9f),
        LightNear => new Vector3(-7f, 0f, -7.1f),
        DarkFar => new Vector3(7.1f, 0f, 7f),
        _ => new Vector3(0f, 0f, 10f),
    });

    private Vector3 ProjectionEnd(BetaFate which) => Mirror(which switch
    {
        DarkBeacon => new Vector3(-5.5f, 0f, 13.3f),
        LightBeacon => new Vector3(-12.4f, 0f, 5.1f),
        DarkUntethered => new Vector3(17.6f, 0f, 7.3f),
        LightUntethered => new Vector3(-13f, 0f, 5.2f),
        DarkNear => new Vector3(-6.7f, 0f, -10.4f),
        LightNear => new Vector3(-17.5f, 0f, 7.3f),
        DarkFar => new Vector3(15.3f, 0f, 1.1f),
        _ => new Vector3(-17.5f, 0f, 7.3f),
    });

    private Vector3 Mirror(Vector3 spot) => state.ProjectionsMirrored ? spot with { X = -spot.X } : spot;

    private void ProjectionsGather()
    {
        for (var k = 0; k < state.ByFate.Count; k++) fate.Send(state.ByFate[k], ProjectionGathering((BetaFate)k));
    }

    private void ProjectionsTakeTheirPlaces()
    {
        for (var k = 0; k < state.ByFate.Count; k++) fate.Send(state.ByFate[k], ProjectionStart((BetaFate)k));
    }

    private void ProjectionsLightUp()
    {
        foreach (var which in Enum.GetValues<BetaFate>())
            fate.ProjectionOf(state.Holder(which))?.AddStatusParam(StatusId.FateOrb, IsLight(which) ? LightOrb : DarkOrb);
        world.Tether(fate.ProjectionOf(state.Holder(DarkNear)), fate.ProjectionOf(state.Holder(LightNear)), TetherId.HouseArrest);
        world.Tether(fate.ProjectionOf(state.Holder(DarkFar)), fate.ProjectionOf(state.Holder(LightFar)), TetherId.RestrainingOrder);
    }

    private static bool IsLight(BetaFate which) => which is LightBeacon || LightFollowers.Contains(which);

    private void ProjectionsMarch()
    {
        foreach (var which in LightFollowers.Concat(DarkFollowers)) fate.Send(state.Holder(which), ProjectionEnd(which));
    }

    private void BeaconsWalkIn()
    {
        foreach (var which in (BetaFate[])[LightBeacon, DarkBeacon]) fate.Send(state.Holder(which), ProjectionEnd(which));
    }

    private void StrikeProjection(BetaFate which, uint fateActionId) => fate.Strike(state.Holder(which), fateActionId, kill: true);

    private void ImagesJumpOnProjections()
    {
        var (east, west) = state.ProjectionsMirrored ? (LightBeacon, DarkUntethered) : (DarkUntethered, LightBeacon);
        foreach (var (image, bait) in ((int, BetaFate)[])[(0, east), (3, west), (state.InnerJumper, DarkBeacon)])
        {
            if (fate.Images[image] is not { } alexander || fate.ProjectionOf(state.Holder(bait)) is not { } projection) continue;
            var landing = new Placement(projection.Position, alexander.Rotation);
            alexander.Cast(FateActionId.JJump, projection.Position, animationLock: 2.1f);
            world.Events.Add(JumpLands, () => alexander.SetPosition(landing));
        }
    }

    // -- The party's ----------------------------------------------------------------------

    private void OrderTheMarch()
    {
        Living(LightBeacon)?.AddStatus(StatusId.ContactRegulationOrdained, OrderSeconds);
        Living(DarkBeacon)?.AddStatus(StatusId.EscapeDetectionOrdained, OrderSeconds);
        foreach (var which in LightFollowers) Living(which)?.AddStatus(StatusId.ContactProhibitionOrdained, OrderSeconds);
        foreach (var which in DarkFollowers) Living(which)?.AddStatus(StatusId.EscapeProhibitionOrdained, OrderSeconds);
    }

    // Light walks at its beacon and stops on reaching it; dark walks straight away from its own.
    private void March()
    {
        if (Living(LightBeacon) is { } light)
            foreach (var member in LightFollowers.Select(Living).OfType<SimCharacter>())
            {
                var distance = MathF.Min(MarchLength, Distance(member, light));
                member.ForceWalk(member.Placement().Face(light.Position).MoveForward(distance).Position, MarchSpeed);
            }
        if (Living(DarkBeacon) is { } dark)
            foreach (var member in DarkFollowers.Select(Living).OfType<SimCharacter>())
                member.ForceWalk(member.Placement().Face(dark.Position).MoveForward(-MarchLength).Position, MarchSpeed);
    }

    private void JudgeTheMarch()
    {
        if (Living(LightBeacon) is { } light)
            foreach (var member in LightFollowers.Select(Living).OfType<SimCharacter>())
                if (Distance(member, light) <= LightContact)
                    fate.PerfectAlexander?.CastFromHelper(TeaActions.DivineRetributionLight, member);
        if (Living(DarkBeacon) is { } dark)
            foreach (var member in DarkFollowers.Select(Living).OfType<SimCharacter>())
                if (Distance(member, dark) > DarkEscape)
                    fate.PerfectAlexander?.CastFromHelper(TeaActions.DivineRetributionDark, member);
    }

    // The tethers only ever showed between the projections.
    private void JudgeTheTethers()
    {
        fate.PerfectAlexander?.CastFromHelper(ActionId.PlaintOfSurety);
        Judge(DarkNear, LightNear, distance => distance <= HouseArrestLength, Loc.T("too far from the red/green tether's partner"));
        Judge(DarkFar, LightFar, distance => distance >= RestrainingOrderLength, Loc.T("too close to the blue tether's partner"));

        void Judge(BetaFate one, BetaFate other, Func<float, bool> obeyed, string explanation)
        {
            var (a, b) = (Living(one), Living(other));
            if (a is not null && b is not null && obeyed(Distance(a, b))) return;
            a?.Die(ActionId.PlaintOfSurety, explanation);
            b?.Die(ActionId.PlaintOfSurety, explanation);
        }
    }

    private static float Distance(SimCharacter a, SimCharacter b)
        => Vector2.Distance(new Vector2(a.Position.X, a.Position.Z), new Vector2(b.Position.X, b.Position.Z));

    private void ImagesJumpOnTheFarthest()
    {
        var jumps = new List<(SimEnemy Image, SimCharacter Bait)>();
        foreach (var image in (int[])[0, 3, state.InnerJumper])
            if (fate.Images[image] is { } alexander && party.Find.Farest(alexander.Position) is { } bait)
                jumps.Add((alexander, bait));
        foreach (var (alexander, bait) in jumps)
        {
            var landing = new Placement(bait.Position, alexander.Rotation);
            alexander.Cast(TeaActions.JJump, bait);
            world.Events.Add(JumpLands, () => alexander.SetPosition(landing));
        }
    }

    // The stacks go out on the two beacons, the spreads on everyone.
    private void Reprobation()
    {
        var marked = state.Stack
            ? new[] { LightBeacon, DarkBeacon }.Select(Living).OfType<SimCharacter>()
            : party.ActiveMembers().Where(m => m.IsAlive());
        foreach (var member in marked.ToList())
            fate.PerfectAlexander?.CastFromHelper(state.Stack ? TeaActions.CollectiveReprobation : TeaActions.IndividualReprobation, member, at: member.Placement());
    }
}
