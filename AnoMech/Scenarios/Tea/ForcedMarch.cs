using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea;

// The four contact and escape orders: light walks at its beacon, dark straight away from its own.
public sealed class ForcedMarch(
    SimParty party, Func<SimEnemy?> alexander, PartyRole lightBeacon, PartyRole darkBeacon,
    IReadOnlyList<PartyRole> lightFollowers, IReadOnlyList<PartyRole> darkFollowers)
{
    private const float Length = 20f;
    private const float Speed = 5f;
    private const float OrderSeconds = 5f;

    // Light must not reach its beacon and dark must not get this far from its own: read off which
    // marches the fight lets live.
    private const float LightContact = 1.5f;
    private const float DarkEscape = 27.7f;

    // A beacon that did not live to its order takes its followers with it.
    public void Order()
    {
        if (Living(lightBeacon) is null)
            foreach (var member in Living(lightFollowers)) alexander()?.CastFromHelper(TeaActions.LightBeaconLost, member);
        if (Living(darkBeacon) is null)
            foreach (var member in Living(darkFollowers)) alexander()?.CastFromHelper(TeaActions.DarkBeaconLost, member);

        Living(lightBeacon)?.AddStatus(StatusId.ContactRegulationOrdained, OrderSeconds);
        Living(darkBeacon)?.AddStatus(StatusId.EscapeDetectionOrdained, OrderSeconds);
        foreach (var member in Living(lightFollowers)) member.AddStatus(StatusId.ContactProhibitionOrdained, OrderSeconds);
        foreach (var member in Living(darkFollowers)) member.AddStatus(StatusId.EscapeProhibitionOrdained, OrderSeconds);
    }

    // Light stops on reaching its beacon.
    public void March()
    {
        if (Living(lightBeacon) is { } light)
            foreach (var member in Living(lightFollowers))
            {
                var distance = MathF.Min(Length, Distance(member, light));
                member.ForceWalk(member.Placement().Face(light.Position).MoveForward(distance).Position, Speed);
            }
        if (Living(darkBeacon) is { } dark)
            foreach (var member in Living(darkFollowers))
                member.ForceWalk(member.Placement().Face(dark.Position).MoveForward(-Length).Position, Speed);
    }

    public void Judge()
    {
        if (Living(lightBeacon) is { } light)
            foreach (var member in Living(lightFollowers))
                if (Distance(member, light) <= LightContact)
                    alexander()?.CastFromHelper(TeaActions.DivineRetributionLight, member);
        if (Living(darkBeacon) is { } dark)
            foreach (var member in Living(darkFollowers))
                if (Distance(member, dark) > DarkEscape)
                    alexander()?.CastFromHelper(TeaActions.DivineRetributionDark, member);
    }

    public static float Distance(SimCharacter a, SimCharacter b)
        => Vector2.Distance(new Vector2(a.Position.X, a.Position.Z), new Vector2(b.Position.X, b.Position.Z));

    private SimCharacter? Living(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    private List<SimCharacter> Living(IEnumerable<PartyRole> roles) => roles.Select(Living).OfType<SimCharacter>().ToList();
}
