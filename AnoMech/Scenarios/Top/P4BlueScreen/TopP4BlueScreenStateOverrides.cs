namespace AnoMech.Scenarios.Top.P4BlueScreen;

// null = random.
public sealed class TopP4BlueScreenStateOverrides
{
    // Whether each of the three Wave Cannons puts a line stack on this player.
    public PerRoleSetting<bool> Stack { get; set; } = new();
}
