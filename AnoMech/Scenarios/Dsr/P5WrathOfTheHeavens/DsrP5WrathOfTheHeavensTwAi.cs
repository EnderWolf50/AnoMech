using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;

public sealed class DsrP5WrathOfTheHeavensTwAi : DsrP5WrathOfTheHeavensAi
{
    public override string Name => "Tuufless: five line up E, blue NW, tethers cross S; proteans dodge clockwise, four E; Thunderstruck facing Grinnaux, Ignore 1 right, Ignore 2 left";
    public override string Group => "TW";

    private const float ThunderstruckMarkThemselvesAt = 17.4f;
    private const float InsideTheTwisters = 12f;

    private static readonly Vector2[] EastLineupNorthToSouth = [new(16.6f, -7.8f), new(17.7f, -4f), new(18.4f, 0f), new(17.5f, 4f), new(16.2f, 7.9f)];
    private static readonly Vector2[] EastProteansFromGrinnaux = [new(10.2f, -14.3f), new(12.8f, -6.7f), new(14.7f, 2.3f), new(10.1f, 9.7f)];
    private static readonly Vector2[] LiquidHeavenWallSpots = [new(18f, -6f), new(17.5f, 1f), new(18.2f, -5f), new(17.5f, 1f)];
    private static readonly Vector2[] LiquidHeavenFourthDrops = [new(8.5f, -0.3f), new(8.5f, -0.3f), new(9.5f, -3.3f), new(8.5f, -0.3f)];
    private static readonly Vector2 LiquidHeavenLastDrop = new(7f, -3.2f);
    private static readonly Vector2 UnderGrinnaux = new(0.2f, -4.8f);

    public override void Run(DsrP5WrathOfTheHeavensState stateParam, SimWorld world)
    {
        base.Run(stateParam, world);
        var ai = new AiManager(world);
        ai.Move(19.2f, () => ByRole(role => IsInEastProteans(role) ? ProteanSpot(role) : null), jitter: 0.1f);
        ai.Automarker(ThunderstruckMarkThemselvesAt, () => new Dictionary<PartyRole, Sign>
        {
            [state.ThunderstruckByMark[0]] = Sign.Ignore1,
            [state.ThunderstruckByMark[1]] = Sign.Ignore2,
        });
    }

    protected override void BaitThenGatherUnderGrinnaux(AiManager ai)
    {
        ai.Move(24.3f, () => ByRole(role => IsBusy(role) ? null : RelTowardGrinnaux(UnderGrinnaux)));
        ai.Move(24.3f, () => ByRole(role => role == state.Cauterize ? RelTowardGrinnaux(UnderGrinnaux) : null), arrivalTime: 29.5f);
        ai.Move(24.3f, () => ByRole(role => role == state.LiquidHeaven ? RelTowardGrinnaux(LiquidHeavenWallSpots[EastProteanFromGrinnaux(role)]) : null), jitter: 0.1f);
        ai.Move(26.0f, () => ByRole(role => role == state.LiquidHeaven ? RelTowardGrinnaux(LiquidHeavenFourthDrops[EastProteanFromGrinnaux(role)]) : null), jitter: 0.1f);
        ai.Move(27.7f, () => ByRole(role => role == state.LiquidHeaven ? RelTowardGrinnaux(LiquidHeavenLastDrop) : null), jitter: 0.1f);
        ai.Move(28.95f, () => ByRole(role => role == state.LiquidHeaven ? RelTowardGrinnaux(UnderGrinnaux) : null));
        ai.Move(24.3f, () => ByRole(role => role == state.AltarFlare && BaitsAltarFlareBesideGrinnaux ? Rel(new Vector2(-15.5f, -5f)) : null), jitter: 0.1f);
        ai.Move(26.1f, () => ByRole(role => role == state.AltarFlare && BaitsAltarFlareBesideGrinnaux ? Rel(new Vector2(-5f, 5f)) : null), jitter: 0.1f);
        ai.Move(24.3f, () => ByRole(role => role == state.AltarFlare && !BaitsAltarFlareBesideGrinnaux ? RelTowardGrinnaux(new Vector2(-4f, 6f)) : null), jitter: 0.1f, arrivalTime: 28.0f);
        ai.Move(28.7f, () => ByRole(role => role == state.AltarFlare ? RelTowardGrinnaux(UnderGrinnaux) : null));
        ai.Move(29.4f, () => ByRole(ThunderstruckStepOutPastGrinnaux));
    }

    private bool IsBusy(PartyRole role) => role == state.AltarFlare || role == state.LiquidHeaven || role == state.Cauterize;

    private bool BaitsAltarFlareBesideGrinnaux => state.AltarFlare == state.SkywardLeap && state.GrinnauxNearVedrfolnir;

    protected override Vector3? WrathSpot(PartyRole role) =>
        state.IsOuter(role) ? base.WrathSpot(role) : Rel(EastLineupNorthToSouth[StackedOnVidofnirsSide().IndexOf(role)]);

    private bool IsInEastProteans(PartyRole role) => !state.IsOuter(role) && role != state.Cauterize;

    protected override Vector3? SpotAwayFromTheTwisters(PartyRole role) =>
        IsInEastProteans(role) ? Rel(new Vector2(InsideTheTwisters, EastLineupNorthToSouth[StackedOnVidofnirsSide().IndexOf(role)].Y)) : ProteanSpot(role);

    protected override Vector3? ProteanSpot(PartyRole role)
    {
        if (role == state.IgnasseTether) return Rel(new Vector2(-17f, 1.5f));
        if (role == state.VellguineTether) return Rel(new Vector2(-10.6f, 11.7f));
        if (role == state.SkywardLeap) return Rel(new Vector2(-8.8f, -14.3f));
        if (role == state.Cauterize) return RelTowardGrinnaux(new Vector2(0f, 17.6f));
        return RelTowardGrinnaux(EastProteansFromGrinnaux[EastProteanFromGrinnaux(role)]);
    }

    private int EastProteanFromGrinnaux(PartyRole role)
    {
        var northToSouth = ProteansOnVidofnirsSide().IndexOf(role);
        return state.GrinnauxNearVedrfolnir ? northToSouth : EastProteansFromGrinnaux.Length - 1 - northToSouth;
    }

    private Vector3? ThunderstruckStepOutPastGrinnaux(PartyRole role)
    {
        if (!state.IsThunderstruck(role)) return null;
        var rightFacingGrinnaux = role == state.ThunderstruckByMark[0];
        var east = rightFacingGrinnaux == state.GrinnauxNearVedrfolnir;
        return RelTowardGrinnaux(new Vector2(east ? 3.6f : -3.6f, -11.8f));
    }
}
