using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.PrimalRoulette;

public sealed class PrimalRouletteScenario : IScenario
{
    public string Name => "Primal Roulette";
    public IPhase Phase => UwuZone.Ultima;
    public IReadOnlyList<IScenarioAi> AiStrats => [new PrimalRouletteTwAi()];
    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;

    private const float ViscousCast = 5.9f;
    private const float ViscousLands = 6.4f;
    private const float SummonCastSeconds = 2f;
    private const float AutoAttackEvery = 3.02f;
    private const float WeightOfTheLandEvery = 3f;
    private const int WeightsOfTheLand = 3;
    // UNVERIFIED: how many puddles a wave has, and who they fall on; Ultimate Annihilation's are four random players'.
    private const int WeightOfTheLandPuddles = 4;

    // UNVERIFIED: how long each runs; the bursts come when the fight has them.
    private static readonly float[] ViscousSeconds = [12f, 32f, 52f];
    private static readonly Placement UltimaBetweenAAndTwo = new(new Vector3(0f, 0f, -12f), MathF.PI);
    // UNVERIFIED: the sides the two images dash from; any two crossing dashes leave the same corners safe.
    private static readonly Placement[] IfritImagePlacements =
    [
        new(new Vector3(0f, 0f, 19.5f), MathF.PI),
        new(new Vector3(19.5f, 0f, 0f), -MathF.PI / 2f),
    ];

    private readonly PrimalRouletteSettingsWindow settingsWindow = new();

    private SimWorld world = null!;
    private SimParty party = null!;
    private UwuUtils utils = null!;
    private PrimalRouletteState state = null!;

    private SimEnemy? ultima;
    private SimEnemy? garuda;
    private SimEnemy? ifrit;
    private SimEnemy? titan;
    private readonly List<SimEnemy?> ifritImages = [];

    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        var instanceUtils = new UwuUtils(instanceWorld);
        instanceWorld.Events.Add(1f, () =>
        {
            instanceUtils.UpdateArena(1);
            instanceUtils.UpdateArena(2);
            instanceUtils.UpdateArena(4);
        });
    }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        utils = new UwuUtils(world);
        state = new PrimalRouletteState(world.Rng, party, settingsWindow.Overrides);
        ifritImages.Clear();

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<PrimalRouletteState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, () => utils.SpawnArenaFloor());
        world.Events.Add(0f, SpawnBosses);
        world.Events.Add(0.6f, () => ultima?.SetTarget(party.Get(PartyRole.MainTank)));
        world.Events.Add(ViscousCast, () => ultima?.Cast(ActionId.ViscousAetheroplasmRoulette, animationLock: 1.1f));
        world.Events.Add(ViscousLands, GiveViscousAetheroplasm);
        AutoAttacks();

        for (var turn = 0; turn < state.Order.Count; turn++)
        {
            var summoned = PrimalRouletteState.SummonedAt[turn];
            switch (state.Order[turn])
            {
                case Primal.Ifrit:
                    Summon(ActionId.PostUltimatePredation2, summoned);
                    Ifrit(summoned);
                    break;
                case Primal.Garuda:
                    Summon(ActionId.PostUltimatePredation1, summoned);
                    Garuda(summoned);
                    break;
                case Primal.Titan:
                    Summon(ActionId.PostUltimatePredation3, summoned);
                    Titan(summoned);
                    break;
            }
        }
    }

    // Each debuff bursts on its holder as it runs out, for the whole party to share.
    public void OnStatusLost(StatusLost lost)
    {
        if (lost is not { StatusId: StatusId.ViscousAetheroplasm, Reason: StatusLossReason.Expired }) return;
        ultima?.CastFromHelper(Actions.ViscousAetheroplasm, lost.Holder);
    }

    private void Summon(uint actionId, float summoned)
        => world.Events.Add(summoned - SummonCastSeconds, () => ultima?.Cast(actionId, animationLock: 2.1f));

    private void Ifrit(float summoned)
    {
        world.Events.Add(summoned + 0.3f, () => ifrit?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(summoned + 2.1f, () => ifritImages.ForEach(image => image?.PlayActionTimeline(ActionTimelineId.WarpEnd)));
        world.Events.Add(summoned + 4.2f, () => ifrit?.Cast(ActionId.EruptionIfrit, animationLock: 2.1f));
        world.Events.Add(summoned + 4.2f, EruptionPuddles);
        world.Events.Add(summoned + 4.2f, () => ifritImages.ForEach(image => image?.Cast(Actions.CrimsonCyclone)));
        world.Events.Add(summoned + 12.2f, () => ifrit?.Cast(Actions.Hellfire));
        world.Events.Add(summoned + 17.3f, () => ifrit?.PlayActionTimeline(ActionTimelineId.WarpStart));
    }

    private void Garuda(float summoned)
    {
        world.Events.Add(summoned + 0.3f, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(summoned + 4.2f, () => garuda?.Cast(Actions.WickedWheelAwaken));
        world.Events.Add(summoned + 9.2f, () => garuda?.CastFromHelper(Actions.WickedTornadoRoulette));
        world.Events.Add(summoned + 11.1f, () => garuda?.Cast(Actions.AerialBlast));
        world.Events.Add(summoned + 19.3f, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpStart2));
        utils.FeatherRain(() => garuda, summoned + 19.3f, summoned + 20.8f);
    }

    // He comes down only after the first puddles are out.
    private void Titan(float summoned)
    {
        for (var wave = 0; wave < WeightsOfTheLand; wave++)
            world.Events.Add(summoned + 2.1f + wave * WeightOfTheLandEvery, WeightOfTheLand);
        world.Events.Add(summoned + 2.5f, () => titan?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(summoned + 11.2f, () => titan?.Cast(Actions.EarthenFury));
        world.Events.Add(summoned + 16.3f, () => titan?.PlayActionTimeline(ActionTimelineId.WarpStart));
    }

    private void EruptionPuddles()
    {
        if (ifrit is null) return;
        foreach (var bait in party.Find.FarestN(ifrit.Position, 2))
            UwuUtils.CastOnLocation(ifrit, Actions.EruptionPuddle, bait.Position);
    }

    private void WeightOfTheLand()
    {
        foreach (var role in RoleList.Random(world.Rng, party, WeightOfTheLandPuddles).List)
            UwuUtils.CastOnLocation(titan, Actions.WeightOfTheLand, party.Get(role)?.Position ?? Vector3.Zero);
    }

    private void GiveViscousAetheroplasm()
    {
        for (var i = 0; i < state.ViscousHolders.Count; i++)
            party.Get(state.ViscousHolders[i])?.AddStatus(StatusId.ViscousAetheroplasm, ViscousSeconds[i], sourceObject: ultima?.GameObjectId ?? default);
    }

    private void AutoAttacks()
    {
        byte variation = 0;
        for (var time = 2.5f; time < PrimalRouletteState.SummonedAt[^1] + 20f; time += AutoAttackEvery)
            world.Events.Add(time, () =>
            {
                if (ultima is not { AnimationLock: false }) return;
                ultima.Cast(Actions.UltimaAttack, party.Get(PartyRole.MainTank), animationVariation: variation);
                variation = (byte)((variation + 1) % 3);
            });
    }

    private void SpawnBosses()
    {
        ultima = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.UltimaWeapon,
            NameId: BNpcNameId.UltimaWeapon,
            LayoutId: BNpcLayoutId.UltimaWeapon,
            Level: UwuUtils.Level,
            Targetable: true,
            EnemyList: EnemyListMode.Always,
            Visibility: SpawnVisibility.Visible,
            Placement: UltimaBetweenAAndTwo,
            InitialModeAttributeFlags: 0x11,
            Statuses: UwuUtils.WokenAtSpawn(isUltima: true),
            AnimationState: UwuUtils.AwakenedAnimationState));
        var centre = new Placement(Vector3.Zero, MathF.PI);
        garuda = SpawnHiddenPrimal(BNpcBaseId.Garuda, BNpcNameId.Garuda, BNpcLayoutId.Garuda, centre);
        ifrit = SpawnHiddenPrimal(BNpcBaseId.Ifrit, BNpcNameId.Ifrit, BNpcLayoutId.Ifrit, centre);
        titan = SpawnHiddenPrimal(BNpcBaseId.Titan, BNpcNameId.Titan, BNpcLayoutId.Titan, centre);
        foreach (var placement in IfritImagePlacements)
            ifritImages.Add(SpawnHiddenPrimal(BNpcBaseId.Ifrit, BNpcNameId.Ifrit, BNpcLayoutId.Ifrit, placement));
    }

    private SimEnemy? SpawnHiddenPrimal(uint baseId, uint nameId, uint layoutId, Placement placement) =>
        world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: baseId,
            NameId: nameId,
            LayoutId: layoutId,
            Level: UwuUtils.Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: placement,
            Statuses: UwuUtils.WokenAtSpawn(isUltima: false),
            AnimationState: UwuUtils.AwakenedAnimationState));
}
