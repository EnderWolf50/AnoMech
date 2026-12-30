using System.Linq;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P4BlueScreen;

public sealed class TopP4BlueScreenState
{
    private readonly Rng rng;

    // The two line stack targets of each of the three Wave Cannons.
    public RoleList[] StackTargets { get; }

    public TopP4BlueScreenState(Rng rng, SimParty party, TopP4BlueScreenStateOverrides overrides)
    {
        this.rng = rng;
        var stack = overrides.Stack.Resolve(party.PlayerRole).ToDictionary(r => r.Role, r => r.Value);
        StackTargets = Enumerable.Range(0, 3)
                                 .Select(_ => new RoleListBuilder { Size = 2, Membership = stack }.Build(rng, party))
                                 .ToArray();
    }

    public void ReplaceDeadStackTargets(int waveCannon)
    {
        var targets = StackTargets[waveCannon];
        var party = targets.Party;
        var living = PerRole.All.Where(r => party.Get(r).IsAlive()).ToList();
        StackTargets[waveCannon] = new RoleList(party, targets.List
            .Where(living.Contains)
            .Concat(rng.Shuffle(living.Except(targets.List)))
            .Take(2)
            .ToList());
    }
}
