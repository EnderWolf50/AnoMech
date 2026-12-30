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
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P3HelloWorld;

public sealed class TopP3HelloWorldScenario : IScenario
{
    private static readonly float[] AutoAttackAt =
    [
        11.07f, 14.10f, 17.13f, 20.16f, 32.22f, 35.26f, 38.28f, 41.31f, 53.38f, 56.41f,
        59.43f, 62.46f, 74.53f, 77.56f, 80.59f, 83.62f, 98.73f, 101.76f, 104.78f, 107.81f,
    ];

    // UNVERIFIED: how far Final Omega reaches its tank, its 12.5y hitbox included.
    private const float AutoAttackReach = 15.5f;

    private static readonly float[] TowersCastAt = [22.16f, 43.21f, 64.26f, 85.30f];
    private const float TowerCastSeconds = 9.7f;
    private const float RotSeconds = 27f;

    // A rot's burst, a tower debuff's wipe and a tether's hits land this long after the status that
    // sets them off drops.
    private const float ExpiryHitDelay = 0.09f;

    // The server first measures a new tether this long after it goes live.
    private const float TetherFirstCheck = 0.13f;

    public string Name => "Hello World";
    public IPhase Phase => TopZone.P3;
    public float BgmSecondsAtStart => 19.81f; // UNVERIFIED
    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP3HelloWorldAi(), new TopP3HelloWorldTwAi()];
    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;

    private readonly TopP3HelloWorldSettingsWindow settingsWindow = new();
    private SimWorld world = null!;
    private SimParty party = null!;
    private TopP3HelloWorldState state = null!;
    private SimEnemy? omega;
    private readonly List<SimTether> prepTethers = [];
    private int resolvedPatch;
    private bool failed;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = worldParam.Party;
        state = new TopP3HelloWorldState(world.Rng, party, settingsWindow.Overrides);
        omega = null;
        prepTethers.Clear();
        resolvedPatch = -1;
        failed = false;
        DiagnosticLog.Info($"[TopP3HelloWorld] Roll: {string.Join(" ", state.Pairs.List)}, {state.DefamationColor} defamations, {string.Join(" ", state.Towers)}.");
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP3HelloWorldState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.10f, SpawnOmega);
        foreach (var time in AutoAttackAt)
            world.Events.Add(time, AutoAttack);
        world.Events.Add(2.91f, () => omega?.BattleTalk(BattleTalkId.HelloWorld, 6000));
        world.Events.Add(3.00f, () => omega?.Cast(Actions.HelloWorld));
        world.Events.Add(7.96f, ApplyCodeSmells);
        world.Events.Add(8.01f, () => world.Map.SetWeather(176, 1f));
        world.Events.Add(8.01f, ApplyTetherCodeSmells);
        world.Events.Add(11.00f, ActivateBugs);
        world.Events.Add(11.00f, () => ShowPrepTethers(0));

        world.Events.Add(TowersCastAt[0], () => CastPatch(0));
        world.Events.Add(30.99f, ActivateTethers);
        world.Events.Add(31.97f, () => ShowPrepTethers(1));
        world.Events.Add(32.12f, () => ResolvePatch(0));

        world.Events.Add(TowersCastAt[1], () => CastPatch(1));
        world.Events.Add(52.00f, ActivateTethers);
        world.Events.Add(52.98f, () => ShowPrepTethers(2));
        world.Events.Add(53.19f, () => ResolvePatch(1));

        world.Events.Add(TowersCastAt[2], () => CastPatch(2));
        world.Events.Add(73.00f, ActivateTethers);
        world.Events.Add(73.98f, () => ShowPrepTethers(3));
        world.Events.Add(74.26f, () => ResolvePatch(2));

        world.Events.Add(TowersCastAt[3], () => CastPatch(3));
        world.Events.Add(93.99f, ActivateTethers);
        world.Events.Add(95.34f, () => ResolvePatch(3));

        world.Events.Add(108.45f, () => omega?.Cast(Actions.CriticalError));
        world.Events.Add(116.43f, () => world.Map.SetWeather(79, 1f));
    }

    public void Tick(float delta, float elapsed) => SpreadRots();

    public void OnActionResolved(ActionResolved resolved)
    {
        foreach (var color in RotColor.Both)
            Towers.ResolveTower(world, resolved, color.Tower.ActionId, color.TowerUnsoaked, minSoakers: 1);
    }

    public void OnStatusLost(StatusLost lost)
    {
        if (lost.Reason != StatusLossReason.Expired) return;
        switch (lost.StatusId)
        {
            case StatusId.HWStack:
                lost.Holder.AddStatus(StatusId.HWImmuneStack);
                break;
            case StatusId.HWDefamation:
                lost.Holder.AddStatus(StatusId.HWImmuneDefamation);
                break;
        }
        foreach (var color in RotColor.Both)
        {
            if (lost.StatusId == color.RotStatusId) RotRanOut(lost.Holder, color);
            else if (lost.StatusId == color.TowerStatusId) CastAfterExpiry(color.TowerExpired, lost.Holder);
        }
    }

    public void OnTetherEnded(TetherEnded ended)
    {
        if (ended.Tether.TetherId is not (TetherId.HWLocal or TetherId.HWRemote) || ended.Reason == TetherEndReason.EndDied) return;
        var hit = ended.Reason == TetherEndReason.Stretched ? Actions.HwTetherBreak : Actions.HwTetherFail;
        CastAfterExpiry(hit, ended.Tether.A);
        CastAfterExpiry(hit, ended.Tether.B);
    }

    private void SpawnOmega()
    {
        omega = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OmegaFinal,
            NameId: BNpcNameId.OmegaFinal,
            Level: Level,
            Targetable: true,
            LayoutId: BNpcLayoutId.OmegaFinal,
            Placement: new Placement(Vector3.Zero, MathF.PI)));
        omega?.SetTarget(party.Get(PartyRole.MainTank), follow: false);
        omega?.KeepFacing(party.Get(PartyRole.MainTank));
    }

    private void AutoAttack()
    {
        if (omega is not { AnimationLock: false } || party.Get(PartyRole.MainTank) is not { } tank || !tank.IsAlive()
            || Vector3.Distance(omega.Position, tank.Position) > AutoAttackReach) return;
        omega.Cast(Actions.AutoAttackP3, tank, animationVariation: (byte)world.Rng.NextInt(3));
    }

    private IEnumerable<SimCharacter> Members(HelloWorldRole role, int patch)
        => state.WithRole(role, patch).Select(party.Get).OfType<SimCharacter>().Where(member => member.IsAlive());

    private HelloWorldRole RoleOf(SimCharacter member, int patch) => state.RoleIn(((ISimPartyMember)member).Role, patch);

    private static string Label(SimCharacter member) => SettingsGrid.RoleLabel(((ISimPartyMember)member).Role);

    // What goes wrong with the loop here kills only a patch or two later; the run stops on it instead.
    private void Fail(string reason)
    {
        if (failed) return;
        failed = true;
        world.Fail(reason, freeze: true);
    }

    private void ApplyCodeSmells()
    {
        party.ForEachActive(member => member.AddStatus(StatusId.HWNeedStack, 69f));
        foreach (var member in Members(HelloWorldRole.Local, 0))
            member.AddStatus(StatusId.HWNeedDefamation, 27f);
        foreach (var member in Members(HelloWorldRole.Defamation, 0))
        {
            member.AddStatus(StatusId.HWPrepDefamation, 3f);
            member.AddStatus(state.DefamationColor.PrepStatusId, 3f);
        }
        foreach (var member in Members(HelloWorldRole.Stack, 0))
        {
            member.AddStatus(StatusId.HWPrepStack, 3f);
            member.AddStatus(state.StackColor.PrepStatusId, 3f);
        }
    }

    // A tether's code smell counts down to the patch whose tether it becomes.
    private void ApplyTetherCodeSmells()
    {
        for (var patch = 0; patch < 4; patch++)
        {
            foreach (var member in Members(HelloWorldRole.Local, patch))
                member.AddStatus(StatusId.HWPrepLocalTether, 23f + 21f * patch);
            foreach (var member in Members(HelloWorldRole.Remote, patch))
                member.AddStatus(StatusId.HWPrepRemoteTether, 23f + 21f * patch);
        }
    }

    private void ActivateBugs()
    {
        foreach (var member in Members(HelloWorldRole.Defamation, 0))
        {
            member.AddStatus(StatusId.HWDefamation, 21f);
            member.AddStatus(state.DefamationColor.RotStatusId, RotSeconds);
        }
        foreach (var member in Members(HelloWorldRole.Stack, 0))
        {
            member.AddStatus(StatusId.HWStack, 21f);
            member.AddStatus(state.StackColor.RotStatusId, RotSeconds);
        }
    }

    private void ShowPrepTethers(int patch)
    {
        PrepTether(HelloWorldRole.Local, patch, TetherId.HWPrepLocal);
        PrepTether(HelloWorldRole.Remote, patch, TetherId.HWPrepRemote);
    }

    private void PrepTether(HelloWorldRole role, int patch, ushort tetherId)
    {
        var pair = Members(role, patch).ToArray();
        if (pair.Length == 2) prepTethers.Add(world.Tether(pair[0], pair[1], tetherId));
    }

    private void ActivateTethers()
    {
        var measuredFrom = world.Events.Elapsed + TetherFirstCheck;
        foreach (var prep in prepTethers)
        {
            var (a, b) = (prep.A, prep.B);
            prep.Despawn();
            if (prep.TetherId == TetherId.HWPrepLocal)
                world.Tether(a, b, TetherId.HWLocal, 10f, StatusId.HWLocalTether)
                     .BreaksWhen(t => world.Events.Elapsed >= measuredFrom && t.StretchLt(Geometry.HwTetherBreakDistance));
            else
                world.Tether(a, b, TetherId.HWRemote, 10f, StatusId.HWRemoteTether)
                     .BreaksWhen(t => world.Events.Elapsed >= measuredFrom && t.StretchGt(Geometry.HwTetherBreakDistance));
        }
        prepTethers.Clear();
    }

    private void CastPatch(int patch)
    {
        omega?.Cast(ActionId.LatentDefect, animationLock: 4.1f);
        var towers = state.Towers[patch];
        for (var i = 0; i < 4; i++)
            omega?.CastFromHelper(towers.ColorOf(i).Tower, at: new Placement(towers.Position(i), 0f).Face(Vector3.Zero));
    }

    // Each stack is shared with one blue tether and each defamation taken by one red and green one;
    // in the last patch the debuggers turn every bug away. A hit from two bugs kills on its own.
    private void ResolvePatch(int patch)
    {
        resolvedPatch = patch;
        var stacked = ResolveBugs(Actions.CriticalSynchronizationBug, HelloWorldRole.Stack, StatusId.HWStack, StatusId.HWImmuneStack);
        var defamed = ResolveBugs(Actions.CriticalOverflowBug, HelloWorldRole.Defamation, StatusId.HWDefamation, StatusId.HWImmuneDefamation);
        if (patch == 3) return;
        if (Members(HelloWorldRole.Remote, patch).Except(stacked).FirstOrDefault() is { } unstacked)
            Fail(Loc.F("{0} missed the stack", Label(unstacked)));
        if (Members(HelloWorldRole.Local, patch).Except(defamed).FirstOrDefault() is { } missed)
            Fail(Loc.F("{0} missed the defamation", Label(missed)));
    }

    // Whoever a bug reaches takes it on, unless that bug's debugger turns it away and is spent.
    private List<SimCharacter> ResolveBugs(EnemyAction bug, HelloWorldRole holderRole, ushort bugStatusId, ushort debuggerStatusId)
    {
        var reached = new List<SimCharacter>();
        foreach (var holder in Members(holderRole, resolvedPatch))
        {
            reached.AddRange(party.Find.InsideActionAoe(bug.ActionId, holder.Placement()).Where(hit => hit.IsAlive() && hit != holder));
            omega?.CastFromHelper(bug, holder, at: holder.Placement());
        }
        foreach (var hit in reached)
        {
            if (hit.HasStatus(debuggerStatusId)) hit.RemoveStatus(debuggerStatusId);
            else hit.AddStatus(bugStatusId, 21f);
        }
        return reached;
    }

    // Anyone who touches a rot catches their own copy, unless that colour's debugger or a copy of
    // it is already on them.
    private void SpreadRots()
    {
        foreach (var color in RotColor.Both)
            foreach (var holder in party.ActiveMembers().Where(member => member.HasStatus(color.RotStatusId)).ToList())
                foreach (var other in party.Find.InsideCircle(holder.Position, Geometry.HwRotPassRadius))
                {
                    if (!other.IsAlive() || other.HasStatus(color.RotStatusId) || other.HasStatus(color.DebuggerStatusId)) continue;
                    if (!Takes(other, color, resolvedPatch) && !Takes(other, color, resolvedPatch + 1))
                        Fail(Loc.F("{0}'s rot passed to {1}", Label(holder), Label(other)));
                    else if (!LastsToItsTower(other, color))
                        Fail(Loc.F("{0} took a rot too early: it runs out before the next towers", Label(other)));
                    other.AddStatus(color.RotStatusId, RotSeconds);
                }
    }

    private bool Takes(SimCharacter member, RotColor color, int patch)
        => patch is >= 0 and < 3 && RoleOf(member, patch) == TakerOf(color);

    // A rot taken before its patch resolves counts as long as it is still there for the taker's own
    // tower, in the patch after.
    private bool LastsToItsTower(SimCharacter taker, RotColor color)
        => Takes(taker, color, resolvedPatch) || world.Events.Elapsed + RotSeconds > TowersCastAt[resolvedPatch + 2] + TowerCastSeconds;

    private HelloWorldRole TakerOf(RotColor color) => color == state.DefamationColor ? HelloWorldRole.Local : HelloWorldRole.Remote;

    // The holder's debugger comes on as the rot runs out, and the burst follows; by then both tether
    // players meant to take that colour must have it.
    private void RotRanOut(SimCharacter holder, RotColor color)
    {
        holder.AddStatus(color.DebuggerStatusId);
        CastAfterExpiry(color.Burst, holder, holder);
        if (resolvedPatch is < 0 or >= 3) return;
        var holderRole = color == state.DefamationColor ? HelloWorldRole.Defamation : HelloWorldRole.Stack;
        if (RoleOf(holder, resolvedPatch) != holderRole) return;
        if (Members(TakerOf(color), resolvedPatch).FirstOrDefault(member => !member.HasStatus(color.RotStatusId)) is { } without)
            Fail(Loc.F("{0} never took a rot", Label(without)));
    }

    private void CastAfterExpiry(EnemyAction action, SimCharacter? from, SimCharacter? target = null)
        => world.Events.Add(ExpiryHitDelay, () =>
        {
            if (from is not null && from.IsAlive()) omega?.CastFromHelper(action, target, at: from.Placement());
        });
}
