using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P3Intermission;

public sealed class TopP3IntermissionState
{
    public const int Spreads = 4;
    public const int Stacks = 2;

    // Four spreads, two stacks, two with neither.
    public RoleList Order { get; }
    public FirstHands FirstHands { get; }
    // By arm spot. UNVERIFIED that the six are always three of each.
    public IReadOnlyList<bool> LeftArms { get; }

    public IEnumerable<PartyRole> SpreadRoles => Order.List.Take(Spreads);
    public IEnumerable<PartyRole> StackRoles => Order.List.Skip(Spreads).Take(Stacks);
    public IEnumerable<PartyRole> UnmarkedRoles => Order.List.Skip(Spreads + Stacks);

    public TopP3IntermissionState(Rng rng, SimParty party, TopP3IntermissionStateOverrides overrides)
    {
        Order = new RoleListBuilder { Slots = overrides.ResolveOrder(party.PlayerRole) }.Build(rng, party);
        FirstHands = overrides.Hands ?? (rng.NextBool() ? FirstHands.North : FirstHands.South);
        LeftArms = rng.Shuffle(true, true, true, false, false, false);
    }

    // The six arm spots, clockwise from north.
    public static float SpotBearing(int spot) => 60f * spot;

    // The first set is FirstHands' three spots, the second the other three.
    public IReadOnlyList<int> SetSpots(int set)
    {
        var start = (FirstHands == FirstHands.North ? 0 : 1) ^ set;
        return [start, start + 2, start + 4];
    }
}
