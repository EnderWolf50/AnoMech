using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.P2BjCc;

public abstract class TeaP2BjCcBaseAi : IScenarioAi<TeaP2BjCcState>
{
    public abstract string Name { get; }
    public abstract string? Group { get; }

    private const float WallRadius = 18f;
    private const float ClearOfChakrams = 5f;
    private const float WallGap = 3f;

    protected static readonly Vector2 MainTankPullsPastTheCentre = new(4.8f, -0.3f);
    protected static readonly Vector2 OffTankPullsPastTheCentre = new(-5.7f, 0.1f);

    protected TeaP2BjCcState state = null!;
    protected SimWorld world = null!;
    private protected NisiWalk walk = null!;

    public void Run(TeaP2BjCcState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        walk = new NisiWalk(world);
        Plan();
    }

    public void Tick(TeaP2BjCcState stateParam, SimWorld worldParam, float delta) => walk.Tick();

    protected abstract void Plan();

    protected bool Has(PartyRole role, ushort statusId) => world.Party.Get(role)?.HasStatus(statusId) == true;

    protected PartyRole? HolderOf(ushort statusId) => PerRole.All.Where(r => Has(r, statusId)).Cast<PartyRole?>().FirstOrDefault();

    protected NisiLetter? NisiOf(PartyRole role) => world.Party.Get(role) is { } member ? TeaP2BjCcScenario.NisiOf(member) : null;

    protected bool HoldsOwnJudgment(PartyRole role) => NisiOf(role) == state.Judgment[role];

    protected PartyRole JudgmentPartner(PartyRole role) => state.Judgment.First(j => j.Key != role && j.Value == state.Judgment[role]).Key;

    protected PartyRole? SupportOfTheThirdPass(PartyRole dps)
        => (NisiOf(dps) is { } held
            ? TeaP2BjCcState.Supports.Where(s => state.Judgment[s] == held)
            : TeaP2BjCcState.Supports.Where(s => NisiOf(s) == state.Judgment[dps])).Cast<PartyRole?>().FirstOrDefault();

    protected static Vector2 Flat(Vector3 at) => new(at.X, at.Z);

    protected static Vector2 OnCompass(float degrees, float radius) => Flat(Geometry.OnCompass(degrees, radius));

    protected Dictionary<PartyRole, Vector2> WallSpots(float[] bearings)
    {
        var spots = new Dictionary<PartyRole, Vector2>();
        foreach (var role in PerRole.All)
        {
            var offsets = Enumerable.Range(0, 91).Select(k => (k + 1) / 2 * (k % 2 == 0 ? 2f : -2f));
            spots[role] = offsets.Select(offset => OnCompass(bearings[(int)role] + offset, WallRadius))
                .First(spot => state.Objects.Chakrams.TrueForAll(c => DistanceFromPath(c, spot) >= ClearOfChakrams) && spots.Values.All(s => Vector2.Distance(s, spot) >= WallGap));
        }
        return spots;
    }

    private static float DistanceFromPath(SimEnemy chakram, Vector2 spot)
    {
        var offset = spot - Flat(chakram.Position);
        return MathF.Abs(offset.X * MathF.Cos(chakram.Rotation) - offset.Y * MathF.Sin(chakram.Rotation));
    }

    protected static PartyRole[] Dps => TeaP2BjCcState.Dps;

    protected static PartyRole OtherHealer(PartyRole healer) => healer == RegenHealer ? ShieldHealer : RegenHealer;
}
