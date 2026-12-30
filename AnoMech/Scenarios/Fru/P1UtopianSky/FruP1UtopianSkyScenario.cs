using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P1UtopianSky.FruP1UtopianSkyState;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P1UtopianSky;

public sealed class FruP1UtopianSkyScenario : IScenario
{
    public string Name => "Utopian Sky";
    public IPhase Phase => FruZone.P1;

    public IReadOnlyList<IScenarioAi> AiStrats => [new FruP1UtopianSkyTwAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly FruP1UtopianSkySettingsWindow settingsWindow = new();

    // UNVERIFIED: how near a player has to be for the fog to show them an image.
    private const float FogSight = 9f;

    private SimWorld world = null!;
    private FruP1UtopianSkyState state = null!;
    private SimEnemy? boss;
    private readonly SimEnemy?[] images = new SimEnemy?[Images];
    private readonly bool[] shown = new bool[Images];
    private bool imagesInFog;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new FruP1UtopianSkyState(world.Rng, settingsWindow.Overrides);
        boss = null;
        Array.Clear(images);
        Array.Clear(shown);
        imagesInFog = false;
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<FruP1UtopianSkyState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnActors);
        world.Events.Add(0.5f, () =>
        {
            boss?.SetTarget(world.Party.Get(PartyRole.MainTank), follow: false);
            world.Party.Get(PartyRole.MainTank)?.AddStatus(StatusId.PowderMarkTrail, BurnMarkAt - 0.5f);
        });
        world.Events.Add(CastAt, () => boss?.Cast(state.Fire ? ActionId.UtopianSkyFire : ActionId.UtopianSkyLightning));
        world.Events.Add(FogAt, () =>
        {
            boss?.SetTargetable(false);
            world.Map.SetWeather(WeatherId.Fog, 2f);
        });
        world.Events.Add(ImagesAppearAt, () => imagesInFog = true);
        world.Events.Add(HandsRaisedAt, () => ForEachRaised(image => image.SetModelState(4)));
        world.Events.Add(ImagesLeaveAt, HideImages);
        world.Events.Add(LinesAt - 0.1f, () => ForEachRaised(image => image.PlayActionTimeline(ActionTimelineId.WarpEnd)));
        world.Events.Add(LinesAt, () => ForEachRaised(image => image.Cast(Actions.BlastingZone)));
        world.Events.Add(StackSpreadAt, ResolveStackOrSpread);
        world.Events.Add(StackSpreadAt + 1.5f, () => ForEachRaised(image => image.PlayActionTimeline(ActionTimelineId.WarpStart)));
    }

    public void Tick(float delta, float elapsed)
    {
        if (!imagesInFog || world.Party.Player is not { } player) return;
        for (var i = 0; i < Images; i++)
        {
            var near = player.Placement().DistanceSq(ImagePosition(i)) <= FogSight * FogSight;
            if (near == shown[i]) continue;
            if (near) Show(i);
            else Hide(i);
        }
    }

    private void SpawnActors()
    {
        boss = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Fatebreaker,
            NameId: BNpcNameId.Fatebreaker,
            Level: Level,
            Targetable: true,
            EnemyList: EnemyListMode.OnlyWhenVisible,
            Placement: new Placement(Vector3.Zero, MathF.PI),
            LayoutId: LayoutId.Fatebreaker));
        for (var i = 0; i < Images; i++)
            images[i] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.FatebreakersImage,
                NameId: BNpcNameId.FatebreakersImage,
                Level: Level,
                EnemyList: EnemyListMode.Never,
                Visibility: SpawnVisibility.HiddenUntilShown,
                Placement: new Placement(ImagePosition(i), 0f).Face(Vector3.Zero),
                LayoutId: LayoutId.FatebreakersImage));
    }

    private void Show(int image)
    {
        shown[image] = true;
        images[image]?.PlayActionTimeline(ActionTimelineId.WarpEnd);
    }

    private void Hide(int image)
    {
        shown[image] = false;
        images[image]?.PlayActionTimeline(state.HandRaised(image) ? TimelineId.RaisedImageHide : TimelineId.ImageHide);
    }

    private void HideImages()
    {
        imagesInFog = false;
        for (var i = 0; i < Images; i++)
            if (shown[i]) Hide(i);
    }

    private void ForEachRaised(Action<SimEnemy> act)
    {
        for (var i = 0; i < Images; i++)
            if (state.HandRaised(i) && images[i] is { } image) act(image);
    }

    // The mark goes off early if its holder dies.
    public void OnStatusLost(StatusLost lost)
    {
        if (lost.StatusId != StatusId.PowderMarkTrail || lost.Reason == StatusLossReason.Removed) return;
        var nearest = world.Party.ActiveMembers().Where(m => m != lost.Holder)
            .MinBy(m => m.Placement().DistanceSq(lost.Holder));
        boss?.CastFromHelper(Actions.BurnMark, lost.Holder);
        if (nearest is not null) boss?.CastFromHelper(Actions.BurnMark, nearest);
    }

    private void ResolveStackOrSpread()
    {
        if (state.Fire)
            foreach (var role in state.StackTargets) CastOn(Actions.SinboundFire, world.Party.Get(role));
        else
            foreach (var member in world.Party.ActiveMembers().ToList()) CastOn(Actions.SinboundThunder, member);
    }

    private void CastOn(Core.EnemyActions.EnemyAction action, SimCharacter? target)
    {
        if (target is { } member && member.IsAlive()) boss?.CastFromHelper(action, member);
    }
}
