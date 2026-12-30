using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P3Intermission;

// From P2's kill to Final Omega turning targetable.
public sealed class TopP3IntermissionScenario : IScenario, IWorldEventListener
{
    private const float ArmRadius = 14f;
    private const float VoidzoneRadius = 6f;
    private const byte VoidzoneOff = 7;
    private const float VoidzoneAppears = 16.06f;
    private const float VoidzoneEnds = 31.60f;

    private static readonly Placement Centre = new(Vector3.Zero, MathF.PI);
    private static readonly Placement North = new(new Vector3(0f, 0f, -10f), 0f);

    public string Name => "Intermission";
    public IPhase Phase => TopZone.P3Intermission;
    public float BgmSecondsAtStart => 142.91f;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly TopP3IntermissionSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP3IntermissionAi(), new TopP3IntermissionTwAi()];

    private SimWorld world = null!;
    private TopP3IntermissionState state = null!;
    private SimEnemy? centreOmega;
    private SimEnemy? northOmega;
    private SimEnemy? finalOmega;
    private readonly SimEnemy?[] arms = new SimEnemy?[6];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new TopP3IntermissionState(world.Rng, world.Party, settingsWindow.Overrides);
        finalOmega = null;
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP3IntermissionState>)AiStrats[idx]).Run(state, world);

        Run_P2Omegas();
        Run_FinalOmega();
        Run_Arms(set: 0, appear: 13.13f, blow: 25.15f, leave: 29.21f);
        Run_Arms(set: 1, appear: 16.17f, blow: 27.67f, leave: 31.76f);
        Run_WaveRepeater(10.09f);
        Run_WaveRepeater(18.23f);
        Run_SniperCannons();
        Run_Arena();
    }

    public void RunInstanceEvents(SimWorld instanceWorld)
        => instanceWorld.Events.Add(13.03f, () => instanceWorld.SwitchBgm(BgmId.TopP3));

    public void Tick(float delta, float elapsed)
    {
        if (elapsed is >= VoidzoneAppears and < VoidzoneEnds) KillInVoidzone();
    }

    // A holder's death sends the cannon off at once, on someone random.
    public void OnStatusLost(StatusLost lost)
    {
        if (lost.Reason != StatusLossReason.Died) return;
        var cannon = lost.StatusId switch
        {
            StatusId.SniperCannonFodder => Actions.SniperCannon,
            StatusId.HighPoweredSniperCannonFodder => Actions.HighPoweredSniperCannon,
            _ => null,
        };
        if (cannon is not null && world.Party.Find.RandomMember(world.Rng) is { } target) CastFromCentre(cannon, target);
    }

    private void Run_P2Omegas()
    {
        world.Events.Add(0f, () => centreOmega = SpawnP2Omega(BNpcBaseId.OmegaF, new Placement(Vector3.Zero, 0f), 0x31, targetable: false, new SpawnStatus(StatusId.Superfluid, 493)));
        world.Events.Add(0f, () => northOmega = SpawnP2Omega(BNpcBaseId.OmegaM, North, 0x10, targetable: true, new SpawnStatus(StatusId.OmegaF, 491)));
        world.Events.Add(0.68f, () => northOmega?.SetTargetable(false));
        world.Events.Add(0.77f, () => northOmega?.Cast(ActionId.DieF, animationLock: 2.1f));
        world.Events.Add(2.24f, () => northOmega?.CastFromHelper(new EnemyAction(ActionId.SuperfluidAnimationF) { Cast = new() { AnimationLock = 2.1f }, ShownAs = BNpcNameId.OmegaF }));
        world.Events.Add(2.42f, () => northOmega?.SetModelState(0x05));
        world.Events.Add(2.42f, () => northOmega?.RemoveStatus(StatusId.OmegaF));
        world.Events.Add(2.42f, () => northOmega?.AddStatus(StatusId.Superfluid, stacks: 493, overrideStacks: true));
        world.Events.Add(2.88f, () => northOmega?.Cast(ActionId.Unknown7b17, animationLock: 4.1f));
        world.Events.Add(3.45f, () => northOmega?.SetModelState(0x0B));
        world.Events.Add(6.97f, () => northOmega?.BattleTalk(BattleTalkId.ImitationOfMortalForm, 5000, shownAs: BNpcNameId.OmegaIntermission));
        world.Events.Add(10.09f, () => centreOmega?.Cast(ActionId.IntermissionTeleportF, Vector3.Zero, animationLock: 1.1f));
        world.Events.Add(10.09f, () => northOmega?.Cast(ActionId.IntermissionTeleportM, Vector3.Zero, animationLock: 1.1f));
        world.Events.Add(11.20f, () => centreOmega?.FadeOut());
        world.Events.Add(11.42f, () => northOmega?.SetPosition(new Placement(Vector3.Zero, 0f)));
        world.Events.Add(13.03f, () => northOmega?.BattleTalk(BattleTalkId.ReconfigurationSequence, 5000, shownAs: BNpcNameId.OmegaIntermission));
        world.Events.Add(13.12f, () => northOmega?.Cast(ActionId.IntermissionMergeStart, animationLock: 3.1f));
        world.Events.Add(13.75f, () => northOmega?.SetModelState(0x1B));
        world.Events.Add(16.15f, () => northOmega?.FadeOut());
    }

    private SimEnemy? SpawnP2Omega(uint baseId, Placement placement, byte modeAttributeFlags, bool targetable, SpawnStatus form)
    {
        var omega = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: baseId, NameId: BNpcNameId.OmegaM_1DD3, Level: Level, Targetable: targetable, EnemyList: EnemyListMode.Never, Placement: placement, InitialModeAttributeFlags: modeAttributeFlags, Statuses: [form], ModelState: 0x0B));
        if (omega is not null) omega.HelperName = BNpcNameId.OmegaFinal;
        return omega;
    }

    private void Run_FinalOmega()
    {
        world.Events.Add(15.90f, () => finalOmega = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.OmegaFinal, NameId: BNpcNameId.OmegaFinal, Level: Level, EnemyList: EnemyListMode.Manual, Placement: new Placement(Vector3.Zero, 0f))));
        world.Events.Add(16.15f, () => finalOmega?.Cast(ActionId.IntermissionMergeEnd, animationLock: 3.1f));
        world.Events.Add(19.09f, () => finalOmega?.BattleTalk(BattleTalkId.BlipBloopBleep, 5000, shownAs: BNpcNameId.OmegaIntermission));
        world.Events.Add(27.15f, () => finalOmega?.BattleTalk(BattleTalkId.ExperimentConcluded, 6000));
        world.Events.Add(33.18f, () => finalOmega?.SetTargetable(true));
        world.Events.Add(34.09f, () => finalOmega?.KeepFacing(world.Party.Get(PartyRole.MainTank)));
        world.Events.Add(34.20f, () => finalOmega?.SetVisibleInEnemyList(true));
        world.Events.Add(34.60f, () => finalOmega?.SetTarget(world.Party.Get(PartyRole.MainTank), follow: false));
    }

    private void Run_Arms(int set, float appear, float blow, float leave)
    {
        foreach (var spot in state.SetSpots(set))
        {
            var left = state.LeftArms[spot];
            world.Events.Add(7.19f, () => arms[spot] = SpawnArm(spot, left));
            world.Events.Add(appear, () => arms[spot]?.PlayActionTimeline(left ? ActionTimelineId.WarpEnd2 : ActionTimelineId.WarpEnd));
            world.Events.Add(blow, () => arms[spot]?.Cast(Actions.ColossalBlow));
            world.Events.Add(leave, () => arms[spot]?.PlayActionTimeline(left ? ActionTimelineId.WarpStart2 : ActionTimelineId.WarpStart));
        }
    }

    private SimEnemy? SpawnArm(int spot, bool left)
    {
        var at = TopCompass.Point(ArmRadius, TopP3IntermissionState.SpotBearing(spot));
        return world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: left ? BNpcBaseId.LeftArmUnit : BNpcBaseId.RightArmUnit,
            NameId: left ? BNpcNameId.LeftArmUnit : BNpcNameId.RightArmUnit,
            Level: Level, EnemyList: EnemyListMode.OnlyWhenVisible, Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(new Vector3(at.X, 0f, at.Y), 0f).Face(Vector3.Zero)));
    }

    private void Run_WaveRepeater(float start)
    {
        world.Events.Add(start, () => CastFromCentre(Actions.WaveRepeater1, Vector3.Zero));
        world.Events.Add(start + 7.07f, () => CastFromCentre(Actions.WaveRepeater2));
        world.Events.Add(start + 9.12f, () => CastFromCentre(Actions.WaveRepeater3));
        world.Events.Add(start + 11.18f, () => CastFromCentre(Actions.WaveRepeater4));
    }

    private void Run_SniperCannons()
    {
        world.Events.Add(10.00f, () => GiveDebuffs(state.SpreadRoles, StatusId.SniperCannonFodder));
        world.Events.Add(10.00f, () => GiveDebuffs(state.StackRoles, StatusId.HighPoweredSniperCannonFodder));
        world.Events.Add(29.11f, FireCannons);
    }

    private void Run_Arena()
    {
        SimEventObject? voidzone = null;
        world.Events.Add(10.00f, () => world.Map.AddEffect(packetFlags: 0x00200010U, index: 0x01));
        world.Events.Add(VoidzoneAppears, () => voidzone = world.SpawnEventObject(new EventObjectSpawnConfig { EObjId = EObjId.IntermissionVoidzone, TargetableStatus = 5, EventId = EObjId.TowerEventId, Arg2 = (0x50U << 16) | 3U }));
        world.Events.Add(19.09f, () => world.Map.AddEffect(packetFlags: 0x00020004U, index: 0x0B));
        world.Events.Add(19.09f, () => world.Map.AddEffect(packetFlags: 0x00080004U, index: 0x0A));
        world.Events.Add(21.10f, () => world.Map.AddEffect(packetFlags: 0x04000004U, index: 0x01));
        world.Events.Add(22.07f, () => world.Map.SetWeather(79, 0.1f));
        world.Events.Add(VoidzoneEnds, () => voidzone?.DirectorEObjMod(VoidzoneOff));
    }

    private void GiveDebuffs(IEnumerable<PartyRole> roles, ushort debuff)
    {
        foreach (var role in roles) world.Party.Get(role)?.AddStatus(debuff, 19f);
    }

    private void FireCannons()
    {
        foreach (var holder in LivingMembers(state.SpreadRoles)) CastFromCentre(Actions.SniperCannon, holder);
        foreach (var holder in LivingMembers(state.StackRoles)) CastFromCentre(Actions.HighPoweredSniperCannon, holder);
    }

    private List<SimCharacter> LivingMembers(IEnumerable<PartyRole> roles)
        => roles.Select(world.Party.Get).OfType<SimCharacter>().Where(member => member.IsAlive()).ToList();

    private void CastFromCentre(EnemyAction action, CastTarget target = default) => (finalOmega ?? northOmega)?.CastFromHelper(action, target, Centre);

    // UNVERIFIED that it kills outright.
    private void KillInVoidzone()
    {
        foreach (var member in world.Party.Find.InsideCircle(Vector3.Zero, VoidzoneRadius))
            member.Die(SimCharacterDeathExtensions.Environment, Loc.T("Died to the void zone (stood in the middle of the arena)"));
    }
}
