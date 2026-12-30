using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P2MirrorMirror.FruP2MirrorMirrorState;

namespace AnoMech.Scenarios.Fru.P2MirrorMirror;

public sealed class FruP2MirrorMirrorTwAi : IScenarioAi<FruP2MirrorMirrorState>
{
    public string Name => "JP · Mana";
    public string Group => "TW";

    private const float Reaction = 1.5f;
    private const float PullRadius = 14f;
    private const float ExpectedUsurperRadius = 8f;
    private const float BaitDistance = 3.1f;

    private FruP2MirrorMirrorState state = null!;
    private SimWorld world = null!;
    private Direction awayFromWhite = null!;

    public void Run(FruP2MirrorMirrorState runState, SimWorld runWorld)
    {
        state = runState;
        world = runWorld;
        awayFromWhite = Direction.All[state.WhiteMirror].Flip();
        var ai = new AiManager(world);

        ai.Move(0.5f, () => ByRole(WaitingSpot), arrivalTime: CastAt);
        ai.Move(MirrorsShowAt + Reaction, () => ByRole(role => role == PartyRole.MainTank
            ? awayFromWhite.Apply(new Vector3(0f, 0f, -PullRadius))
            : FirstBaitSpot(role, awayFromWhite.Apply(new Vector3(0f, 0f, -ExpectedUsurperRadius)))));
        ai.Move(KickCastAt + 0.3f, () => ByRole(role => FirstBaitSpot(role, UsurperPosition())));
        ai.Move(UsurperConesAt + 0.3f, () => ByRole(RedBaitSpot));
        ai.Move(RedConesAt + 0.2f, () => ByRole(role => state.Pairs ? PairSpot(role) : SpreadSpot(role)));
    }

    private Vector3 UsurperPosition()
        => world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.UsurperP2)?.Position ?? Vector3.Zero;

    private static bool IsMeleeGroup(PartyRole role)
        => role is PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;

    private static bool IsOnTheRim(PartyRole role) => !role.IsDps();

    private static float SideFacingOut(PartyRole role)
        => role is PartyRole.MainTank or PartyRole.MeleeDpsA or PartyRole.ShieldHealer or PartyRole.CasterDps ? -1f : 1f;

    private static Vector3? WaitingSpot(PartyRole role)
        => IsMeleeGroup(role) ? new(SideFacingOut(role) * 2f, 0f, IsOnTheRim(role) ? -5f : 5f)
                              : new(SideFacingOut(role) * 3f, 0f, IsOnTheRim(role) ? 7f : 9f);

    private Vector3? FirstBaitSpot(PartyRole role, Vector3 usurper)
    {
        if (!IsMeleeGroup(role)) return MirrorSpot(state.WhiteMirror, SideFacingOut(role) * (IsOnTheRim(role) ? 75f : 35f));
        var angle = float.DegreesToRadians(SideFacingOut(role) * (IsOnTheRim(role) ? 80f : 30f));
        return usurper + awayFromWhite.Apply(new Vector3(MathF.Sin(angle), 0f, -MathF.Cos(angle)) * BaitDistance);
    }

    private Vector3? RedBaitSpot(PartyRole role)
    {
        var mine = RedOf(role);
        var towardsOtherRed = mine == state.RedMirrors[0] ? 1f : -1f;
        var side = SideFacingOut(role);
        var angle = IsOnTheRim(role) ? 75f : side == towardsOtherRed ? 7f : 36f;
        return MirrorSpot(mine, side * angle);
    }

    private int RedOf(PartyRole role)
    {
        var usurperSide = (state.WhiteMirror + Spots / 2) % Spots;
        var meleeRed = state.RedMirrors.OrderBy(red => StepsBetween(usurperSide, red)).ThenBy(red => ClockwiseSteps(usurperSide, red)).First();
        return IsMeleeGroup(role) ? meleeRed : state.RedMirrors.Single(red => red != meleeRed);
    }

    private static int ClockwiseSteps(int from, int to) => (to - from + Spots) % Spots;

    private static int StepsBetween(int from, int to) => Math.Min(ClockwiseSteps(from, to), ClockwiseSteps(to, from));

    private static bool BanishesAtTheRim(PartyRole role)
        => role is PartyRole.MainTank or PartyRole.OffTank or PartyRole.PhysRangedDps or PartyRole.CasterDps;

    private Vector3? PairSpot(PartyRole role) => InFrontOfMirror(RedOf(role), SideFacingOut(role) * 3.5f, IsMeleeGroup(role) ? 4f : 8f);

    private Vector3? SpreadSpot(PartyRole role)
        => BanishesAtTheRim(role) ? InFrontOfMirror(RedOf(role), SideFacingOut(role) * 5.5f, 2.2f)
                            : InFrontOfMirror(RedOf(role), SideFacingOut(role) * 3.3f, 8f);

    private static Vector3 MirrorSpot(int mirror, float degreesFromInward)
    {
        var angle = float.DegreesToRadians(degreesFromInward);
        return InFrontOfMirror(mirror, MathF.Sin(angle) * BaitDistance, MathF.Cos(angle) * BaitDistance);
    }

    private static Vector3 InFrontOfMirror(int mirror, float clockwise, float inward)
        => Direction.All[mirror].Apply(new Vector3(clockwise, 0f, inward - MirrorRadius));

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>()
                .Select(role => at(role) is { } spot ? new Vector2(spot.X, spot.Z) : (Vector2?)null).ToArray())
            .NaturalOrder();
}
