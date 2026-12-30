using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.P1UtopianSky.FruP1UtopianSkyState;

namespace AnoMech.Scenarios.Fru.P1UtopianSky;

public sealed class FruP1UtopianSkyTwAi : IScenarioAi<FruP1UtopianSkyState>
{
    public string Name => "OT and R2 swap clock spots";
    public string Group => "TW";

    private const float EdgeRadius = 19f;
    private const float SteppedInRadius = 8f;
    private const float StackRadius = 15.3f;
    private const float FrontHealerRadius = 12.8f;
    private const float SpreadDegrees = 17f;

    public void Run(FruP1UtopianSkyState state, SimWorld world)
    {
        var ai = new AiManager(world);
        ai.Move(CastAt, () => ByRole(ClockSpotForBurnMark), arrivalTime: ImagesAppearAt);
        ai.Move(HandsRaisedAt + 1.2f, () => ByRole(role => state.HandRaised(ClockImage(role)) ? SteppedIn(role) : null));
        ai.Move(HandsRaisedAt + 2.2f, () => ByRole(role => state.HandRaised(Opposite(ClockImage(role))) ? SteppedIn(role) : null));
        ai.Move(ImagesLeaveAt + 1f, () => ByRole(role => SafeLaneSpot(state, role)), jitter: 0.1f, arrivalTime: LinesAt - 0.5f);
    }

    private static int ClockImage(PartyRole role) => role switch
    {
        PartyRole.MainTank => 0,
        PartyRole.OffTank => 1,
        PartyRole.ShieldHealer => 2,
        PartyRole.MeleeDpsB => 3,
        PartyRole.CasterDps => 4,
        PartyRole.MeleeDpsA => 5,
        PartyRole.RegenHealer => 6,
        _ => 7,
    };

    private static Vector3? ClockSpotForBurnMark(PartyRole role) => role switch
    {
        PartyRole.MainTank => At(4f, EdgeRadius),
        PartyRole.OffTank => At(41f, EdgeRadius),
        PartyRole.ShieldHealer => At(98f, EdgeRadius),
        PartyRole.PhysRangedDps => At(302f, EdgeRadius),
        _ => At(ClockImage(role) * 45f, EdgeRadius),
    };

    private static Vector3? SteppedIn(PartyRole role) => At(ClockImage(role) * 45f, SteppedInRadius);

    private static bool InMainTankGroup(PartyRole role)
        => role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;

    private static bool IsMainTankGroupEnd(int image) => image is 0 or >= 5;

    private static Vector3? SafeLaneSpot(FruP1UtopianSkyState state, PartyRole role)
    {
        var end = InMainTankGroup(role) == IsMainTankGroupEnd(state.SafeLane) ? state.SafeLane : Opposite(state.SafeLane);
        var degrees = end * 45f;
        if (state.Fire) return At(degrees, StackRadius);
        return role switch
        {
            PartyRole.MainTank or PartyRole.OffTank => At(degrees, EdgeRadius),
            PartyRole.RegenHealer or PartyRole.ShieldHealer => At(degrees, FrontHealerRadius),
            PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => At(degrees + SpreadDegrees, EdgeRadius),
            _ => At(degrees - SpreadDegrees, EdgeRadius),
        };
    }

    private static Vector3 At(float degreesFromNorth, float radius)
        => new Direction(degreesFromNorth * MathF.PI / 180f).Apply(new Vector3(0f, 0f, -radius));

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>()
                .Select(role => at(role) is { } spot ? new Vector2(spot.X, spot.Z) : (Vector2?)null).ToArray())
            .NaturalOrder();
}
