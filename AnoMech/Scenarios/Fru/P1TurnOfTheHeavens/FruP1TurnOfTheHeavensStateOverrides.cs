using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P1TurnOfTheHeavens;

// User-forced rolls for FruP1TurnOfTheHeavensState; null leaves a field randomized.
public sealed class FruP1TurnOfTheHeavensStateOverrides
{
    public bool? Pairs { get; set; }
    public bool? Fire { get; set; }
    public bool? SafeEast { get; set; }
    public bool? PlayerTethered { get; set; }

    // Headless runs pin the two tethered.
    internal PartyRole[]? Tethered { get; set; }
}
