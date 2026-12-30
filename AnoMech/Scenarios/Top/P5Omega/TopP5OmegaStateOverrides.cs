using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P5Omega;

public enum HelloWorldOrderOption { Auto, Any, First, Second, None }

public enum HelloWorldTypeOption { Auto, Near, Far }

public enum OmegaMarkKind { Attack, Ignore, Bind }

// The game has three Bind signs. UNVERIFIED: a fourth player of that kind goes unmarked and passes last.
public enum OmegaMark { Attack1, Attack2, Attack3, Attack4, Ignore1, Ignore2, Bind1, Bind2, Bind3 }

public static class OmegaMarkExtensions
{
    public static OmegaMarkKind Kind(this OmegaMark mark)
        => mark < OmegaMark.Ignore1 ? OmegaMarkKind.Attack : mark < OmegaMark.Bind1 ? OmegaMarkKind.Ignore : OmegaMarkKind.Bind;

    // From 0.
    public static int Number(this OmegaMark mark)
        => mark - mark.Kind() switch
        {
            OmegaMarkKind.Attack => OmegaMark.Attack1,
            OmegaMarkKind.Ignore => OmegaMark.Ignore1,
            _ => OmegaMark.Bind1,
        };
}

// User-controlled overrides for TopP5OmegaState's randomized fields. Bound by the scenario's
// settings UI; null values leave the field randomized at scenario start. The state ctor consumes
// this directly.
public sealed class TopP5OmegaStateOverrides
{
    // --- Fight-wide: one roll the whole sim shares -------------------------------------
    public OmegaAttack? FirstFAttack { get; set; }
    public OmegaAttack? FirstMAttack { get; set; }
    public OmegaAttack? SecondFAttack { get; set; }
    public OmegaAttack? SecondMAttack { get; set; }
    public bool? FirstWaveCannonFront { get; set; }
    public MonitorSide? MonitorSide { get; set; }
    public Direction? BettleSpawnDirection { get; set; }

    // --- Per player: everyone has their own ---------------------------------------------
    public PerRoleSetting<HelloWorldOrderOption> HelloWorldOrder { get; set; } = new();
    public PerRoleSetting<HelloWorldTypeOption> HelloWorldType { get; set; } = new();
    public PerRoleSetting<bool> ExtraDynamis { get; set; } = new();
    // The marks this seat takes for the two Hello Worlds. They overrule the settings above where those
    // would not give it that mark. The second is an Attack or an Ignore.
    public PerRoleSetting<OmegaMark> FirstMark { get; set; } = new();
    public PerRoleSetting<OmegaMark> SecondMark { get; set; } = new();

    // Headless runs pin the rest of the roll. Internal, so settings sync and the summary skip them.
    internal Direction? FirstAttackDirection { get; set; }
    // FirstAttackDirection turned 90° either way.
    internal Direction? SecondAttackDirection { get; set; }
    internal IReadOnlyList<PartyRole>? MonitorTargets { get; set; }
    internal IReadOnlyList<PartyRole>? HelloWorld1JumpOrder { get; set; }
    internal IReadOnlyList<PartyRole>? BlasterTethers { get; set; }
    internal IReadOnlyList<PartyRole>? HelloWorld2 { get; set; }

    // Order and type together pick out which of the four Hello World slots a seat may take;
    // None keeps it out. Two seats wanting the same slot: the earlier one takes it.
    public (Dictionary<PartyRole, int[]> Slots, Dictionary<PartyRole, bool> Membership) ResolveHelloWorld(PartyRole localPlayerRole)
    {
        var orders = ResolveOrders(localPlayerRole);
        var types = HelloWorldType.Resolve(localPlayerRole).ToDictionary(x => x.Role, x => x.Value);
        var slots = new Dictionary<PartyRole, int[]>();
        var membership = new Dictionary<PartyRole, bool>();
        foreach (var role in PerRole.All)
        {
            var order = orders[role];
            var type = types.GetValueOrDefault(role, HelloWorldTypeOption.Auto);
            if (order == HelloWorldOrderOption.None) { membership[role] = false; continue; }
            int[] indices = (order, type) switch
            {
                (HelloWorldOrderOption.Auto,   HelloWorldTypeOption.Near) => [0, 2],
                (HelloWorldOrderOption.Auto,   HelloWorldTypeOption.Far)  => [1, 3],
                (HelloWorldOrderOption.Any,    HelloWorldTypeOption.Auto) => [0, 1, 2, 3],
                (HelloWorldOrderOption.Any,    HelloWorldTypeOption.Near) => [0, 2],
                (HelloWorldOrderOption.Any,    HelloWorldTypeOption.Far)  => [1, 3],
                (HelloWorldOrderOption.First,  HelloWorldTypeOption.Auto) => [0, 1],
                (HelloWorldOrderOption.First,  HelloWorldTypeOption.Near) => [0],
                (HelloWorldOrderOption.First,  HelloWorldTypeOption.Far)  => [1],
                (HelloWorldOrderOption.Second, HelloWorldTypeOption.Auto) => [2, 3],
                (HelloWorldOrderOption.Second, HelloWorldTypeOption.Near) => [2],
                (HelloWorldOrderOption.Second, HelloWorldTypeOption.Far)  => [3],
                _ => [],
            };
            if (indices.Length > 0) slots[role] = indices;
        }
        return (slots, membership);
    }

    public Dictionary<PartyRole, bool> ResolveExtraDynamis(PartyRole localPlayerRole)
    {
        var extra = ExtraDynamis.Resolve(localPlayerRole).ToDictionary(x => x.Role, x => x.Value);
        var orders = ResolveOrders(localPlayerRole);
        // Three stacks at the second Hello World take the extra one; two stacks after going first take none.
        foreach (var (role, mark) in SecondMark.Resolve(localPlayerRole))
            if (mark.Kind() == OmegaMarkKind.Ignore)
                extra[role] = true;
            else if (orders[role] == HelloWorldOrderOption.First)
                extra[role] = false;
        foreach (var (role, mark) in FirstMark.Resolve(localPlayerRole))
            extra[role] = mark.Kind() != OmegaMarkKind.Attack;
        return extra;
    }

    // The order each seat asked for, once its marks and type are taken into account.
    private Dictionary<PartyRole, HelloWorldOrderOption> ResolveOrders(PartyRole localPlayerRole)
    {
        var firstMarks = FirstMark.Resolve(localPlayerRole).ToDictionary(x => x.Role, x => x.Value.Kind());
        var secondMarks = SecondMark.Resolve(localPlayerRole).ToDictionary(x => x.Role, x => x.Value.Kind());
        var orders = HelloWorldOrder.Resolve(localPlayerRole).ToDictionary(x => x.Role, x => x.Value);
        var types = HelloWorldType.Resolve(localPlayerRole).ToDictionary(x => x.Role, x => x.Value);
        return PerRole.All.ToDictionary(role => role, role =>
        {
            var (first, second) = (Chosen(firstMarks, role), Chosen(secondMarks, role));
            var order = OrderFor(first, second, orders.GetValueOrDefault(role, HelloWorldOrderOption.Auto));
            // Second in line is out, so a seat that wants a place in it goes first.
            var wantsPlace = order == HelloWorldOrderOption.Any
                             || order == HelloWorldOrderOption.Auto && types.GetValueOrDefault(role) != HelloWorldTypeOption.Auto;
            return first is null && second is not null && wantsPlace ? HelloWorldOrderOption.First : order;
        });
    }

    private static OmegaMarkKind? Chosen(Dictionary<PartyRole, OmegaMarkKind> marks, PartyRole role)
        => marks.TryGetValue(role, out var kind) ? kind : null;

    // Ignore is second in line and Bind not in line, an Attack in the first Hello World is not first in
    // line, and a mark in the second is not second in line.
    private static HelloWorldOrderOption OrderFor(OmegaMarkKind? first, OmegaMarkKind? second, HelloWorldOrderOption order)
        => (first, second, order) switch
        {
            (OmegaMarkKind.Bind, _, _) => HelloWorldOrderOption.None,
            (OmegaMarkKind.Ignore, _, _) => HelloWorldOrderOption.Second,
            (OmegaMarkKind.Attack, not null, _) => HelloWorldOrderOption.None,
            (OmegaMarkKind.Attack, null, HelloWorldOrderOption.First) => HelloWorldOrderOption.Auto,
            (null, not null, HelloWorldOrderOption.Second) => HelloWorldOrderOption.Auto,
            _ => order,
        };

    // An Attack in the first Hello World ends it on two stacks, a Bind 3 (never under a monitor) on three,
    // and an Ignore holds the second one.
    public static bool CanFollow(OmegaMark first, OmegaMark second)
        => first.Kind() switch
        {
            OmegaMarkKind.Attack => second.Kind() == OmegaMarkKind.Attack,
            OmegaMarkKind.Bind => first != OmegaMark.Bind3 || second.Kind() == OmegaMarkKind.Ignore,
            _ => false,
        };

    // Four Hello World slots (first near, first far, second near, second far) and four extra
    // dynamis stacks. Order and type together can pin a seat to one slot, so two seats pinned
    // the same way collide even though neither rule alone is broken.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;

        var (slots, membership) = ResolveHelloWorld(PartyRole.MainTank);
        conflicts.AtMost(4, slots.Keys.ToList(), Loc.T("a Hello World tether"));
        conflicts.AtLeast(4, membership.Where(m => !m.Value).Select(m => m.Key).ToList(), 8, Loc.T("Hello World"));
        if (!conflicts.Any && !SettingsConflicts.CanPlaceAll(slots, 4))
            conflicts.Add(Loc.F("{0} can't all get the Hello World order and type they asked for.", SettingsConflicts.Seats(slots.Keys)));

        var extra = ResolveExtraDynamis(PartyRole.MainTank);
        conflicts.AtMost(4, extra.Where(e => e.Value).Select(e => e.Key).ToList(), Loc.T("an extra dynamis stack"));
        conflicts.AtLeast(4, extra.Where(e => !e.Value).Select(e => e.Key).ToList(), 8, Loc.T("an extra dynamis stack"));
        ValidateMarks(conflicts);
        return conflicts;
    }

    private void ValidateMarks(SettingsConflicts conflicts)
    {
        foreach (var mark in Enum.GetValues<OmegaMark>())
        {
            conflicts.AtMost(1, PerRole.All.Where(r => FirstMark[r] == mark).ToList(), Label(mark));
            conflicts.AtMost(1, PerRole.All.Where(r => SecondMark[r] == mark).ToList(), Label(mark));
        }
        var marked = PerRole.All.Where(r => FirstMark[r] != null || SecondMark[r] != null).ToList();
        if (marked.Count > 0 && !conflicts.Any && !MarksFit())
            conflicts.Add(Loc.F("{0} can't all get the marks they asked for.", SettingsConflicts.Seats(marked)));
    }

    // The panel asks every frame, and the search is too slow for that.
    private (string Settings, bool Fit)? lastSearch;

    private bool MarksFit()
    {
        var settings = string.Join(",", PerRole.All.Select(r => $"{FirstMark[r]}/{SecondMark[r]}/{HelloWorldOrder[r]}/{HelloWorldType[r]}/{ExtraDynamis[r]}"));
        if (lastSearch?.Settings != settings)
            lastSearch = (settings, new TopP5OmegaDebuffSearch(this, PartyRole.MainTank).Any());
        return lastSearch.Value.Fit;
    }

    public static string Label(OmegaMark mark) => mark switch
    {
        OmegaMark.Attack1 => Loc.T("Attack 1"),
        OmegaMark.Attack2 => Loc.T("Attack 2"),
        OmegaMark.Attack3 => Loc.T("Attack 3"),
        OmegaMark.Attack4 => Loc.T("Attack 4"),
        OmegaMark.Ignore1 => Loc.T("Ignore 1"),
        OmegaMark.Ignore2 => Loc.T("Ignore 2"),
        OmegaMark.Bind1 => Loc.T("Bind 1"),
        OmegaMark.Bind2 => Loc.T("Bind 2"),
        _ => Loc.T("Bind 3"),
    };
}
