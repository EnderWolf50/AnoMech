using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P3HelloWorld;

public sealed class TopP3HelloWorldTwAi : TopP3HelloWorldAi
{
    private const float StepInAfter = 0.3f;
    private const float WaymarkCorner = 13f;

    private static readonly Dictionary<PartyRole, float> Clock = new()
    {
        [PartyRole.MainTank] = 0f, [PartyRole.CasterDps] = 45f, [PartyRole.OffTank] = 90f, [PartyRole.MeleeDpsB] = 135f,
        [PartyRole.ShieldHealer] = 180f, [PartyRole.MeleeDpsA] = 225f, [PartyRole.RegenHealer] = 270f, [PartyRole.PhysRangedDps] = 315f,
    };

    public override string Name => "Moogle: defamations at the outer corners, then in to the waymarks; blue tethers between the stacks, joined by red/green in the last patch";
    public override string Group => "TW";

    protected override float ClockRadius => 9f;
    protected override IReadOnlyDictionary<PartyRole, float> ClockSpots => Clock;
    protected override (float Radius, float Offset) DefamationSpots => (18.5f, 48f);
    protected override (float Radius, float Offset) StackSpots => (11.8f, 33f);
    protected override (float Radius, float Offset) LocalFlank => (18.5f, 25f);
    protected override float LocalFlankEdge => 18.5f;
    protected override (float Radius, float Offset) RemoteExit => (18f, 57f);
    protected override (float Radius, float Offset)? LocalWaitSpots => (7.6f, 45f);
    protected override (float Radius, float Offset) LocalMeeting => (6.6f, 24f);
    protected override (float Radius, float Offset) LastRemoteExit => (16f, 70f);
    protected override (float Radius, float Offset) LastLocalSpots => (3f, 90f);

    protected override void AfterTheBugs(int patch, float defamationSide)
        => PairUp(Resolves[patch] + StepInAfter, HelloWorldRole.Defamation, patch, () => Either(defamationSide, 45f),
            (_, bearing) => [TopCompass.Point(WaymarkCorner, bearing)], 0.2f);

    protected override Vector2? LastLocalSpot(PartyRole local, PartyRole stack, int patch) => BesideStack(local, stack, patch);
}
