using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tea.I2TemporalStasis;

public sealed class TeaI2TemporalStasisTwAi : TeaI2TemporalStasisAi
{
    public override string Name => "Caviar";
    public override string Group => "TW";

    private const float TanksAndHealersNearCruiseChaserX = -14f;
    private const float DpsNearCruiseChaserX = 15f;

    protected override Vector2 RestrainingOrderSpot(PartyRole role)
    {
        if (role.IsDps()) return new(state.BruteJusticeEast ? WallX : DpsNearCruiseChaserX, 0f);
        return new(state.BruteJusticeEast ? TanksAndHealersNearCruiseChaserX : -WallX, 0f);
    }
}
