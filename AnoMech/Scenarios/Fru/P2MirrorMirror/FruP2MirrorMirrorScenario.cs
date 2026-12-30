using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P2MirrorMirror.FruP2MirrorMirrorState;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P2MirrorMirror;

public sealed class FruP2MirrorMirrorScenario : IScenario
{
    public string Name => "Mirror, Mirror";
    public IPhase Phase => FruZone.P2;

    public IReadOnlyList<IScenarioAi> AiStrats => [new FruP2MirrorMirrorTwAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly FruP2MirrorMirrorSettingsWindow settingsWindow = new();

    private const int ConesPerSource = 4;

    private SimWorld world = null!;
    private FruP2MirrorMirrorState state = null!;
    private SimEnemy? usurper;
    private readonly SimEnemy?[] mirrors = new SimEnemy?[Spots];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new FruP2MirrorMirrorState(world.Rng, settingsWindow.Overrides);
        usurper = null;
        Array.Clear(mirrors);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<FruP2MirrorMirrorState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnActors);
        world.Events.Add(0.6f, () => usurper?.SetModelState(4));
        world.Events.Add(0.6f, () => usurper?.AddStatus(TransfigurationStatus, statusParam: UsurperLightTransformation));
        world.Events.Add(CastAt, () => usurper?.Cast(ActionId.MirrorMirror, animationLock: 2.1f));
        world.Events.Add(CastAt + 3.1f, () => usurper?.SetTarget(world.Party.Get(PartyRole.MainTank)));
        world.Events.Add(MirrorsShowAt, () =>
        {
            MirrorEffect(MapEffect.WhiteMirrorShow, state.WhiteMirror);
            foreach (var red in state.RedMirrors) MirrorEffect(MapEffect.RedMirrorShow, red);
        });
        world.Events.Add(KickCastAt, () => usurper?.VoiceLine(VoiceLineId.ScytheKick));
        world.Events.Add(KickCastAt, () => usurper?.Cast(Actions.ScytheKick));
        world.Events.Add(KickCastAt + 0.98f, () => usurper?.SetModeAttributeFlags(0xF9));
        world.Events.Add(KickAt, () =>
        {
            foreach (var red in state.RedMirrors) MirrorEffect(MapEffect.RedMirrorCharge, red);
        });
        world.Events.Add(WhiteKickAt, () => mirrors[state.WhiteMirror]?.Cast(Actions.ReflectedScytheKickWhite));
        world.Events.Add(WhiteKickAt, () =>
        {
            foreach (var red in state.RedMirrors) mirrors[red]?.Cast(Actions.ReflectedScytheKickRed);
        });
        world.Events.Add(WhiteConesAt, () => HouseOfLight(mirrors[state.WhiteMirror]));
        world.Events.Add(UsurperConesAt, () => HouseOfLight(usurper));
        world.Events.Add(KickCastAt + 7.34f, () => usurper?.SetModeAttributeFlags(0xFC));
        world.Events.Add(WhiteConesAt + 1.37f, () => MirrorEffect(MapEffect.IceMirrorHide, state.WhiteMirror));
        world.Events.Add(RedConesAt, () =>
        {
            foreach (var red in state.RedMirrors) HouseOfLight(mirrors[red]);
        });
        world.Events.Add(BanishCastAt, () => usurper?.VoiceLine(VoiceLineId.Banish));
        world.Events.Add(BanishCastAt, () => usurper?.Cast(state.Pairs ? ActionId.BanishPairsCast : ActionId.BanishSpreadCast, animationLock: 3.1f));
        world.Events.Add(RedConesAt + 1.4f, () =>
        {
            foreach (var red in state.RedMirrors) MirrorEffect(MapEffect.IceMirrorHide, red);
        });
        world.Events.Add(BanishAt, Banish);
    }

    private void SpawnActors()
    {
        usurper = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.UsurperP2,
            NameId: BNpcNameId.Usurper,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, MathF.PI),
            ModelCharaId: ModelCharaId.UsurperLight,
            InitialModeAttributeFlags: 0xFC,
            LayoutId: LayoutId.UsurperP2));
        foreach (var mirror in state.RedMirrors.Append(state.WhiteMirror))
            mirrors[mirror] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.IceMirror,
                NameId: BNpcNameId.IceMirror,
                Level: Level,
                EnemyList: EnemyListMode.Never,
                Placement: new Placement(MirrorPosition(mirror), 0f).Face(Vector3.Zero),
                LayoutId: LayoutId.IceMirror));
    }

    private void MirrorEffect(uint effect, int mirror) => world.Map.AddEffect(effect, (byte)(MapEffect.FirstMirror + mirror));

    private void HouseOfLight(SimEnemy? source)
    {
        if (source is null) return;
        var baits = world.Party.ActiveMembers().OrderBy(m => m.Placement().DistanceSq(source)).Take(ConesPerSource).ToList();
        foreach (var bait in baits)
            source.CastFromHelper(Actions.HouseOfLightDiamondDust, at: source.Placement().Face(bait.Position));
    }

    // Pairs go on the DPS.
    private void Banish()
    {
        foreach (var target in world.Party.ActiveMembers().Where(m => !state.Pairs || m is ISimPartyMember p && p.Role.IsDps()).ToList())
            usurper?.CastFromHelper(state.Pairs ? Actions.BanishPairs : Actions.BanishSpread, target);
    }
}
