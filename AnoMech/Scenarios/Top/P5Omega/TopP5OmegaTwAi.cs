using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Scenarios.Top.P5Omega;

public sealed class TopP5OmegaTwAi : TopP5OmegaAi
{
    private const int BindSigns = 3;

    private static readonly Vector2 AgainstTheWallBesideTheNumberMark = new(9.2f, -16.4f);
    private static readonly Vector2 OnTheNumberMark = new(9.2f, -9.2f);

    public override string Name => "Moogle: facing the monitors, then the beetle: Attack 1-4 along the wall from the left, Distant World left, Near World behind";
    public override string Group => "TW";

    protected override float FirstMarkersAt => 14f;

    protected override Dictionary<PartyRole, Sign> FirstMarkers()
        => Signs(state.Marked(OmegaMarkKind.Attack), Sign.Attack1)
           .Concat(Signs(state.Marked(OmegaMarkKind.Ignore), Sign.Ignore1))
           .Concat(Signs(state.Marked(OmegaMarkKind.Bind).Take(BindSigns), Sign.Bind1))
           .ToDictionary();

    protected override Dictionary<PartyRole, Sign> SecondMarkers()
        => state.HelloWorld2 is { } roles
            ? Signs(roles[2..4], Sign.Ignore1).Concat(Signs(roles[4..], Sign.Attack1)).ToDictionary()
            : [];

    private static IEnumerable<KeyValuePair<PartyRole, Sign>> Signs(IEnumerable<PartyRole> roles, Sign first)
        => roles.Select((role, i) => KeyValuePair.Create(role, first + i));

    protected override IAiMove HelloWorld1Pos()
        => HelloWorldFacing(state.MonitorSide == MonitorSide.Left ? Direction.W : Direction.E, OnTheNumberMark,
            [state.HelloWorldTargets[0], state.HelloWorldTargets[1], .. state.MarkedForMonitors, .. PassersFromTheLeft()]);

    protected override IAiMove HelloWorld2Pos()
        => HelloWorldFacing(state.BettleSpawnDirection, AgainstTheWallBesideTheNumberMark, state.HelloWorld2);

    private IEnumerable<PartyRole> PassersFromTheLeft()
    {
        var binds = state.Marked(OmegaMarkKind.Bind);
        var markedLowestPriorityFirst = binds.Take(BindSigns).Except(state.MarkedForMonitors).Reverse();
        return state.Marked(OmegaMarkKind.Attack).Concat(markedLowestPriorityFirst).Concat(binds.Skip(BindSigns));
    }

    private static IAiMove HelloWorldFacing(Direction front, Vector2 frontRight, IReadOnlyList<PartyRole>? roles)
    {
        return AiMove.Create(
            new(1.8f, 9.7f),
            new(-9.7f, 1.7f),
            frontRight with { X = -frontRight.X },
            frontRight,
            new(-19.2f, 1.5f),
            new(-2.9f, 18.9f),
            new(2.9f, 18.9f),
            new(19.2f, 1.5f)
        )
        .Assignments(roles)
        .ApplyPositions(front.Apply);
    }
}
