using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P6AlphaOmega;

// The run goes on to Alpha Omega's death from any of them.
public enum AlphaOmegaStart
{
    Beginning,
    CosmoArrow1,
    UnlimitedWaveCannon1,
    WaveCannon1,
    CosmoArrow2,
    UnlimitedWaveCannon2,
    CosmoMeteor,
    MagicNumber,
}

// What Cosmo Meteor's end puts on a player.
public enum MeteorDuty { Flare, Stack, None }

public sealed class TopP6AlphaOmegaStateOverrides
{
    public const int Flares = 3;

    public AlphaOmegaStart Start { get; set; }

    // null = random, in cast order.
    public bool?[] ArrowsInFirst { get; } = new bool?[2];
    public Direction?[] ExaflareStarts { get; } = new Direction?[2];
    public bool?[] ExaflaresClockwise { get; } = new bool?[2];

    public PerRoleSetting<MeteorDuty> MeteorDuty { get; set; } = new();

    // Who the first four proteans and spreads go to, the rest following; and the wild charges' targets.
    internal IReadOnlyList<PartyRole>? FirstProteans { get; set; }
    internal IReadOnlyList<PartyRole>? FirstSpreads { get; set; }
    internal PartyRole? WildChargeTarget { get; set; }

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        conflicts.AtMost(Flares, With(P6AlphaOmega.MeteorDuty.Flare), "a flare");
        conflicts.AtMost(1, With(P6AlphaOmega.MeteorDuty.Stack), "the stack");
        conflicts.AtLeast(Flares, PerRole.All.Except(With(P6AlphaOmega.MeteorDuty.Flare)).Where(r => MeteorDuty[r] != null).ToList(), 8, "a flare");
        return conflicts;
    }

    private List<PartyRole> With(MeteorDuty duty) => PerRole.All.Where(r => MeteorDuty[r] == duty).ToList();
}
