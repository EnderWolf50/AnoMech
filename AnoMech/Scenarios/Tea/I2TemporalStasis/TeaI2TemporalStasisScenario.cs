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

namespace AnoMech.Scenarios.Tea.I2TemporalStasis;

// From the last robot leaving at the end of P2 until Alexander Prime turns targetable.
public sealed class TeaI2TemporalStasisScenario : IScenario
{
    private const float HouseArrestLength = 5f;
    // UNVERIFIED: pairs 31y apart live.
    private const float RestrainingOrderLength = 30f;
    private const float RobotX = 6f;

    public string Name => "Temporal Stasis";
    public IPhase Phase => TeaZone.I2;
    public IReadOnlyList<IScenarioAi> AiStrats => [new TeaI2TemporalStasisAi(), new TeaI2TemporalStasisTwAi()];
    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public float BgmSecondsAtStart => 180.6f;

    private readonly TeaI2TemporalStasisSettingsWindow settingsWindow = new();
    private SimWorld world = null!;
    private SimParty party = null!;
    private TeaI2TemporalStasisState state = null!;

    private SimEnemy? alexanderPrime;
    private SimEnemy? bruteJustice;
    private SimEnemy? cruiseChaser;
    private readonly List<SimTether> tethers = [];
    // Nearest first, as time stops.
    private IReadOnlyList<SimCharacter> swordBaits = [];
    private IReadOnlyList<SimCharacter> flameBaits = [];

    public TeaI2TemporalStasisState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        LastState = state = new TeaI2TemporalStasisState(world.Rng, party, settingsWindow.Overrides);
        alexanderPrime = bruteJustice = cruiseChaser = null;
        tethers.Clear();
        swordBaits = flameBaits = [];
        DiagnosticLog.Info($"[TeaI2TemporalStasis] Roll: Brute Justice {(state.BruteJusticeEast ? "east" : "west")}, "
                           + $"{string.Join(" ", state.Debuffs.Select(d => $"{d.Key}={d.Value}"))}.");

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TeaI2TemporalStasisState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnBosses);
        world.Events.Add(1.19f, () =>
        {
            world.Map.AddEffect(0x00020004, 7);
            world.Map.AddEffect(0x00020001, 2);
            world.Map.SetWeather(Weather.BeyondTime, transition: 1f);
        });
        world.Events.Add(3.17f, () => alexanderPrime?.BattleTalk(BattleTalkId.AlexanderPrimeArrives, 4000));
        world.Events.Add(4.33f, () =>
        {
            foreach (var boss in new[] { alexanderPrime, bruteJustice, cruiseChaser }) boss?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });
        world.Events.Add(7.46f, GiveDebuffs);
        world.Events.Add(7.55f, () => alexanderPrime?.Cast(ActionId.TemporalStasis, animationLock: 5.1f));
        world.Events.Add(16.64f, StopTime);
        world.Events.Add(18.48f, RemoveDebuffs);
        world.Events.Add(18.57f, Plaints);
        world.Events.Add(20.47f, () =>
        {
            swordBaits = NearestTo(cruiseChaser, 3);
            flameBaits = NearestTo(bruteJustice, 2);
            TurnCruiseChaserTo(0);
            TurnBruteJusticeTo(0);
        });
        world.Events.Add(20.60f, AlphaSword);
        world.Events.Add(20.70f, () => alexanderPrime?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(20.86f, Flarethrower);
        world.Events.Add(21.54f, () => TurnCruiseChaserTo(1));
        world.Events.Add(21.67f, AlphaSword);
        world.Events.Add(22.61f, () => TurnCruiseChaserTo(2));
        world.Events.Add(22.61f, () => TurnBruteJusticeTo(1));
        world.Events.Add(22.74f, AlphaSword);
        world.Events.Add(23.06f, Flarethrower);
        world.Events.Add(23.83f, () => cruiseChaser?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(25.25f, () => bruteJustice?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(25.60f, ResumeTime);
        world.Events.Add(26.75f, AlexanderPrimeReturns);
    }

    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        instanceWorld.Events.Add(15.52f, () => instanceWorld.SwitchBgm(Bgm.TimeStop));
        instanceWorld.Events.Add(25.60f, () => instanceWorld.SwitchBgm(Bgm.P3));
    }

    private void SpawnBosses()
    {
        var bruteJusticeX = state.BruteJusticeEast ? RobotX : -RobotX;
        alexanderPrime = SpawnUnseen(BNpcBaseId.AlexanderPrime, BNpcNameId.AlexanderPrime, BNpcLayoutId.AlexanderPrime, new Vector3(0f, 0f, -12f));
        bruteJustice = SpawnUnseen(BNpcBaseId.BruteJustice, BNpcNameId.BruteJustice, BNpcLayoutId.BruteJustice, new Vector3(bruteJusticeX, 0f, 0f));
        cruiseChaser = SpawnUnseen(BNpcBaseId.CruiseChaser, BNpcNameId.CruiseChaser, BNpcLayoutId.CruiseChaser, new Vector3(-bruteJusticeX, 0f, 0f));
    }

    private SimEnemy? SpawnUnseen(uint baseId, uint nameId, uint layoutId, Vector3 at)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: baseId, NameId: nameId, Level: Level,
            Targetable: false, EnemyList: EnemyListMode.Manual, Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(at, 0f), LayoutId: layoutId));

    // -- The debuffs ------------------------------------------------------------------------

    private List<SimCharacter> Living(StasisDebuff debuff)
        => state.With(debuff).Select(party.Get).OfType<SimCharacter>().Where(m => m.IsAlive()).ToList();

    private void GiveDebuffs()
    {
        foreach (var member in Living(StasisDebuff.AggravatedAssault)) member.AddStatus(StatusId.AggravatedAssaultDecided);
        Bind(StasisDebuff.HouseArrest, StatusId.HouseArrestDecided, TetherId.HouseArrest);
        Bind(StasisDebuff.RestrainingOrder, StatusId.RestrainingOrderDecided, TetherId.RestrainingOrder);

        void Bind(StasisDebuff debuff, ushort statusId, ushort tetherId)
        {
            var pair = Living(debuff);
            foreach (var member in pair) member.AddStatus(statusId);
            if (pair.Count == 2) tethers.Add(world.Tether(pair[0], pair[1], tetherId));
        }
    }

    private void RemoveDebuffs()
    {
        foreach (var tether in tethers) tether.Despawn();
        foreach (var member in party.ActiveMembers().ToList())
        {
            member.RemoveStatus(StatusId.AggravatedAssaultDecided);
            member.RemoveStatus(StatusId.HouseArrestDecided);
            member.RemoveStatus(StatusId.RestrainingOrderDecided);
        }
    }

    private void Plaints()
    {
        foreach (var member in Living(StasisDebuff.AggravatedAssault)) Judge(TeaActions.PlaintOfSeverityStasis, member);
        JudgePair(StasisDebuff.HouseArrest, distance => distance <= HouseArrestLength, TeaActions.HouseArrestDisobeyed);
        JudgePair(StasisDebuff.RestrainingOrder, distance => distance >= RestrainingOrderLength, TeaActions.RestrainingOrderDisobeyed);

        void Judge(EnemyAction plaint, SimCharacter member) => alexanderPrime?.CastFromHelper(plaint, member, at: member.Placement());

        void JudgePair(StasisDebuff debuff, Func<float, bool> obeyed, EnemyAction disobeyed)
        {
            var pair = Living(debuff);
            var kept = pair.Count == 2 && obeyed(ForcedMarch.Distance(pair[0], pair[1]));
            foreach (var member in pair) Judge(kept ? TeaActions.PlaintOfSuretyObeyed : disobeyed, member);
        }
    }

    // -- Time standing still ----------------------------------------------------------------

    private void StopTime()
    {
        foreach (var member in party.ActiveMembers().Where(m => m.IsAlive()).ToList())
            member.AddStatus(StatusId.TemporalDisplacement, 9f)?.HoldingOtherTimers();
        world.Map.AddEffect(0x00200010, 1);
        world.Map.AddEffect(0x00800040, 2);
        world.Map.SetWeather(Weather.BeyondTimeStopped, transition: 1f);
    }

    private void ResumeTime()
    {
        foreach (var member in party.ActiveMembers().ToList()) member.RemoveStatus(StatusId.TemporalDisplacement);
        world.Map.AddEffect(0x00020001, 1);
        world.Map.AddEffect(0x00200001, 2);
        world.Map.SetWeather(Weather.BeyondTime, transition: 1f);
    }

    private IReadOnlyList<SimCharacter> NearestTo(SimEnemy? robot, int count)
        => robot is null ? [] : party.ActiveMembers().Where(m => m.IsAlive()).OrderBy(m => ForcedMarch.Distance(m, robot)).Take(count).ToList();

    // The client plays both robots' attacks along the model's facing, so each turns to its bait first:
    // Cruise Chaser at once, by a teleport on his own spot, Brute Justice by turning round.
    private void TurnCruiseChaserTo(int bait)
    {
        if (cruiseChaser is { } robot && bait < swordBaits.Count) robot.SetRotation(robot.Placement().Face(swordBaits[bait].Position).Rotation);
    }

    private void TurnBruteJusticeTo(int bait)
    {
        if (bait < flameBaits.Count) bruteJustice?.Face(flameBaits[bait].Position);
    }

    private void AlphaSword() => cruiseChaser?.Cast(TeaActions.AlphaSwordStasis);

    private void Flarethrower() => bruteJustice?.Cast(TeaActions.FlarethrowerStasis);

    private void AlexanderPrimeReturns()
    {
        if (alexanderPrime is not { } boss) return;
        boss.SetPosition(new Placement(Vector3.Zero, 0f));
        boss.PlayActionTimeline(ActionTimelineId.WarpEnd);
        boss.SetTargetable(true);
        boss.SetVisibleInEnemyList(true);
    }
}
