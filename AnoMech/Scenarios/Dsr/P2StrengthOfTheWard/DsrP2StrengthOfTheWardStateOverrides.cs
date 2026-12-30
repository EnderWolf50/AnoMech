namespace AnoMech.Scenarios.Dsr.P2StrengthOfTheWard;

// User-forced rolls for DsrP2StrengthOfTheWardState; null leaves a field randomized.
public sealed class DsrP2StrengthOfTheWardStateOverrides
{
    // One of DsrP2StrengthOfTheWardState.Lines.
    public Direction? SafeLine { get; set; }
    public Direction? Guerrique { get; set; }
    public Direction? Thordan { get; set; }

    // A tank's pick does nothing.
    public PerRoleSetting<StrengthMarker> Marker { get; set; } = new();
}
