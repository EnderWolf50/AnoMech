using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr.P6Wyrmsbreath;

// User-forced rolls for DsrP6WyrmsbreathState; null leaves a field randomized.
public sealed class DsrP6WyrmsbreathStateOverrides
{
    public GlowingDragons? Glowing { get; set; }
    public PartyRole? MortalVow { get; set; }

    // Tanks take no line; a tank's choice does nothing.
    public PerRoleSetting<BreathLine> Line { get; set; } = new();
}
