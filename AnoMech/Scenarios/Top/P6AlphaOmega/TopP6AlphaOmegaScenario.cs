using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P6AlphaOmega;

public sealed class TopP6AlphaOmegaScenario : IScenario
{
    public string Name => "Alpha Omega";
    public IPhase Phase => TopZone.P6;
    public float BgmSecondsAtStart => 9.73f + TopP6AlphaOmegaState.TimeOf(settingsWindow.Overrides.Start);

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly TopP6AlphaOmegaSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP6AlphaOmegaAi(), new TopP6AlphaOmegaTwAi()];

    private const byte CosmoMeteorArenaSlot = 0x15;
    private const float FacesNorthFrom = 172.59f;

    private sealed record Add(uint BNpcBaseId, uint NameId, Placement Placement, byte MapSlot)
    {
        public SimEnemy? Enemy { get; set; }
        public bool Standing => Enemy is { Dead: false };
    }

    private TopP6AlphaOmegaState state = null!;
    private SimWorld world = null!;
    private SimParty party = null!;
    private SimEnemy? boss;
    private Add[] comets = [];
    private Add[] meteors = [];
    private bool facesNorth;

    private float StartsAt => state.StartsAt;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = worldParam.Party;
        state = new TopP6AlphaOmegaState(world.Rng, party, settingsWindow.Overrides);
        comets = [.. new[] { (-6.5f, -11.26f, 0x11), (-13f, 0f, 0x10), (6.5f, -11.26f, 0x0C), (-6.5f, 11.26f, 0x0F), (13f, 0f, 0x0D), (6.5f, 11.26f, 0x0E) }
            .Select(c => new Add(BNpcBaseId.CosmoComet, BNpcNameId.CosmoComet, new Placement(new Vector3(c.Item1, 0f, c.Item2), 0f).Face(Vector3.Zero), (byte)c.Item3))];
        meteors = [.. new[] { (-10f, 0x12), (10f, 0x13) }
            .Select(m => new Add(BNpcBaseId.CosmoMeteor, BNpcNameId.CosmoMeteor, new Placement(new Vector3(0f, 0f, m.Item1), 0f), (byte)m.Item2))];
        facesNorth = StartsAt >= FacesNorthFrom;

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP6AlphaOmegaState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, PickUp);
        world.Events.StartingAt(StartsAt, () =>
        {
            Run_BattleTalks();
            Run_CosmoMemory();
            foreach (var time in new[] { 17.34f, 20.45f, 51.46f, 54.58f, 94.33f, 97.45f, 128.13f, 131.25f, 165.29f, 168.40f }) AutoAttack(time);
            CosmoArrow(21.57f, state.ArrowsInFirst[0]);
            CosmoDive(36.71f, 0);
            UnlimitedWaveCannon(55.70f, state.Exaflares[0]);
            WaveCannon(78.87f, 0);
            CosmoArrow(98.57f, state.ArrowsInFirst[1]);
            WaveCannon(112.68f, 1);
            UnlimitedWaveCannon(132.37f, state.Exaflares[1]);
            CosmoDive(150.54f, 1);
            Run_CosmoMeteor();
            world.Events.Add(208.03f, () => boss?.Cast(Actions.MagicNumber));
            world.Events.Add(224.20f, () => boss?.Cast(Actions.MagicNumber));
            Run_Enrage();
            foreach (var (time, bars) in GaugeFills) world.Events.Add(time, () => party.LimitBreak.Add(bars));
        });
    }

    public void Tick(float delta, float elapsed)
    {
        if (!facesNorth) boss?.KeepFacing(AutoAttackTarget());
    }

    // What the start leaves the party with: everyone's Dynamis, Alpha Omega's own, and the gauge.
    private void PickUp()
    {
        boss = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.AlphaOmega, NameId: BNpcNameId.AlphaOmega, Level: 90, Targetable: true,
            EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.AlphaOmega,
            Placement: new Placement(Vector3.Zero, -MathF.PI), Statuses: StartsAt > BrilliantDynamisAt ? [new SpawnStatus(StatusId.CodeMi)] : []));
        boss?.SetTarget(party.Get(PartyRole.MainTank), follow: false);
        boss?.SetProvokable(true);
        foreach (var member in party.ActiveMembers().ToList())
        {
            if (StartsAt < BrilliantDynamisAt) member.AddStatus(StatusId.QuickeningDynamis, stacks: 3);
            else member.AddStatus(state.HasSpentDynamis(((ISimPartyMember)member).Role) ? StatusId.SparkOfDynamis : StatusId.BrilliantDynamis);
        }
        if (StartsAt > MapEffectsLandAt) world.Map.AddEffect(0x00020001, CosmoMeteorArenaSlot);
        party.LimitBreak.Set(StartsAt is 0f or > ThirdBarBy ? 3f : GaugeFills.Where(fill => fill.At < StartsAt).Sum(fill => fill.Bars));
    }

    // Provoke moves the target; a fallen one passes it to the nearest.
    private SimCharacter? AutoAttackTarget()
        => boss?.Target is { } target && target.IsAlive() ? target : boss is null ? null : party.Find.Closest(boss.Position);

    private void Run_BattleTalks()
    {
        foreach (var (time, talk) in new[]
        {
            (0.09f, BattleTalkId.IAmTheOmega), (7.13f, BattleTalkId.PathThroughTheExpanse), (21.48f, BattleTalkId.TenMillionSuns),
            (36.62f, BattleTalkId.VelocityOfAWyrm), (55.61f, BattleTalkId.FlamesOfTheDragonstar), (165.20f, BattleTalkId.TestNearsItsConclusion),
            (172.55f, BattleTalkId.ImpactInvitingExtinction), (207.94f, BattleTalkId.MostFeebleOfSpecies), (224.11f, BattleTalkId.IncomprehensibleStrength),
            (238.28f, BattleTalkId.UnmeasurableMight), (248.35f, BattleTalkId.ClaimingThisVictory),
        })
            world.Events.Add(time, () => boss?.BattleTalk(talk, 6000));
    }

    private const float BrilliantDynamisAt = 15.47f;

    private void Run_CosmoMemory()
    {
        world.Events.Add(7.22f, () => boss?.Cast(Actions.CosmoMemory));
        world.Events.Add(BrilliantDynamisAt, () =>
        {
            boss?.AddStatus(StatusId.CodeMi);
            foreach (var member in party.ActiveMembers().ToList())
            {
                member.RemoveStatus(StatusId.QuickeningDynamis);
                member.AddStatus(StatusId.BrilliantDynamis);
            }
        });
    }

    // Flash Gale follows on the target and on whoever is farthest, one hit each even when they are the same.
    private void AutoAttack(float time)
    {
        world.Events.Add(time, () => boss?.Cast(ActionId.AlphaOmegaAutoAttack, animationLock: 1.1f));
        world.Events.Add(time + 0.8f, () =>
        {
            if (boss is null || party.Find.Farest(boss.Position) is not { } farthest) return;
            boss.CastFromHelper(Actions.FlashGale, AutoAttackTarget());
            boss.CastFromHelper(Actions.FlashGale, farthest);
        });
    }

    // Ten yalms wide each: the middle cross splits and runs out to both edges, the lines 15y out
    // cross the whole arena. The later of the two starts 2s after the first.
    private void CosmoArrow(float time, bool inFirst)
    {
        world.Events.Add(time, () => boss?.Cast(Actions.CosmoArrow));
        Lines(time + (inFirst ? 0f : 2.01f), 0f, [1, -1], steps: 3);
        Lines(time + (inFirst ? 2.01f : 0f), 15f, [-1], steps: 6);
        Lines(time + (inFirst ? 2.01f : 0f), -15f, [1], steps: 6);

        void Lines(float start, float offset, int[] directions, int steps)
        {
            foreach (var across in new[] { true, false })
            {
                world.Events.Add(start, () =>
                {
                    boss?.CastFromHelper(Actions.CosmoArrowOmen, at: ArrowLine(offset, across));
                    boss?.CastFromHelper(Actions.Inhale, at: ArrowLine(offset, across));
                });
                foreach (var direction in directions)
                    for (var step = 0; step < steps; step++)
                    {
                        var at = ArrowLine(offset + direction * (7.5f + 5f * step), across);
                        world.Events.Add(start + 10.06f + 2.006f * step, () => boss?.CastFromHelper(Actions.CosmoArrowLine, at: at));
                    }
            }
        }
    }

    private static Placement ArrowLine(float offset, bool across)
        => across ? new Placement(new Vector3(-20f, 0f, offset), MathF.PI / 2f) : new Placement(new Vector3(offset, 0f, -20f), 0f);

    private void CosmoDive(float time, int cast)
    {
        world.Events.Add(time, () => boss?.Cast(Actions.CosmoDive));
        world.Events.Add(time + 8.03f, () =>
        {
            if (boss is null) return;
            var byDistance = party.ActiveMembers().OrderBy(m => Vector3.DistanceSquared(m.Position, boss.Position)).ToList();
            foreach (var target in byDistance.Take(2)) boss.CastFromHelper(Actions.CosmoDiveTankbusters[cast], target);
            if (byDistance.Count > 2) boss.CastFromHelper(Actions.CosmoDiveStack, byDistance[^1]);
        });
    }

    private static readonly float[] ExaflareStarts = [0f, 1.025f, 2.005f, 3.03f];
    private const int ExaflareBlasts = 7;
    private const int UnlimitedWaveCannonPuddles = 6;

    private void UnlimitedWaveCannon(float time, ExaflareSweep sweep)
    {
        world.Events.Add(time, () => boss?.Cast(Actions.UnlimitedWaveCannon));
        for (var line = 0; line < ExaflareStarts.Length; line++)
        {
            var from = sweep.Start(line);
            var start = time + ExaflareStarts[line];
            world.Events.Add(start, () => boss?.CastFromHelper(Actions.ExaflareFirst, at: Blast(from, 0)));
            for (var blast = 1; blast < ExaflareBlasts; blast++)
            {
                var at = Blast(from, blast);
                world.Events.Add(start + 12.111f + 0.998f * blast, () => boss?.CastFromHelper(Actions.ExaflareRest, at: at));
            }
        }
        for (var wave = 0; wave < UnlimitedWaveCannonPuddles; wave++)
            world.Events.Add(time + 10.033f + 2.005f * wave, () => PuddlesUnderEveryone(Actions.UnlimitedWaveCannonPuddle));
    }

    private static Placement Blast(Direction from, int blast)
        => from.Apply(new Placement(new Vector3(0f, 0f, -24f + 8f * blast), 0f));

    private void PuddlesUnderEveryone(EnemyAction puddle)
    {
        foreach (var member in party.ActiveMembers().ToList())
            boss?.CastFromHelper(puddle, at: new Placement(member.Position, 0f));
    }

    private void WaveCannon(float time, int cast)
    {
        world.Events.Add(time, () => boss?.Cast(Actions.AlphaOmegaWaveCannon));
        InTwoWaves(time + 3.03f, time + 5.035f, state.FirstProteans[cast], target => boss?.CastFromHelper(Actions.WaveCannonProtean, at: new Placement(boss.Position, 0f).Face(target.Position)));
        world.Events.Add(time + 11.36f, () =>
        {
            var target = Alive(state.WildChargeTargets[cast]) ?? party.ActiveMembers().FirstOrDefault();
            if (target is null || boss is null) return;
            boss.SetRotation(boss.Placement().Face(target.Position).Rotation);
            boss.Cast(Actions.WildCharges[cast]);
        });
    }

    private void InTwoWaves(float first, float second, IReadOnlyList<PartyRole> firstTargets, Action<SimCharacter> castAt)
    {
        world.Events.Add(first, () => On(firstTargets));
        world.Events.Add(second, () => On(PerRole.All.Except(firstTargets)));

        void On(IEnumerable<PartyRole> roles)
        {
            foreach (var role in roles)
                if (Alive(role) is { } target) castAt(target);
        }
    }

    private SimCharacter? Alive(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    private const float MapEffectsLandAt = 181.00f;

    private void Run_CosmoMeteor()
    {
        world.Events.Add(FacesNorthFrom, () =>
        {
            facesNorth = true;
            boss?.KeepFacing(null);
            boss?.SetRotation(MathF.PI);
        });
        world.Events.Add(172.64f, () => boss?.Cast(Actions.CosmoMeteor));
        world.Events.Add(177.62f, () => boss?.AddStatus(StatusId.CosmoMeteorForm, stacks: 0x229, overrideStacks: true));
        world.Events.Add(177.62f, () => boss?.SetModelState(0x1C));
        world.Events.Add(177.66f, () => PuddlesUnderEveryone(Actions.CosmoMeteorPuddle));
        world.Events.Add(180.69f, () =>
        {
            foreach (var add in comets.Concat(meteors)) world.Map.AddEffect(0x00020004, add.MapSlot);
        });
        world.Events.Add(MapEffectsLandAt, () => world.Map.AddEffect(0x00020001, CosmoMeteorArenaSlot));
        world.Events.Add(181.09f, () =>
        {
            foreach (var add in comets.Concat(meteors))
                add.Enemy = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: add.BNpcBaseId, NameId: add.NameId, Level: 90, Targetable: true,
                    EnemyList: EnemyListMode.Always, Placement: add.Placement));
        });
        InTwoWaves(182.83f, 183.86f, state.FirstSpreads[0], Spread);
        InTwoWaves(188.84f, 189.87f, state.FirstSpreads[1], Spread);
        world.Events.Add(192.76f, () =>
        {
            foreach (var role in state.FlareTargets) Alive(role)?.AttachLockonVfx(LockonId.CosmoMeteorFlare);
        });
        world.Events.Add(193.06f, () => Enrage(comets));
        world.Events.Add(200.86f, ResolveFlaresAndStack);
        world.Events.Add(201.89f, () =>
        {
            boss?.RemoveStatus(StatusId.CosmoMeteorForm);
            boss?.Cast(ActionId.CosmoMeteorEnd, animationLock: 5.1f);
            boss?.SetModelState(0);
        });
        world.Events.Add(203.19f, () => Enrage(meteors));
    }

    private void Spread(SimCharacter target) => boss?.CastFromHelper(Actions.CosmoMeteorSpread, target);

    private void ResolveFlaresAndStack()
    {
        var stackTarget = Alive(state.StackTarget)
                          ?? party.ActiveMembers().FirstOrDefault(m => !state.FlareTargets.Contains(((ISimPartyMember)m).Role));
        if (stackTarget is not null) boss?.CastFromHelper(Actions.CosmoMeteorStack, stackTarget);
        foreach (var role in state.FlareTargets)
            if (Alive(role) is { } flare) boss?.CastFromHelper(Actions.CosmoMeteorFlare, flare);
    }

    private static void Enrage(IEnumerable<Add> adds)
    {
        foreach (var add in adds.Where(add => add.Standing)) add.Enemy!.Cast(Actions.CosmoMeteorEnrage);
    }

    // Alpha Omega's enrage ends in its own death: the party's damage is not checked.
    private void Run_Enrage()
    {
        world.Events.Add(238.37f, () => boss?.Cast(Actions.RunMi));
        world.Events.Add(267.58f, () => boss?.Defeat());
    }

    // -- Limit breaks --

    // By when the gauge is up again after Cosmo Memory's tank limit break empties it.
    private const float ThirdBarBy = 156f;

    // UNVERIFIED: retail's third bar comes anywhere from 154.6 to 162.6.
    private static readonly (float At, float Bars)[] GaugeFills =
    [
        (13.19f, 0.24f), (15.47f, 0.9f), (44.74f, 0.09f), (81.90f, 0.09f), (83.91f, 0.09f), (90.23f, 0.21f), (115.71f, 0.09f), (117.71f, 0.09f), (124.04f, 0.21f),
        .. Enumerable.Range(0, 51).Select(tick => (11.71f + 3f * tick, 0.0205f)),
    ];

    public void OnLimitBreakLanded(LimitBreakLanded landed)
    {
        if (LimitBreak3.KindOf(landed.ActionId) is not { } kind) return;
        if (kind == LimitBreakKind.Healer)
            foreach (var member in party.ActiveMembers().ToList()) member.RemoveStatus(StatusId.MagicNumber);
        if (kind == LimitBreakKind.Caster) Clear(comets, landed, firstAfter: 4.89f, step: 0.134f);
        if (kind == LimitBreakKind.PhysicalRanged) Clear(meteors, landed, firstAfter: 3.16f, step: 0.27f);
        ReturnToGauge(landed.User, kind);
    }

    private void Clear(Add[] adds, LimitBreakLanded landed, float firstAfter, float step)
    {
        var area = new AoeQuery(landed.ActionId, landed.Aim, 0f, null, null, 0f);
        var hit = adds.Where(add => add.Standing && area.SignedDistance(add.Placement.Position) <= add.Enemy!.HitboxRadius).ToList();
        for (var i = 0; i < hit.Count; i++)
        {
            var add = hit[i];
            world.Events.Add(firstAfter + step * i, () => add.Enemy?.Defeat());
            world.Events.Add(firstAfter + step * i + 0.04f, () => world.Map.AddEffect(0x00080004, add.MapSlot));
        }
    }

    // Brilliant Dynamis fills the gauge again after a limit break its holder lands, once.
    private void ReturnToGauge(SimCharacter user, LimitBreakKind kind)
    {
        if (!user.HasStatus(StatusId.BrilliantDynamis)) return;
        world.Events.Add(kind switch { LimitBreakKind.Tank => 3.83f, LimitBreakKind.Healer => 6.01f, _ => 5.03f }, () =>
        {
            if (!user.IsAlive() || !user.HasStatus(StatusId.BrilliantDynamis)) return;
            user.RemoveStatus(StatusId.BrilliantDynamis);
            user.AddStatus(StatusId.SparkOfDynamis);
            party.LimitBreak.Set(3f);
        });
    }

    public void OnStatusLost(StatusLost lost)
    {
        if (lost is { StatusId: StatusId.MagicNumber, Reason: StatusLossReason.Expired })
            lost.Holder.DieOfStatus(StatusId.MagicNumber, Loc.T("no healer limit break 3"));
    }
}
