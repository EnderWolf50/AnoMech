using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P3Monitors;

public sealed class TopP3MonitorsState
{
    // Omega faces north to fire: its left is west.
    public MonitorSide OmegaSide { get; }
    // The three with a monitor, and the side of their own facing it fires at. UNVERIFIED that each side
    // is rolled on its own.
    public IReadOnlyDictionary<PartyRole, MonitorSide> Monitors { get; }
    // Marks asked for in the settings.
    public IReadOnlyDictionary<PartyRole, MonitorMark> ChosenMarks { get; }

    public TopP3MonitorsState(Rng rng, SimParty party, TopP3MonitorsStateOverrides overrides)
    {
        OmegaSide = overrides.OmegaSide ?? RandomSide(rng);
        var chosenSides = overrides.Side.Resolve(party.PlayerRole).ToDictionary(r => r.Role, r => r.Value);
        Monitors = new RoleListBuilder { Size = 3, Membership = overrides.ResolveMonitors(party.PlayerRole) }.Build(rng, party).List
            .ToDictionary(role => role, role => chosenSides.TryGetValue(role, out var side) ? side : RandomSide(rng));
        ChosenMarks = overrides.Mark.Resolve(party.PlayerRole).ToDictionary(r => r.Role, r => r.Value);
    }

    private static MonitorSide RandomSide(Rng rng) => rng.NextBool() ? MonitorSide.Left : MonitorSide.Right;
}
