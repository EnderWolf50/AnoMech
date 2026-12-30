using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.I2TemporalStasis;

public class TeaI2TemporalStasisAi : IScenarioAi<TeaI2TemporalStasisState>
{
    public virtual string Name => "NAUR";
    public virtual string Group => "NA";

    private const float RobotX = 6f;
    private const float NorthOfRobot = -1.4f;
    private const float SouthOfRobot = 1.8f;
    protected const float WallX = 18.6f;
    private const float NearCruiseChaserX = 13.75f;

    protected TeaI2TemporalStasisState state = null!;
    private SimWorld world = null!;

    public void Run(TeaI2TemporalStasisState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);
        ai.Move(0.3f, GatherSouthOfCentre);
        ai.Move(8.4f, TakeStasisSpots);
    }

    private static IAiMove GatherSouthOfCentre() => AiMove.Create(
            new Vector2(-1.5f, 1.5f), new Vector2(1.5f, 1.5f), new Vector2(-3f, 3.5f), new Vector2(3f, 3.5f),
            new Vector2(-1f, 3f), new Vector2(1f, 3f), new Vector2(-1.5f, 5f), new Vector2(1.5f, 5f))
        .NaturalOrder();

    private IAiMove TakeStasisSpots() => AiMove.Create(PerRole.All.Select(role => (Vector2?)SpotFor(role)).ToArray()).NaturalOrder();

    private Vector2 SpotFor(PartyRole role) => state.Debuffs[role] switch
    {
        StasisDebuff.None => new(-RobotX, role.IsDps() ? SouthOfRobot : NorthOfRobot),
        StasisDebuff.HouseArrest => new(RobotX, role.IsDps() ? SouthOfRobot : NorthOfRobot),
        StasisDebuff.AggravatedAssault => new(state.BruteJusticeEast ? WallX : -WallX, role.IsDps() ? 0.5f : -0.5f),
        _ => RestrainingOrderSpot(role),
    };

    protected virtual Vector2 RestrainingOrderSpot(PartyRole role)
    {
        var east = !StartsFurtherWestThanPartner(role);
        var x = east == state.BruteJusticeEast ? WallX : NearCruiseChaserX;
        return new(east ? x : -x, 0f);
    }

    private bool StartsFurtherWestThanPartner(PartyRole role)
    {
        var partner = state.With(StasisDebuff.RestrainingOrder).First(r => r != role);
        var westward = X(partner) - X(role);
        return MathF.Abs(westward) > 0.1f ? westward > 0f : !role.IsDps();
    }

    private float X(PartyRole role) => world.Party.Get(role)?.Position.X ?? 0f;
}
