using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P5Delta;

public enum PlayerTetherAssignment { Auto, CloseAny, CloseInner, CloseOuter, FarAny, FarInner, FarOuter }
public enum HelloWorldOption { Auto, Near, Far, No }

// User-controlled overrides for TopP5DeltaState's randomized fields. Bound by the scenario's
// settings UI; null/default values leave the field randomized at scenario start. The state ctor
// consumes this directly.
public sealed class TopP5DeltaStateOverrides
{
    // --- Fight-wide: one roll the whole sim shares -------------------------------------
    public Direction? EyeSpawn { get; set; }
    public Side? SwivelCannonSide { get; set; }

    // --- Per player: everyone has their own ---------------------------------------------
    public PerRoleSetting<PlayerTetherAssignment> Tether { get; set; } = new();
    // Monitor, Near and Far are one seat each; the earlier seat wins a contested one.
    public PerRoleSetting<bool> Monitor { get; set; } = new();
    public PerRoleSetting<HelloWorldOption> HelloWorld { get; set; } = new();
    public PerRoleSetting<bool> BeyondDefence { get; set; } = new();

    // Headless runs pin the rest of the roll. Internal, so settings sync and the summary skip them.
    internal IReadOnlyList<PartyRole>? TetherOrder { get; set; }
    internal IReadOnlyList<uint>? FistColors { get; set; }
    internal IReadOnlyList<Side>? ArmHandedness { get; set; }
    internal IReadOnlyList<ArmRotation>? ArmRotations { get; set; }
    internal Side? OmegaMonitorSide { get; set; }
    internal Side? PlayerMonitorSide { get; set; }

    // The band a seat actually lands in once its other choices are taken into account. Mirrors
    // TopP5DeltaState's own resolution: Beyond Defence is eaten close inner, and the monitor and
    // both Hello World tethers can only be taken from the close group.
    private PlayerTetherAssignment EffectiveTether(PartyRole role)
    {
        if (BeyondDefence[role] == true) return PlayerTetherAssignment.CloseInner;
        var tether = Tether[role] ?? PlayerTetherAssignment.Auto;
        var needsClose = Monitor[role] == true
                         || HelloWorld[role] is HelloWorldOption.Near or HelloWorldOption.Far;
        if (needsClose && tether is PlayerTetherAssignment.Auto or PlayerTetherAssignment.FarAny
                or PlayerTetherAssignment.FarInner or PlayerTetherAssignment.FarOuter)
            return PlayerTetherAssignment.CloseAny;
        return tether;
    }

    // Eight tether slots in four bands of two, one monitor, one Near and one Far tether, one
    // Beyond Defence. The jobs are all taken from the close four, so asking for one of them and
    // for a far tether is a contradiction the run would quietly resolve against the host.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;

        conflicts.AtMost(1, PerRole.All.Where(r => Monitor[r] == true).ToList(), Loc.T("the monitor"));
        conflicts.AtLeast(1, PerRole.All.Where(r => Monitor[r] == false).ToList(), 8, Loc.T("the monitor"));
        conflicts.AtMost(1, PerRole.All.Where(r => HelloWorld[r] == HelloWorldOption.Near).ToList(), Loc.T("the Near tether"));
        conflicts.AtMost(1, PerRole.All.Where(r => HelloWorld[r] == HelloWorldOption.Far).ToList(), Loc.T("the Far tether"));
        conflicts.AtLeast(2, PerRole.All.Where(r => HelloWorld[r] == HelloWorldOption.No).ToList(), 8, Loc.T("Hello World"));
        conflicts.AtMost(1, PerRole.All.Where(r => BeyondDefence[r] == true).ToList(), Loc.T("Beyond Defence"));

        var farTethered = PerRole.All.Where(r => Tether[r] is PlayerTetherAssignment.FarAny
                                                     or PlayerTetherAssignment.FarInner
                                                     or PlayerTetherAssignment.FarOuter).ToList();
        var needClose = farTethered.Where(r => Monitor[r] == true
                                               || HelloWorld[r] is HelloWorldOption.Near or HelloWorldOption.Far
                                               || BeyondDefence[r] == true).ToList();
        if (needClose.Count > 0)
            conflicts.Add(Loc.F("{0} asked for a far tether and for a job only a close player can take.", SettingsConflicts.Seats(needClose)));

        var bdOutside = PerRole.All.Where(r => BeyondDefence[r] == true
                                              && Tether[r] is PlayerTetherAssignment.CloseOuter).ToList();
        if (bdOutside.Count > 0)
            conflicts.Add(Loc.F("{0} asked to eat Beyond Defence on a close outer tether, and it is taken close inner.", SettingsConflicts.Seats(bdOutside)));

        var bands = PerRole.All.ToLookup(EffectiveTether);
        foreach (var band in new[] { PlayerTetherAssignment.CloseInner, PlayerTetherAssignment.CloseOuter })
        {
            var worlds = bands[band].Where(r => HelloWorld[r] is HelloWorldOption.Near or HelloWorldOption.Far).ToList();
            if (worlds.Select(r => HelloWorld[r]).Distinct().Count() > 1)
                conflicts.Add(Loc.F("{0} asked for Near and Far on one close tether, but each close tether holds only one of them.", SettingsConflicts.Seats(worlds)));
        }
        conflicts.AtMost(2, bands[PlayerTetherAssignment.CloseInner].ToList(), Loc.T("a close inner tether"));
        conflicts.AtMost(2, bands[PlayerTetherAssignment.CloseOuter].ToList(), Loc.T("a close outer tether"));
        conflicts.AtMost(2, bands[PlayerTetherAssignment.FarInner].ToList(), Loc.T("a far inner tether"));
        conflicts.AtMost(2, bands[PlayerTetherAssignment.FarOuter].ToList(), Loc.T("a far outer tether"));
        conflicts.AtMost(4, PerRole.All.Where(r => EffectiveTether(r) is PlayerTetherAssignment.CloseAny
                                                       or PlayerTetherAssignment.CloseInner
                                                       or PlayerTetherAssignment.CloseOuter).ToList(), Loc.T("a close tether"));
        conflicts.AtMost(4, PerRole.All.Where(r => EffectiveTether(r) is PlayerTetherAssignment.FarAny
                                                       or PlayerTetherAssignment.FarInner
                                                       or PlayerTetherAssignment.FarOuter).ToList(), Loc.T("a far tether"));
        return conflicts;
    }
}
