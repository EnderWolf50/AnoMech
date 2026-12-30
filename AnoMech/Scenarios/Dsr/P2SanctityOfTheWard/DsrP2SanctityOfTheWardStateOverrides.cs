namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard;

// User-forced rolls for DsrP2SanctityOfTheWardState; null leaves a field randomized.
public sealed class DsrP2SanctityOfTheWardStateOverrides
{
    // Skips the swords and the gazes.
    public bool? MeteorsOnly { get; set; }

    public Direction? Zephirin { get; set; }
    public bool? Clockwise { get; set; }
    public Direction? Thordan { get; set; }
    // Eighth turns clockwise from Thordan, 2 to 6.
    public int? EyeOffset { get; set; }
    public PerRoleSetting<SwordMark> Sword { get; set; } = new();

    public PerRoleSetting<bool> Meteor { get; set; } = new();
    // The one north and the one south tower 120° apart; false rolls like null.
    public bool? BothMeteorsOnOneSide { get; set; }
}
