using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr.P7AkhMornsEdge;

// User-forced rolls for DsrP7AkhMornsEdgeState; null leaves a field randomized.
public sealed class DsrP7AkhMornsEdgeStateOverrides
{
    // 1 to 3; null plays all three in a row.
    public int? Round { get; set; }
    public bool? FlamesOfAscalon { get; set; }
    // The tank who takes the back tower alone in the second; the other one does in the third.
    public PartyRole? SecondInvulnerable { get; set; }
}
