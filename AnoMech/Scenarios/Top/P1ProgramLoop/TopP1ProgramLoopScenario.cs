using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P1ProgramLoop;

public sealed class TopP1ProgramLoopScenario : IScenario
{
    public string Name => "Program Loop";
    public IPhase Phase => TopZone.P1;

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly TopP1ProgramLoopSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats { get; } =
        [new TopP1ProgramLoopAi(), new TopP1ProgramLoopAi(automarkers: true), new TopP1ProgramLoopTwAi()];

    private const float LoopersOut = 15.05f;
    private const float MemoryLossWalkSpeed = AiManager.RunSpeed;

    private static readonly ushort[] InLineStatuses = [StatusId.FirstInLine, StatusId.SecondInLine, StatusId.ThirdInLine, StatusId.FourthInLine];

    private readonly List<SimTether> tethers = [];
    private TopP1ProgramLoopState state = null!;
    private SimWorld world = null!;
    private SimEnemy? beetle;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new TopP1ProgramLoopState(world.Rng, world.Party, settingsWindow.Overrides);
        tethers.Clear();
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP1ProgramLoopState>)AiStrats[idx]).Run(state, world);

        RunBeetle();
        RunDebuffs();
        RunTower(0, 18.63f, 28.47f);
        RunTower(1, 27.66f, 37.47f);
        RunTower(2, 36.68f, 46.48f);
        RunTower(3, 45.67f, 55.48f);
        RunTethers();
    }

    public void OnTetherEnded(TetherEnded ended) => PassOnFromTheDead(ended);
    public void OnStatusLost(StatusLost lost) => LoseMemoryWithLooper(lost);

    private void RunBeetle()
    {
        world.Events.Add(0.1f, () => beetle = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.OmegaBeetle, NameId: BNpcNameId.OmegaBeetle, Level: Level, Targetable: true, Placement: new Placement(new Vector3(0f, 0f, -10f), 0f))));
        world.Events.Add(0.1f, () => beetle?.SetTarget(world.Party.Get(PartyRole.MainTank), follow: false));
        world.Events.Add(0.2f, () => beetle?.BattleTalk(BattleTalkId.InitiatingDirectAnalysis, 6000));
        world.Events.Add(0.42f, () => beetle?.MoveTo(new Vector3(0.02f, 0f, 0.27f), 4.2f));
        world.Events.Add(3.2f, () => beetle?.KeepFacing(world.Party.Get(PartyRole.MainTank)));
        world.Events.Add(10.32f, () => beetle?.Cast(ActionId.ProgramLoopP1, animationLock: 2.1f));
        world.Events.Add(16.34f, () => world.Map.AddEffect(0x00020001, 0x09));
        world.Events.Add(20.44f, () => beetle?.Cast(ActionId.BlasterP1, animationLock: 0.25f));
        world.Events.Add(28.55f, () => beetle?.Cast(ActionId.BlasterP1Repeat, animationLock: 9f));
        world.Events.Add(37.51f, () => beetle?.Cast(ActionId.BlasterP1Repeat, animationLock: 9f));
        world.Events.Add(46.48f, () => beetle?.Cast(ActionId.BlasterP1Repeat, animationLock: 9f));
        world.Events.Add(55.44f, () => beetle?.Cast(ActionId.BlasterP1Last, animationLock: 3.1f));
    }

    private void RunDebuffs()
    {
        for (var i = 1; i <= 4; i++)
        {
            var number = i;
            var looper = 7f + 9f * number;
            world.Events.Add(LoopersOut, () =>
            {
                foreach (var member in state.WithNumber(number).Select(world.Party.Get))
                {
                    member?.AddStatus(InLineStatuses[number - 1]);
                    member?.AddStatus(StatusId.Looper, looper);
                }
            });
            world.Events.Add(LoopersOut + looper + 0.3f, () => WalkTheLost(number));
        }
    }

    private void RunTower(int set, float spawnAt, float resolveAt)
    {
        var towers = state.Towers[set];
        foreach (var cardinal in towers.Cardinals)
        {
            var placement = new Placement(towers.Position(cardinal), 0f);
            var config = new EventObjectSpawnConfig { EObjId = EObjId.TowerSolo, Placement = placement, LayoutId = towers.LayoutId(cardinal), EventId = EObjId.TowerEventId, TargetableStatus = 5 };
            SimTower? tower = null;
            SimEventObject? timer = null;
            world.Events.Add(spawnAt, () =>
            {
                tower = world.SpawnTower(config, [0x8, 0x10], EObjId.TowerStateUnk, Geometry.TowerRadius, counts: member => member.HasStatus(StatusId.Looper));
                timer = world.SpawnEventObject(config with { EObjId = EObjId.TowerTimer, TimelineState = 2 });
            });
            world.Events.Add(resolveAt, () =>
            {
                beetle?.CastFromHelper(tower is { Occupants: > 0 } ? Actions.StorageViolationP1 : Actions.StorageViolationObliterationP1, at: placement);
                tower?.Despawn();
                timer?.Despawn();
            });
        }
    }

    private void RunTethers()
    {
        world.Events.Add(20.36f, () =>
        {
            foreach (var role in state.FirstTetherHolders) TetherTo(world.Party.Get(role));
        });
        world.Events.Add(28.56f, FireBlasters);
        world.Events.Add(37.52f, FireBlasters);
        world.Events.Add(46.49f, FireBlasters);
        world.Events.Add(55.44f, FireBlasters);
        world.Events.Add(55.45f, () => tethers.ForEach(tether => tether.Despawn()));
    }

    private void TetherTo(SimCharacter? holder) => tethers.Add(world.Tether(End.Passable(holder), beetle, TetherId.PassableTether));

    private void FireBlasters()
    {
        foreach (var tether in tethers.Where(tether => tether.IsActive))
            beetle?.CastFromHelper(Actions.BlasterP1, tether.A);
    }

    // UNVERIFIED: that a dead holder's tether goes to a random player who has none.
    private void PassOnFromTheDead(TetherEnded ended)
    {
        if (ended.Reason != TetherEndReason.EndDied || !tethers.Remove(ended.Tether)) return;
        var free = world.Party.ActiveMembers().Where(member => member.IsAlive() && !member.HasTetherInSlot0(TetherId.PassableTether)).ToList();
        if (free.Count > 0) TetherTo(world.Rng.NextObj([.. free]));
    }

    private void LoseMemoryWithLooper(StatusLost lost)
    {
        if (lost is not { StatusId: StatusId.Looper, Reason: StatusLossReason.Expired }) return;
        foreach (var inLine in InLineStatuses) lost.Holder.RemoveStatus(inLine);
        lost.Holder.AddStatus(StatusId.MemoryLoss, 15f);
        // Keeps the run going until the walk has ended.
        world.Events.Add(15f, () => lost.Holder.RemoveStatus(StatusId.MemoryLoss));
    }

    // Straight ahead, into the wall.
    private void WalkTheLost(int number)
    {
        foreach (var member in state.WithNumber(number).Select(world.Party.Get))
            if (member?.HasStatus(StatusId.MemoryLoss) == true)
                member.ForceWalk(member.Placement().MoveForward(2f * Geometry.ArenaRadius).Position, MemoryLossWalkSpeed);
    }
}
