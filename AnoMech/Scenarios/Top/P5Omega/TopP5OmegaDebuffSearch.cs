using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P5Omega;

// Every way to deal the Hello World places and the extra Dynamis that leaves room for the marks the
// seats asked for.
public sealed class TopP5OmegaDebuffSearch(TopP5OmegaStateOverrides overrides, PartyRole localPlayerRole)
{
    // The places in slot order: first near, first far, second near, second far.
    public sealed record Deal(PartyRole[] HelloWorld, PartyRole[] ExtraDynamis);

    private const int Places = 4;

    private readonly Dictionary<PartyRole, OmegaMark> firstMarks = overrides.FirstMark.Resolve(localPlayerRole).ToDictionary(x => x.Role, x => x.Value);
    private readonly Dictionary<PartyRole, OmegaMark> secondMarks = overrides.SecondMark.Resolve(localPlayerRole).ToDictionary(x => x.Role, x => x.Value);

    public bool Any() => All().Any();

    public Deal? Pick(Rng rng)
    {
        var deals = All().ToList();
        return deals.Count == 0 ? null : deals[rng.Next(deals.Count)];
    }

    private IEnumerable<Deal> All()
    {
        var (slots, membership) = overrides.ResolveHelloWorld(localPlayerRole);
        var extra = overrides.ResolveExtraDynamis(localPlayerRole);
        var extras = Enumerable.Range(0, 1 << PerRole.All.Length)
            .Where(set => BitOperations.PopCount((uint)set) == Places)
            .Select(set => PerRole.All.Where((_, i) => (set >> i & 1) == 1).ToArray())
            .Where(set => extra.All(x => set.Contains(x.Key) == x.Value))
            .ToList();
        return from places in Seatings(new PartyRole[Places], 0)
               where slots.Keys.All(places.Contains)
               from set in extras
               where LeavesRoom(places, set)
               select new Deal(places, set);

        IEnumerable<PartyRole[]> Seatings(PartyRole[] places, int next)
        {
            if (next == Places) return [places];
            return PerRole.All
                .Where(role => !places.Take(next).Contains(role)
                               && membership.GetValueOrDefault(role, true)
                               && (!slots.TryGetValue(role, out var allowed) || allowed.Contains(next)))
                .SelectMany(role => Seatings([.. places.Take(next), role, .. new PartyRole[Places - next - 1]], next + 1));
        }
    }

    private bool LeavesRoom(PartyRole[] places, PartyRole[] extra)
    {
        var secondInLine = places[2..];
        var rest = PerRole.All.Except(places[..2]).ToList();
        var ignores = rest.Where(r => extra.Contains(r) && secondInLine.Contains(r)).ToList();
        var binds = rest.Where(r => extra.Contains(r) && !secondInLine.Contains(r)).ToList();
        var attacks = rest.Where(r => !extra.Contains(r)).ToList();
        foreach (var (role, mark) in firstMarks)
        {
            var group = mark.Kind() switch { OmegaMarkKind.Attack => attacks, OmegaMarkKind.Ignore => ignores, _ => binds };
            if (!group.Contains(role) || mark.Number() >= group.Count) return false;
        }

        // The Ignores stand under the monitors, and the lowest Binds where one is left.
        var bindsUnderMonitors = 2 - ignores.Count;
        if (secondMarks.Keys.Any(secondInLine.Contains)) return false;
        foreach (var (role, mark) in secondMarks)
        {
            if (mark.Kind() == OmegaMarkKind.Ignore && !extra.Contains(role)) return false;
            if (mark.Kind() == OmegaMarkKind.Attack && extra.Contains(role) && !binds.Contains(role)) return false;
        }
        var numbered = binds.Where(firstMarks.ContainsKey).ToList();
        var unnumbered = binds.Except(numbered).ToList();
        if (numbered.Where(secondMarks.ContainsKey).Any(r => firstMarks[r].Number() < bindsUnderMonitors != Leaves(r, OmegaMarkKind.Attack))) return false;
        var lowTaken = numbered.Count(r => firstMarks[r].Number() < bindsUnderMonitors);
        var highTaken = numbered.Count - lowTaken;
        return unnumbered.Count(r => Leaves(r, OmegaMarkKind.Attack)) <= bindsUnderMonitors - lowTaken
               && unnumbered.Count(r => Leaves(r, OmegaMarkKind.Ignore)) <= binds.Count - bindsUnderMonitors - highTaken;
    }

    private bool Leaves(PartyRole role, OmegaMarkKind kind) => secondMarks.TryGetValue(role, out var mark) && mark.Kind() == kind;
}
