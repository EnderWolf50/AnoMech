using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.P2BjCc;

// Brute Justice and Cruise Chaser from 2s before J Kick until Apocalyptic Ray's last hit.
public sealed class TeaP2BjCcScenario : IScenario
{
    private const float BossSpeed = 7f;
    private const float NisiSeconds = 36f;
    private const float CompressedSeconds = 29f;
    private const float FinalJudgmentSeconds = 45f;
    private const float ChakramRadius = 21.5f;

    private const float LiquidRageWakes = 4.8f;
    private const float DrainageReach = 7f;
    // UNVERIFIED.
    private const float DrainsAgain = 3f;

    private const float MissilePuddleRadius = 5f;
    private const float SmallIceRadius = 6f;
    private const float LargeIceRadius = 9f;
    // UNVERIFIED for the grown ice.
    private const float SmallIceFreezes = 9.9f;
    private const float LargeIceFreezes = 13f;
    private const float MineTrigger = 2.5f;
    // UNVERIFIED: how long a player lasts in a puddle.
    private const float PuddleSeconds = 3f;

    private const float ShieldAhead = 4.26f;
    private const float ShieldLasts = 5.93f;
    private const float ShieldHalfAngle = 60f;
    private const float ShieldReach = 25f;
    // Of the whole shield, by one player in front of it: five break it in 2.8s.
    private const float ShieldWornPerSecond = 0.071f;

    private const float GaolRadius = 2.88f;
    private const float SuperJumpLands = 0.93f;

    private static readonly (ushort Status, uint Lockon, EnemyAction Crash, EnemyAction Punish)[] Elements =
    [
        (StatusId.CompressedWater, LockonId.CompressedWater, TeaActions.CrashingWave, TeaActions.PunishingWave),
        (StatusId.CompressedLightning, LockonId.CompressedLightning, TeaActions.CrashingThunder, TeaActions.PunishingThunder),
    ];

    public string Name => "Judgment Nisi";
    public IPhase Phase => TeaZone.P2;
    public IReadOnlyList<IScenarioAi> AiStrats => [new TeaP2BjCcAi(), new TeaP2BjCcTwAi()];
    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public float BgmSecondsAtStart => 141.06f;

    private readonly TeaP2BjCcSettingsWindow settingsWindow = new();
    private SimWorld world = null!;
    private SimParty party = null!;
    private TeaP2BjCcState state = null!;
    private IScenarioAi<TeaP2BjCcState>? ai;

    private SimEnemy? bruteJustice;
    private SimEnemy? cruiseChaser;
    private SimEnemy? plasmaShield;
    private float shieldLeft;
    private readonly int[] stacksGone = new int[2];
    private readonly Dictionary<SimEnemy, float> liquidRageWakesAt = [];
    private readonly List<Vector3> mines = [];
    private readonly List<(Vector3 At, float Radius, ushort StatusId)> puddles = [];
    private float rayFacing;

    public TeaP2BjCcState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        LastState = state = new TeaP2BjCcState(world.Rng, party, settingsWindow.Overrides);
        bruteJustice = cruiseChaser = plasmaShield = null;
        Array.Clear(stacksGone);
        liquidRageWakesAt.Clear();
        mines.Clear();
        puddles.Clear();
        DiagnosticLog.Info($"[TeaP2BjCc] Roll: nisi {string.Join(" ", state.Nisi.Select(n => $"{n.Key}={n.Value}"))}, "
                           + $"judgment {string.Join(" ", state.Judgment.Select(j => $"{j.Key}={j.Value}"))}, water {state.FirstWater}, lightning {state.FirstLightning}, "
                           + $"chakrams {state.ChakramBearing}, enumerations {string.Join(" ", state.Enumerations)}, ice {state.IceTank}.");

        ai = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<TeaP2BjCcState>)AiStrats[idx] : null;
        ai?.Run(state, world);

        world.Events.Add(0f, SpawnRobots);
        world.Events.Add(1.91f, () => bruteJustice?.BattleTalk(BattleTalkId.BruteJusticeArrives, 4000));
        world.Events.Add(2.00f, () =>
        {
            bruteJustice?.Cast(TeaActions.JKick);
            cruiseChaser?.PlayActionTimeline(ActionTimelineId.WarpEnd);
            world.Map.SetWeather(Weather.FairSkiesP2, transition: 1f);
            world.Map.AddEffect(0x00020004, 7);
        });
        world.Events.Add(5.07f, RobotsTurnOnTheTanks);
        world.Events.Add(10.17f, () => cruiseChaser?.Cast(TeaActions.Whirlwind));
        world.Events.Add(13.17f, () => bruteJustice?.Cast(ActionId.JudgmentNisi, animationLock: 2.1f));
        world.Events.Add(17.95f, GiveNisis);
        world.Events.Add(20.32f, () => bruteJustice?.Cast(ActionId.LinkUp, animationLock: 2.1f));
        world.Events.Add(23.31f, AimChakrams);
        world.Events.Add(24.11f, () =>
        {
            Compress(0, party.Get(state.FirstWater));
            Compress(1, party.Get(state.FirstLightning));
        });
        world.Events.Add(25.17f, () => { foreach (var chakram in state.Objects.Chakrams) chakram.ActorControl.PopIn(); });
        world.Events.Add(26.20f, () => { foreach (var chakram in state.Objects.Chakrams) chakram.Cast(TeaActions.EyeOfTheChakram); });
        world.Events.Add(29.33f, () => cruiseChaser?.Cast(ActionId.OpticalSight, animationLock: 4.1f));
        world.Events.Add(31.29f, HawkBlastersUnderEveryone);
        world.Events.Add(34.47f, () => { foreach (var chakram in state.Objects.Chakrams) chakram.Despawn(); });
        world.Events.Add(35.44f, () => cruiseChaser?.Cast(ActionId.Photon, animationLock: 3.1f));
        world.Events.Add(38.79f, () => PhotonHits(PerRole.All));
        world.Events.Add(45.62f, () => cruiseChaser?.Cast(TeaActions.SpinCrusher));

        world.Events.Add(57.51f, () => bruteJustice?.Cast(ActionId.MissileCommand, animationLock: 3.1f));
        world.Events.Add(61.66f, EarthMissiles);
        world.Events.Add(63.57f, MarkEnumerationsAndIce);
        world.Events.Add(63.67f, HiddenMinefields);
        world.Events.Add(68.68f, EnumerationsAndIce);
        world.Events.Add(75.90f, ExplodeMinesLeft);
        world.Events.Add(78.93f, () => GoOffIfStanding(state.Objects.Tornadoes.FirstOrDefault()));

        world.Events.Add(80.60f, () => bruteJustice?.BattleTalk(BattleTalkId.FinalJudgmentProtocol, 4000));
        world.Events.Add(80.69f, () => bruteJustice?.Cast(ActionId.Verdict, animationLock: 2.1f));
        for (var t = 85.48f; t < 133f; t += 3f) world.Events.Add(t, GiveFinalJudgments);
        world.Events.Add(87.80f, () =>
        {
            cruiseChaser?.Cast(ActionId.LimitCutP2, animationLock: 3.1f);
            cruiseChaser?.Follow(null);
        });
        world.Events.Add(87.83f, () => bruteJustice?.Cast(ActionId.Flarethrower, animationLock: 0.2f));
        world.Events.Add(90.38f, () =>
        {
            cruiseChaser?.AddStatus(StatusId.Invincibility);
            cruiseChaser?.SetAnimationState(1, 1);
        });
        world.Events.Add(92.05f, FlarethrowerAtNearest);
        world.Events.Add(92.75f, SpawnPlasmaShield);
        world.Events.Add(92.85f, () =>
        {
            cruiseChaser?.SetModelState(4);
            cruiseChaser?.SetAnimationState(0, 1);
        });
        world.Events.Add(92.75f + ShieldLasts, PlasmaShieldRunsOut);
        world.Events.Add(99.95f, () => cruiseChaser?.Cast(cruiseChaser.HasStatus(StatusId.DamageUp) ? TeaActions.WhirlwindWithDamageUp : TeaActions.Whirlwind));
        world.Events.Add(108.65f, () => GoOffIfStanding(state.Objects.Tornadoes.FirstOrDefault()));

        world.Events.Add(125.11f, () => cruiseChaser?.Cast(PropellerWind()));
        world.Events.Add(128.17f, () => bruteJustice?.Cast(TeaActions.Gavel));
        world.Events.Add(133.15f, JudgeNisis);
        world.Events.Add(133.88f, ClearTornadoes);
        world.Events.Add(140.38f, () => cruiseChaser?.Cast(ActionId.Photon, animationLock: 3.1f));
        world.Events.Add(143.72f, () => PhotonHits([PartyRole.MainTank, PartyRole.OffTank]));
        world.Events.Add(147.39f, () => bruteJustice?.Cast(TeaActions.DoubleRocketPunch, bruteJustice.Target));
        world.Events.Add(154.53f, () => bruteJustice?.Cast(ActionId.SuperJump, animationLock: 0.2f));
        world.Events.Add(158.78f, SuperJumpOnFarthest);
        world.Events.Add(161.14f, ApocalypticRay);
        foreach (var t in new[] { 161.77f, 162.84f, 163.91f, 164.98f, 166.06f })
            world.Events.Add(t, () => bruteJustice?.CastFromHelper(TeaActions.ApocalypticRayHit, at: new Placement(bruteJustice.Position, rayFacing)));
    }

    public void RunInstanceEvents(SimWorld instanceWorld) => instanceWorld.Events.Add(2.00f, () => instanceWorld.SwitchBgm(Bgm.P2));

    public void OnActionResolved(ActionResolved resolved)
    {
        PassCompressedOn(resolved);
        BurnLiquidRages(resolved);
    }

    public void OnStatusLost(StatusLost lost)
    {
        LoseCompressed(lost);
        DieInAPuddle(lost);
    }

    public void Tick(float delta, float elapsed)
    {
        TouchNisis();
        WakeLiquidRages(elapsed);
        SetOffMines();
        TickPuddles();
        WearPlasmaShieldDown(delta);
        ai?.Tick(state, world, delta);
    }

    private List<SimCharacter> Living() => party.ActiveMembers().ToList();

    private SimCharacter? Living(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    private static float Distance(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    // -- The robots -------------------------------------------------------------------------

    private void SpawnRobots()
    {
        state.Objects.BruteJustice = bruteJustice = Spawn(BNpcBaseId.BruteJustice, BNpcNameId.BruteJustice, BNpcLayoutId.BruteJustice, -6f);
        state.Objects.CruiseChaser = cruiseChaser = Spawn(BNpcBaseId.CruiseChaser, BNpcNameId.CruiseChaser, BNpcLayoutId.CruiseChaser, 4f);

        SimEnemy? Spawn(uint baseId, uint nameId, uint layoutId, float x) => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: baseId, NameId: nameId, Level: Level,
            Targetable: false, EnemyList: EnemyListMode.Manual, Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(new Vector3(x, 0f, 0f), 0f), LayoutId: layoutId));
    }

    private void RobotsTurnOnTheTanks()
    {
        foreach (var (robot, tank) in new[] { (bruteJustice, PartyRole.MainTank), (cruiseChaser, PartyRole.OffTank) })
        {
            robot?.SetTargetable(true);
            robot?.SetVisibleInEnemyList(true);
            robot?.SetTarget(Living(tank), speed: BossSpeed);
        }
    }

    private void PhotonHits(IEnumerable<PartyRole> roles)
    {
        foreach (var member in roles.Select(Living).OfType<SimCharacter>()) cruiseChaser?.CastFromHelper(TeaActions.PhotonHit, member);
    }

    // -- The nisis --------------------------------------------------------------------------

    public static NisiLetter? NisiOf(SimCharacter member)
        => Enum.GetValues<NisiLetter>().Cast<NisiLetter?>().FirstOrDefault(letter => member.HasStatus(StatusId.FinalDecreeNisi[(int)letter!]));

    private void GiveNisis()
    {
        foreach (var (role, letter) in state.Nisi) Living(role)?.AddStatus(StatusId.FinalDecreeNisi[(int)letter], NisiSeconds);
    }

    // The game sends the judgments again and again until Gavel, so they never run out, but the penalty
    // once (combat log).
    private void GiveFinalJudgments()
    {
        foreach (var (role, letter) in state.Judgment)
        {
            if (Living(role) is not { } member) continue;
            member.AddStatus(StatusId.FinalJudgment[(int)letter], FinalJudgmentSeconds);
            if (!member.HasStatus(StatusId.FinalJudgmentPenaltyIII)) member.AddStatus(StatusId.FinalJudgmentPenaltyIII);
        }
    }

    // Two players touching: one without a nisi gets the other's, for its full time; two different ones
    // each get the other's as well and are sentenced for it.
    private void TouchNisis()
    {
        var living = Living().Where(m => StatusId.FinalDecreeNisi.Count(m.HasStatus) < 2).ToList();
        for (var i = 0; i < living.Count; i++)
            for (var j = i + 1; j < living.Count; j++)
            {
                var (a, b) = (living[i], living[j]);
                var (nisiA, nisiB) = (NisiOf(a), NisiOf(b));
                if (nisiA == nisiB || Distance(a.Position, b.Position) > a.HitboxRadius + b.HitboxRadius) continue;
                if (nisiB is { } fromB) a.AddStatus(StatusId.FinalDecreeNisi[(int)fromB], NisiSeconds);
                if (nisiA is { } fromA) b.AddStatus(StatusId.FinalDecreeNisi[(int)fromA], NisiSeconds);
                if (nisiA is null || nisiB is null) continue;
                Sentence(a, TeaActions.FinalSentenceForTouching);
                Sentence(b, TeaActions.FinalSentenceForTouching);
            }
    }

    private void Sentence(SimCharacter member, EnemyAction sentence) => bruteJustice?.CastFromHelper(sentence, member, at: member.Placement());

    // Anyone dead fails it for the rest.
    private void JudgeNisis()
    {
        var failed = state.Judgment.Any(j => Living(j.Key)?.HasStatus(StatusId.FinalDecreeNisi[(int)j.Value]) != true);
        bruteJustice?.BattleTalk(failed ? BattleTalkId.GavelFails : BattleTalkId.GavelPasses, 4000);
        world.Events.Add(2.09f, () =>
        {
            foreach (var member in Living())
            {
                foreach (var statusId in new[] { StatusId.FinalDecreeNisi, StatusId.FinalJudgment }.SelectMany(ids => ids)) member.RemoveStatus(statusId);
                member.RemoveStatus(StatusId.FinalJudgmentPenaltyIII);
                member.RemoveStatus(StatusId.CompressedWater);
                member.RemoveStatus(StatusId.CompressedLightning);
                member.RemoveStatus(StatusId.WaterResistanceDownII);
                member.RemoveStatus(StatusId.LightningResistanceDownII);
                if (failed) Sentence(member, TeaActions.FinalSentenceAtGavel);
            }
        });
    }

    // -- Compressed Water and Lightning -----------------------------------------------------

    private void Compress(int element, SimCharacter? member)
    {
        if (member is null || !member.IsAlive()) return;
        member.AddStatus(Elements[element].Status, CompressedSeconds);
        member.AttachLockonVfx(Elements[element].Lockon);
    }

    // It crashes on its holder as it runs out, and on everyone if its holder dies.
    private void LoseCompressed(StatusLost lost)
    {
        var element = Array.FindIndex(Elements, e => e.Status == lost.StatusId);
        if (element < 0) return;
        if (lost.Reason == StatusLossReason.Expired) bruteJustice?.CastFromHelper(Elements[element].Crash, at: lost.Holder.Placement());
        if (lost.Reason == StatusLossReason.Died) bruteJustice?.CastFromHelper(Elements[element].Punish, at: lost.Holder.Placement());
    }

    // The next one goes to a survivor of the stack who hasn't held the element before.
    private void PassCompressedOn(ActionResolved resolved)
    {
        var element = Array.FindIndex(Elements, e => e.Crash == resolved.Action);
        if (element < 0) return;
        var resistanceDown = element == 0 ? StatusId.WaterResistanceDownII : StatusId.LightningResistanceDownII;
        var round = ++stacksGone[element];
        var candidates = resolved.Hits.Except(resolved.Killed).Where(m => !m.HasStatus(resistanceDown)).OfType<ISimPartyMember>().Select(m => m.Role).ToList();
        if (candidates.Count > 0)
            world.Events.Add(0.70f, () => Compress(element, party.Get(state.NextCompressed(element == 0 ? Compressed.Water : Compressed.Lightning, round, candidates))));
        if (element == 0) world.Events.Add(0.55f, () => SpawnLiquidRage(resolved.Origin));
    }

    // -- The Liquid Rages -------------------------------------------------------------------

    private void SpawnLiquidRage(Placement at)
    {
        if (world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.LiquidRage, NameId: BNpcNameId.LiquidRage, Level: Level,
                Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.Visible, Placement: at with { Rotation = 0f })) is not { } rage) return;
        state.Objects.Tornadoes.Add(rage);
        liquidRageWakesAt[rage] = world.Events.Elapsed + LiquidRageWakes - 0.55f;
    }

    private void WakeLiquidRages(float elapsed)
    {
        foreach (var rage in state.Objects.Tornadoes.Where(rage => elapsed >= liquidRageWakesAt[rage]))
        {
            if (party.Find.Closest(rage.Position) is not { } nearest || Distance(nearest.Position, rage.Position) > DrainageReach) continue;
            liquidRageWakesAt[rage] = elapsed + DrainsAgain;
            rage.Cast(TeaActions.Drainage, nearest);
        }
    }

    private static void GoOffIfStanding(SimEnemy? rage) => rage?.Cast(TeaActions.SevereContamination);

    private void FreezeWithin(Vector3 ice, float reach)
    {
        if (state.Objects.Tornadoes.FirstOrDefault(t => Distance(t.Position, ice) <= reach) is not { } rage) return;
        state.Objects.Tornadoes.Remove(rage);
        world.Events.Add(0.7f, rage.FadeOut);
        world.Events.Add(1.1f, () => state.Objects.GelidGaol = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.GelidGaol, NameId: BNpcNameId.GelidGaol, Level: Level,
            Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.Visible, Placement: new Placement(rage.Position, 0f))));
    }

    private void BurnLiquidRages(ActionResolved resolved)
    {
        if (resolved.Action != TeaActions.FlarethrowerCone) return;
        foreach (var rage in state.Objects.Tornadoes.Intersect(resolved.NpcHits).ToList())
        {
            state.Objects.Tornadoes.Remove(rage);
            world.Events.Add(1f, rage.FadeOut);
        }
    }

    private void ClearTornadoes()
    {
        foreach (var rage in state.Objects.Tornadoes) rage.FadeOut();
        state.Objects.Tornadoes.Clear();
        state.Objects.GelidGaol?.FadeOut();
        state.Objects.GelidGaol = null;
    }

    // -- Chakrams and Hawk Blasters ---------------------------------------------------------

    // Each lines itself up with a player of its own picking.
    private void AimChakrams()
    {
        var living = Living();
        if (living.Count == 0) return;
        foreach (var bearing in new[] { state.ChakramBearing, state.ChakramBearing + 180f })
        {
            var placement = new Placement(Geometry.OnCompass(bearing, ChakramRadius), 0f).Face(state.PickRandom(living).Position);
            world.Events.Add(0.96f, () =>
            {
                if (world.SpawnEnemy(new EnemySpawnConfig(
                        BNpcBaseId: BNpcBaseId.SteamChakram, NameId: BNpcNameId.SteamChakram, Level: Level,
                        Targetable: false, EnemyList: EnemyListMode.Manual, Visibility: SpawnVisibility.HiddenUntilPopIn,
                        Placement: placement, LayoutId: BNpcLayoutId.SteamChakram)) is { } chakram)
                    state.Objects.Chakrams.Add(chakram);
            });
        }
    }

    private void HawkBlastersUnderEveryone()
    {
        foreach (var at in Living().Select(m => m.Position).ToList())
            world.Events.Add(0.23f, () => cruiseChaser?.CastFromHelper(TeaActions.HawkBlasterP2, at, at: new Placement(at, 0f)));
    }

    // -- Missile Command --------------------------------------------------------------------

    private List<Vector3> TwoFarthestFromBruteJustice()
        => bruteJustice is { } boss ? party.Find.FarestN(boss.Position, 2).Select(m => m.Position).ToList() : [];

    private void EarthMissiles()
    {
        var missile = 0u;
        foreach (var at in TwoFarthestFromBruteJustice())
        {
            var k = missile++;
            bruteJustice?.CastFromHelper(TeaActions.EarthMissile, at, at: new Placement(at, 0f));
            world.Events.Add(3.84f, () => SpawnPuddle(EObjId.EarthMissileVoidzone, EObjId.MissileVoidzonesEntityId + k, 0x510003u - (k << 16),
                at, MissilePuddleRadius, StatusId.Sludge, fades: 11.70f));
        }
    }

    private void HiddenMinefields()
    {
        foreach (var at in TwoFarthestFromBruteJustice())
        {
            bruteJustice?.CastFromHelper(TeaActions.HiddenMinefield, at, at: new Placement(at, 0f));
            world.Events.Add(3.00f, () => mines.Add(at));
        }
    }

    private void SetOffMines()
    {
        foreach (var at in mines.Where(at => Living().Exists(m => Distance(m.Position, at) <= MineTrigger)).ToList())
        {
            mines.Remove(at);
            bruteJustice?.CastFromHelper(TeaActions.HiddenMine, at: new Placement(at, 0f));
        }
    }

    private void ExplodeMinesLeft()
    {
        if (mines.Count > 0) bruteJustice?.CastFromHelper(TeaActions.HiddenMineShrapnel, at: new Placement(mines[0], 0f));
        mines.Clear();
    }

    private void MarkEnumerationsAndIce()
    {
        foreach (var role in state.Enumerations) Living(role)?.AttachLockonVfx(LockonId.Enumeration);
        Living(state.IceTank)?.AttachLockonVfx(LockonId.EarthMissileIce);
    }

    private void EnumerationsAndIce()
    {
        foreach (var member in state.Enumerations.Select(Living).OfType<SimCharacter>())
            bruteJustice?.CastFromHelper(TeaActions.Enumeration, member.Position, at: new Placement(member.Position, 0f));
        if (Living(state.IceTank) is not { } tank) return;
        var ice = tank.Position;
        bruteJustice?.CastFromHelper(TeaActions.EarthMissileIce, tank, at: new Placement(ice, 0f));
        world.Events.Add(0.97f, () =>
        {
            SpawnPuddle(EObjId.SmallIceVoidzone, EObjId.IceVoidzonesEntityId, 0x520003u, ice, SmallIceRadius, StatusId.Frostbite, fades: 6.75f, sets: 2.77f);
            FreezeWithin(ice, SmallIceFreezes);
        });
        world.Events.Add(4.87f, () =>
        {
            SpawnPuddle(EObjId.LargeIceVoidzone, EObjId.IceVoidzonesEntityId + 1, 0x530003u, ice, LargeIceRadius, StatusId.Frostbite, fades: 5.75f);
            FreezeWithin(ice, LargeIceFreezes);
        });
    }

    private void SpawnPuddle(uint eobjId, uint entityId, uint arg2, Vector3 at, float radius, ushort statusId, float fades, float sets = 0f)
    {
        var visual = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = eobjId,
            Placement = new Placement(at, 0f),
            EventId = EObjId.DirectorEventId,
            EntityId = entityId,
            TargetableStatus = 5,
            Arg2 = arg2,
        });
        var puddle = (at, radius, statusId);
        world.Events.Add(sets, () => puddles.Add(puddle));
        world.Events.Add(fades, () =>
        {
            puddles.Remove(puddle);
            visual?.DirectorEObjMod(7);
        });
        world.Events.Add(fades + 3.2f, () => visual?.Despawn());
    }

    // The status leaves with the player who steps out; only a tank outlasts it.
    private void TickPuddles()
    {
        foreach (var member in Living())
            foreach (var statusId in new[] { StatusId.Sludge, StatusId.Frostbite })
            {
                var inside = puddles.Exists(p => p.StatusId == statusId && Distance(p.At, member.Position) <= p.Radius);
                if (inside == member.HasStatus(statusId)) continue;
                if (inside) member.AddStatus(statusId, PuddleSeconds);
                else member.RemoveStatus(statusId);
            }
    }

    private static void DieInAPuddle(StatusLost lost)
    {
        if (lost is { Reason: StatusLossReason.Expired, StatusId: StatusId.Sludge or StatusId.Frostbite } && !DamageCheck.IsTank(lost.Holder))
            lost.Holder.DieOfStatus(lost.StatusId, Loc.T("stayed in a puddle"));
    }

    // -- Limit Cut and Flarethrower ---------------------------------------------------------

    private void SpawnPlasmaShield()
    {
        if (cruiseChaser is not { } boss) return;
        shieldLeft = 1f;
        plasmaShield = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.PlasmaShield, NameId: BNpcNameId.PlasmaShield, Level: Level,
            Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible, DisplayFlags: 0x40003,
            Placement: boss.Placement().MoveForward(ShieldAhead)));
    }

    // Standing in front of it stands in for hitting it, which does nothing from its sides or behind.
    private void WearPlasmaShieldDown(float delta)
    {
        if (plasmaShield is not { } shield) return;
        shieldLeft -= ShieldWornPerSecond * delta * Living().Count(InFront);
        if (shieldLeft > 0f) return;
        plasmaShield = null;
        shield.Defeat(corpseFadeDelay: 2.13f);
        CruiseChaserComesOut();

        bool InFront(SimCharacter member)
        {
            var toMember = member.Position - shield.Position;
            var facing = new Vector3(MathF.Sin(shield.Rotation), 0f, MathF.Cos(shield.Rotation));
            return Distance(member.Position, shield.Position) <= ShieldReach
                   && Vector3.Dot(facing, toMember) >= MathF.Cos(float.DegreesToRadians(ShieldHalfAngle)) * toMember.Length();
        }
    }

    private void PlasmaShieldRunsOut()
    {
        if (plasmaShield is not { } shield) return;
        plasmaShield = null;
        shield.Despawn();
        CruiseChaserComesOut();
        cruiseChaser?.AddStatus(StatusId.DamageUp);
    }

    private void CruiseChaserComesOut()
    {
        if (cruiseChaser is not { } boss) return;
        boss.SetModelState(0);
        boss.SetAnimationState(0, 0);
        boss.RemoveStatus(StatusId.Invincibility);
        boss.SetTarget(Living(PartyRole.OffTank), speed: BossSpeed);
    }

    private void FlarethrowerAtNearest()
    {
        if (bruteJustice is not { } boss || party.Find.Closest(boss.Position) is not { } nearest) return;
        boss.SetRotation(boss.Placement().Face(nearest.Position).Rotation);
        boss.Cast(TeaActions.FlarethrowerCone);
    }

    // -- Propeller Wind and after -----------------------------------------------------------

    private EnemyAction PropellerWind() => TeaActions.PropellerWind with
    {
        Area = new() { AdjustTargets = new Unsheltered(BehindTheGaol) },
    };

    private sealed class Unsheltered(Func<Vector3, Vector3, bool> sheltered) : ITargetAdjustment
    {
        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
            => hits.Where(m => !sheltered(m.Position, ctx.Caster.Position)).ToList();
    }

    private bool BehindTheGaol(Vector3 at, Vector3 from)
    {
        if (state.Objects.GelidGaol is not { } gaol) return false;
        var toGaol = new Vector2(gaol.Position.X - from.X, gaol.Position.Z - from.Z);
        var toPlayer = new Vector2(at.X - from.X, at.Z - from.Z);
        if (toPlayer.Length() < toGaol.Length()) return false;
        var halfWidth = MathF.Asin(MathF.Min(GaolRadius / toGaol.Length(), 1f));
        return Vector2.Dot(Vector2.Normalize(toGaol), Vector2.Normalize(toPlayer)) >= MathF.Cos(halfWidth);
    }

    private void SuperJumpOnFarthest()
    {
        if (bruteJustice is not { } boss || party.Find.Farest(boss.Position) is not { } bait) return;
        var landing = new Placement(bait.Position, boss.Rotation);
        boss.SetTarget(null);
        boss.Follow(null);
        boss.Cast(TeaActions.SuperJumpHit, bait);
        world.Events.Add(SuperJumpLands, () => boss.SetPosition(landing));
    }

    // At whoever is farthest as he turns; the five rays keep that line.
    private void ApocalypticRay()
    {
        if (bruteJustice is not { } boss || party.Find.Farest(boss.Position) is not { } aim) return;
        rayFacing = boss.Placement().Face(aim.Position).Rotation;
        boss.TurnTo(rayFacing);
        boss.Cast(ActionId.ApocalypticRay, animationLock: 7.1f);
    }
}
