using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P1TurnOfTheHeavens.FruP1TurnOfTheHeavensState;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P1TurnOfTheHeavens;

public sealed class FruP1TurnOfTheHeavensScenario : IScenario
{
    public string Name => "Turn of the Heavens";
    public IPhase Phase => FruZone.P1;

    public IReadOnlyList<IScenarioAi> AiStrats => [new FruP1TurnOfTheHeavensTwAi(mainTankYields: false), new FruP1TurnOfTheHeavensTwAi(mainTankYields: true)];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly FruP1TurnOfTheHeavensSettingsWindow settingsWindow = new();

    private const int FettersParam = 0xC8;

    private SimWorld world = null!;
    private FruP1TurnOfTheHeavensState state = null!;
    private SimEnemy? boss, coneImage, haloImage, lightningImage, fireImage;
    private readonly SimEnemy?[] tetherImages = new SimEnemy?[Tethers];
    private readonly SimTether?[] tethers = new SimTether?[Tethers];
    private readonly SimEnemy?[] halos = new SimEnemy?[Halos];
    private readonly List<float> coneHeadings = [];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new FruP1TurnOfTheHeavensState(world.Rng, world.Party, settingsWindow.Overrides);
        boss = coneImage = haloImage = lightningImage = fireImage = null;
        Array.Clear(tetherImages);
        Array.Clear(tethers);
        Array.Clear(halos);
        coneHeadings.Clear();
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<FruP1TurnOfTheHeavensState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnActors);
        world.Events.Add(CastAt - 9.1f, () => coneImage?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(CyclonicCastAt, () => coneImage?.Cast(state.Pairs ? ActionId.CyclonicBreakPairs : ActionId.CyclonicBreakSpread, animationLock: 3.44f));
        world.Events.Add(CastAt - 1.2f, () =>
        {
            haloImage?.PlayActionTimeline(ActionTimelineId.WarpEnd);
            lightningImage?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });
        world.Events.Add(ConesAt(0), FirstCones);
        world.Events.Add(CastAt, () => haloImage?.Cast(state.Fire ? ActionId.TurnOfTheHeavensFire : ActionId.TurnOfTheHeavensLightning, animationLock: 2.44f));
        world.Events.Add(CastAt, () => lightningImage?.Cast(Actions.BurntStrikeLightning));
        world.Events.Add(CastAt, () => lightningImage?.CastFromHelper(Actions.Burnout));
        for (var wave = 1; wave < ConeWaves; wave++)
        {
            var halfSteps = wave - 1;
            world.Events.Add(ConesAt(wave), () => RepeatCones(halfSteps));
        }
        world.Events.Add(ConesAt(1), PairsOrSpread);
        world.Events.Add(CastAt + 2.4f, () => coneImage?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(CastAt + 4.8f, () => fireImage?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(FireLineCastAt, () => fireImage?.Cast(Actions.BurntStrikeFire));
        world.Events.Add(FireLineCastAt, () => fireImage?.CastFromHelper(Actions.Blastburn));
        world.Events.Add(CastAt + 6.8f, () =>
        {
            foreach (var image in tetherImages) image?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });
        world.Events.Add(CastAt + 7.1f, SpawnHalos);
        for (var i = 0; i < Tethers; i++)
        {
            var tether = i;
            world.Events.Add(TetherAt, () => TetherPlayer(tether));
            world.Events.Add(TetherAt + 0.05f, () => tetherImages[tether]?.Cast(ActionId.BoundOfFaith));
            world.Events.Add(FettersAt, () => Fetter(tether));
            world.Events.Add(FettersAt + 0.52f, () => tetherImages[tether]?.SetModelState(28));
            world.Events.Add(ChargeAt, () => Charge(tether));
            world.Events.Add(StacksAt, () => Hit(tether));
            world.Events.Add(StacksAt + 0.12f, () => tetherImages[tether]?.SetModelState(0));
            world.Events.Add(StacksAt + 1.74f, () => tetherImages[tether]?.PlayActionTimeline(ActionTimelineId.WarpStart));
        }
        world.Events.Add(CastAt + 9.4f, () => haloImage?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(HalosCastAt, () =>
        {
            for (var i = 0; i < Halos; i++) halos[i]?.Cast(state.IsLarge(i) ? Actions.BrightfireLarge : Actions.BrightfireSmall);
        });
        world.Events.Add(CastAt + 12.06f, () => lightningImage?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(CastAt + 18.08f, () => fireImage?.PlayActionTimeline(ActionTimelineId.WarpStart));
        // UNVERIFIED: when the spent halos go.
        world.Events.Add(HalosAt + 2.4f, () =>
        {
            foreach (var halo in halos) halo?.Despawn();
        });
        world.Events.Add(CastAt + 23.35f, () =>
        {
            boss?.PlayActionTimeline(ActionTimelineId.WarpEnd);
            boss?.SetTargetable(true);
        });
    }

    private void SpawnActors()
    {
        boss = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Fatebreaker,
            NameId: BNpcNameId.Fatebreaker,
            Level: Level,
            EnemyList: EnemyListMode.OnlyWhenVisible,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(Vector3.Zero, 0f),
            LayoutId: LayoutId.Fatebreaker));
        coneImage = SpawnImage(Vector3.Zero);
        haloImage = SpawnImage(new Vector3(0f, 0f, -7.5f));
        lightningImage = SpawnImage(Direction.W.Apply(new Vector3(0f, 0f, -Geometry.ArenaRadius)));
        fireImage = SpawnImage(new Vector3(0f, 0f, -Geometry.ArenaRadius));
        tetherImages[0] = SpawnImage(Direction.SW.Apply(new Vector3(0f, 0f, -Geometry.ArenaRadius)));
        tetherImages[1] = SpawnImage(Direction.SE.Apply(new Vector3(0f, 0f, -Geometry.ArenaRadius)));
    }

    private SimEnemy? SpawnImage(Vector3 position) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.FatebreakersImage,
        NameId: BNpcNameId.FatebreakersImage,
        Level: Level,
        EnemyList: EnemyListMode.OnlyWhenVisible,
        Visibility: SpawnVisibility.HiddenUntilShown,
        Placement: new Placement(position, 0f).Face(Vector3.Zero),
        LayoutId: LayoutId.FatebreakersImage));

    private void SpawnHalos()
    {
        for (var i = 0; i < Halos; i++)
            halos[i] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: state.IsFire(i) ? BNpcBaseId.HaloOfFlame : BNpcBaseId.HaloOfLevin,
                NameId: state.IsFire(i) ? BNpcNameId.HaloOfFlame : BNpcNameId.HaloOfLevin,
                Level: Level,
                EnemyList: EnemyListMode.Never,
                Placement: new Placement(HaloPosition(i), 0f).Face(Vector3.Zero)));
    }

    private void FirstCones()
    {
        foreach (var member in world.Party.ActiveMembers().ToList())
        {
            var cone = new Placement(Vector3.Zero, 0f).Face(member.Position);
            coneHeadings.Add(cone.Rotation);
            coneImage?.CastFromHelper(Actions.CyclonicBreakFirst, at: cone);
        }
    }

    // Each half step turns every cone 22.5° clockwise.
    private void RepeatCones(int halfSteps)
    {
        foreach (var heading in coneHeadings)
            coneImage?.CastFromHelper(Actions.CyclonicBreakRest, at: new Placement(Vector3.Zero, heading - halfSteps * MathF.PI / 8f));
    }

    // The spread's lightning strikes where its caster stands, not its target.
    private void PairsOrSpread()
    {
        foreach (var member in world.Party.ActiveMembers().ToList())
        {
            if (!state.Pairs) coneImage?.CastFromHelper(Actions.SinsmiteSpread, member, at: member.Placement());
            else if (member is ISimPartyMember p && p.Role.IsDps() != state.SupportPairs) coneImage?.CastFromHelper(Actions.SinsmokePair, member);
        }
    }

    private SimCharacter? Tethered(int tether)
        => state.Tethered.Get(tether) is { } member && member.IsAlive() ? member : null;

    private void TetherPlayer(int tether)
    {
        if (Tethered(tether) is not { } member) return;
        tethers[tether] = world.Tether(tetherImages[tether], member, TetherId.FallOfFaithFire);
        member.AddStatus(StatusId.Prey, StacksAt - TetherAt);
        member.AddStatus(StatusId.FatedBurnMark, 15f);
    }

    private void Fetter(int tether)
    {
        tethers[tether]?.Despawn();
        if (Tethered(tether) is not { } member) return;
        tetherImages[tether]?.Cast(ActionId.FloatingFetters, member, animationLock: 2.1f);
        member.AddStatusParam(StatusId.FloatingFetters, FettersParam, FettersDuration);
    }

    private void Charge(int tether)
    {
        if (Tethered(tether) is { } member)
            tetherImages[tether]?.Cast(ActionId.SolemnChargeBoundOfFaith, member, animationLock: 3.1f);
    }

    private void Hit(int tether)
    {
        if (Tethered(tether) is { } member) tetherImages[tether]?.CastFromHelper(Actions.SinsmokeBoundOfFaith, member);
    }

    public void OnStatusLost(StatusLost lost)
    {
        if (lost.StatusId == StatusId.FatedBurnMark && lost.Reason == StatusLossReason.Died)
            boss?.CastFromHelper(Actions.FatedBurnMark, lost.Holder.Position);
    }
}
