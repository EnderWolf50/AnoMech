using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P1FallOfFaith;

// The first four index the tethers in the order they go out.
public enum FallOfFaithTether { First, Second, Third, Fourth, None }

// User-forced rolls for FruP1FallOfFaithState; null leaves a field randomized.
public sealed class FruP1FallOfFaithStateOverrides
{
    public FallOfFaithTether? PlayerTether { get; set; }
    // Per tether, in the order they go out.
    public bool?[] Fire { get; set; } = new bool?[FruP1FallOfFaithState.Tethers];

    // Headless runs pin the four tethered.
    internal PartyRole[]? Tethered { get; set; }
}
