using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using Actions = AnoMech.Scenarios.Dsr.DsrActions;

namespace AnoMech.Scenarios.Dsr.P6Wyrmsbreath;

// What DSR P6's two Wyrmsbreaths share: the six tethers, the glow, Swirling Blizzard around the
// middle, then each tether's breath and the tank busters the glow decides. The dragons' autos and
// the tethers' share of HP are left out.
public abstract class DsrP6WyrmsbreathScenario(bool second) : IScenario
{
    public abstract string Name { get; }
    public IPhase Phase => DsrZone.P6;
    public abstract float BgmSecondsAtStart { get; }

    public abstract IReadOnlyList<IScenarioAi> AiStrats { get; }

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP6WyrmsbreathSettingsWindow settingsWindow = new(second);

    private const float TetherTautFrom = 23f;
    private const float ElementTurnsInto = 30f;
    // UNVERIFIED: how long anyone lives with it.
    private const float TurnedElementKillsAfter = 3f;

    protected SimWorld world = null!;
    protected DsrP6WyrmsbreathState state = null!;
    protected SimEnemy? nidhogg, hraesvelgr;
    private readonly Dictionary<PartyRole, SimTether> tethers = new();

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP6WyrmsbreathState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        tethers.Clear();
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP6WyrmsbreathState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, SpawnDragons);
        world.Events.Add(5.00f, TetherBreaths);
        world.Events.Add(5.09f, CastWyrmsbreath);
        world.Events.Add(5.09f, () => hraesvelgr?.CastFromHelper(Actions.SwirlingBlizzard, at: new Placement(Vector3.Zero, 0f)));
        world.Events.Add(12.18f, BreatheOnTethers);
        world.Events.Add(12.18f, BreatheOnTanks);
        RunAfterBreaths();
    }

    protected abstract void RunAfterBreaths();

    public void Tick(float delta, float elapsed)
    {
        ShowWhichTethersAreShort();
        BurnWhoeverMovesWithPyretic();
    }

    public virtual void OnActionResolved(ActionResolved resolved) { }

    public void OnStatusLost(StatusLost lost) => TurnElement(lost);

    private void SpawnDragons()
    {
        nidhogg = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.NidhoggP6,
            NameId: BNpcNameId.Nidhogg,
            Level: Level,
            Targetable: true,
            Placement: new Placement(new Vector3(-22f, 0f, 0f), MathF.PI / 2f),
            InitialModeAttributeFlags: 0x10,
            LayoutId: LayoutId.NidhoggP6));
        hraesvelgr = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.HraesvelgrP6,
            NameId: BNpcNameId.Hraesvelgr,
            Level: Level,
            Targetable: true,
            Placement: new Placement(new Vector3(22f, 0f, 0f), -MathF.PI / 2f),
            LayoutId: LayoutId.HraesvelgrP6));
    }

    private SimEnemy? DragonOf(PartyRole role) => state.Lines[role] == BreathLine.Fire ? nidhogg : hraesvelgr;

    private void TetherBreaths()
    {
        foreach (var role in state.Lines.Keys)
            tethers[role] = world.Tether(world.Party.Get(role), DragonOf(role), TetherIdOf(role));
    }

    private ushort TetherIdOf(PartyRole role)
    {
        if (world.Party.Get(role) is { } member && DragonOf(role) is { } dragon && Vector3.Distance(member.Position, dragon.Position) < TetherTautFrom)
            return TetherId.ShortBreath;
        return state.Lines[role] == BreathLine.Fire ? TetherId.FlameBreath : TetherId.IceBreath;
    }

    private void ShowWhichTethersAreShort()
    {
        foreach (var (role, tether) in tethers.ToList())
        {
            if (!tether.IsActive || tether.TetherId == TetherIdOf(role)) continue;
            tether.Despawn();
            tethers[role] = world.Tether(world.Party.Get(role), DragonOf(role), TetherIdOf(role));
        }
    }

    private void CastWyrmsbreath()
    {
        nidhogg?.Cast(state.NidhoggGlows ? ActionId.DreadWyrmsbreathGlowing : ActionId.DreadWyrmsbreath, animationLock: 3.1f);
        hraesvelgr?.Cast(state.HraesvelgrGlows ? ActionId.GreatWyrmsbreathGlowing : ActionId.GreatWyrmsbreath, animationLock: 3.1f);
    }

    private void BreatheOnTethers()
    {
        foreach (var tether in tethers.Values) tether.Despawn();
        tethers.Clear();
        foreach (var line in new[] { BreathLine.Fire, BreathLine.Ice })
            foreach (var role in state.Lines.Keys.Where(r => state.Lines[r] == line))
                if (world.Party.Get(role) is { } member && member.IsAlive() && DragonOf(role) is { } dragon)
                    dragon.CastFromHelper(line == BreathLine.Fire ? Actions.FlameBreath : Actions.IceBreath, member, at: dragon.Placement());
    }

    private void BreatheOnTanks()
    {
        BreatheOnTank(nidhogg, PartyRole.MainTank, state.NidhoggGlows, Actions.DarkBreath, Actions.DarkOrb);
        BreatheOnTank(hraesvelgr, PartyRole.OffTank, state.HraesvelgrGlows, Actions.HolyBreath, Actions.HolyOrb);
    }

    private void BreatheOnTank(SimEnemy? dragon, PartyRole tank, bool glows, EnemyAction breath, EnemyAction orb)
    {
        if (glows && state.Glowing != GlowingDragons.Both)
            dragon?.CastFromHelper(breath, at: dragon.Placement());
        else if (world.Party.Get(tank) is { } target && target.IsAlive())
            dragon?.CastFromHelper(glows ? orb : Actions.StaggeringBreath, target);
    }

    // Nothing cancelled it: Boiling turns into Pyretic and Freezing into Deep Freeze.
    private void TurnElement(StatusLost lost)
    {
        if (lost.Reason != StatusLossReason.Expired) return;
        ushort? turned = lost.StatusId switch
        {
            StatusId.Boiling => StatusId.Pyretic,
            StatusId.Freezing => StatusId.DeepFreeze,
            _ => null,
        };
        if (turned is not { } id) return;
        lost.Holder.AddStatus(id, ElementTurnsInto);
        world.Events.Add(TurnedElementKillsAfter, () =>
        {
            if (lost.Holder.IsAlive() && lost.Holder.HasStatus(id))
                lost.Holder.DieOfStatus(id, Loc.T("the other dragon's element never cancelled it"));
        });
    }

    // UNVERIFIED: lethal at once; retail burns away HP for every step or action.
    private void BurnWhoeverMovesWithPyretic()
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive() && m.HasStatus(StatusId.Pyretic) && IsMoving(m)).ToList())
            member.DieOfStatus(StatusId.Pyretic, Loc.T("moved or acted while it burned"));
    }

    private static bool IsMoving(SimCharacter member) => member is SimPlayer player ? player.IsMoving : member.IsJumping || member.MoveDestination is not null;
}
