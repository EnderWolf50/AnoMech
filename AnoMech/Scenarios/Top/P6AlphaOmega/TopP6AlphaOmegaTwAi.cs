using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopCompass;

namespace AnoMech.Scenarios.Top.P6AlphaOmega;

public sealed class TopP6AlphaOmegaTwAi : TopP6AlphaOmegaAi
{
    public override string Name => "Moogle: MT D4 ST D2 H2 D1 H1 D3 clockwise from A, MT and D3 swap for Cosmo Meteor; Cosmo Arrow 1 at 3; limit breaks MT, then MT H1 ST H2";
    public override string Group => "TW";

    private const float MeteorRing = 15f;

    protected override IReadOnlyDictionary<PartyRole, float> ClockBearings { get; } = new Dictionary<PartyRole, float>
    {
        [MainTank] = 0f, [CasterDps] = 45f, [OffTank] = 90f, [MeleeDpsB] = 135f,
        [ShieldHealer] = 180f, [MeleeDpsA] = 225f, [RegenHealer] = 270f, [PhysRangedDps] = 315f,
    };

    protected override PartyRole[] TankLimitBreaks => [MainTank, MainTank, OffTank];
    protected override PartyRole[] WaveCannonInvulnerabilities => [MainTank, OffTank];
    protected override (PartyRole Healer, float Time, float Radius)[] HealersSteppingIn => [(ShieldHealer, 184.5f, 0f)];

    protected override float SecondArrowCornerFromTheMarker => -45f;

    protected override float WalkStartsBehindFirstExaflare => 67.5f;
    protected override (float Radius, float Along)[] PuddleWalk => [(0f, 0f), (7f, 0f), (15.5f, 15f), (16.5f, 45f), (16f, 80f), (15f, 120f)];

    protected override IReadOnlyDictionary<PartyRole, Vector2> MeteorSpots { get; } = new Dictionary<PartyRole, Vector2>
    {
        [PhysRangedDps] = Point(MeteorRing, 0f), [CasterDps] = Point(MeteorRing, 45f), [OffTank] = Point(MeteorRing, 90f), [MeleeDpsB] = Point(MeteorRing, 135f),
        [ShieldHealer] = Point(MeteorRing, 180f), [MeleeDpsA] = Point(MeteorRing, 225f), [RegenHealer] = Point(MeteorRing, 270f), [MainTank] = Point(MeteorRing, 315f),
    };
}
