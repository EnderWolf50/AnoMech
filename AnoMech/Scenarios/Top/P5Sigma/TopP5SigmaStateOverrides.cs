using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P5Sigma;

public enum HelloWorldOption { Auto, Near, Far, No }

// The first four index the marked order; None is a seat left without an Attack 1-4.
public enum SigmaMark { Attack1, Attack2, Attack3, Attack4, None }

public sealed class TopP5SigmaStateOverrides
{
    // --- Fight-wide: one roll the whole sim shares -------------------------------------
    public Direction? NewNorthA { get; set; }
    public GlitchType? CloseFarTether { get; set; }
    public bool? TowerNorthFlip { get; set; }
    public Direction? NewNorthB { get; set; }
    public Rotation? SpinnerRotation { get; set; }
    public OmegaAttack? OmegaFForm { get; set; }

    // --- Per player: everyone has their own ---------------------------------------------
    // Near takes the first tether, Far the second, None keeps that seat out. Only one seat can
    // hold each; a later one asking for the same falls back to the roll.
    public PerRoleSetting<HelloWorldOption> HelloWorld { get; set; } = new();
    // Whether this seat starts in the six-player Dynamis group.
    public PerRoleSetting<bool> Dynamis { get; set; } = new();
    // The Attack mark this seat takes for the second Hello World. It overrules the two settings above:
    // the seat stays out of Hello World, and has Dynamis with an Attack and none without.
    public PerRoleSetting<SigmaMark> Mark { get; set; } = new();

    // Headless runs pin the rest of the roll. Internal, so settings sync and the summary skip them.
    internal IReadOnlyList<PartyRole>? Order { get; set; }
    // Indices into Order of the two players Wave Cannon passes over, in different pairs.
    internal (int First, int Second)? WaveCannonSkips { get; set; }
    internal IReadOnlyList<PartyRole>? HandBait { get; set; }
    internal IReadOnlyList<PartyRole>? HelloWorldJumpOrder { get; set; }

    // Near/Far are indices into the two-long Hello World list; None keeps the seat out of it.
    public (Dictionary<PartyRole, int[]> Slots, Dictionary<PartyRole, bool> Membership) ResolveHelloWorld(PartyRole localPlayerRole)
    {
        var slots = new Dictionary<PartyRole, int[]>();
        var membership = new Dictionary<PartyRole, bool>();
        foreach (var (role, option) in HelloWorld.Resolve(localPlayerRole))
            switch (option)
            {
                case HelloWorldOption.Near: slots[role] = [0]; break;
                case HelloWorldOption.Far: slots[role] = [1]; break;
                case HelloWorldOption.No: membership[role] = false; break;
            }
        foreach (var (role, _) in Mark.Resolve(localPlayerRole))
        {
            slots.Remove(role);
            membership[role] = false;
        }
        return (slots, membership);
    }

    public Dictionary<PartyRole, bool> ResolveDynamis(PartyRole localPlayerRole)
    {
        var membership = Dynamis.Resolve(localPlayerRole).ToDictionary(x => x.Role, x => x.Value);
        foreach (var (role, mark) in Mark.Resolve(localPlayerRole))
            membership[role] = mark != SigmaMark.None;
        return membership;
    }

    // One Near tether and one Far tether; six of the eight start with Dynamis.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;

        conflicts.AtMost(1, PerRole.All.Where(r => Mark[r] == null && HelloWorld[r] == HelloWorldOption.Near).ToList(), Loc.T("the Near tether"));
        conflicts.AtMost(1, PerRole.All.Where(r => Mark[r] == null && HelloWorld[r] == HelloWorldOption.Far).ToList(), Loc.T("the Far tether"));
        conflicts.AtLeast(2, PerRole.All.Where(r => Mark[r] != null || HelloWorld[r] == HelloWorldOption.No).ToList(), 8, Loc.T("Hello World"));
        conflicts.AtMost(6, PerRole.All.Where(r => StartsWithDynamis(r) == true).ToList(), Loc.T("to start with Dynamis"));
        conflicts.AtLeast(6, PerRole.All.Where(r => StartsWithDynamis(r) == false).ToList(), 8, Loc.T("Dynamis"));
        foreach (var mark in Enum.GetValues<SigmaMark>())
            conflicts.AtMost(mark == SigmaMark.None ? 2 : 1, PerRole.All.Where(r => Mark[r] == mark).ToList(), Label(mark));
        return conflicts;
    }

    private bool? StartsWithDynamis(PartyRole seat) => Mark[seat] is { } mark ? mark != SigmaMark.None : Dynamis[seat];

    public static string Label(SigmaMark mark) => mark switch
    {
        SigmaMark.Attack1 => Loc.T("Attack 1"),
        SigmaMark.Attack2 => Loc.T("Attack 2"),
        SigmaMark.Attack3 => Loc.T("Attack 3"),
        SigmaMark.Attack4 => Loc.T("Attack 4"),
        _ => Loc.T("No attack"),
    };
}
