using System.Collections.Generic;
using System.Numerics;

namespace AnoMech.Scenarios.Top.P3Monitors;

public sealed class TopP3MonitorsTwFixedAi : TopP3MonitorsTwAi
{
    public override string Name => "Moogle Fixed: line up H1 MT ST D1-D4 H2; monitors 2 and 3 always west, 2 and 3 of the others always east";

    protected override IReadOnlyList<Vector2> MonitorSpots()
        => [.. MirroredWhen(!OmegaFiresWest, new Vector2(5.5f, -17.8f)), new(-15.6f, -6.2f), new(-15.3f, 6.3f)];

    protected override IReadOnlyList<Vector2> OtherSpots()
        => [.. MirroredWhen(!OmegaFiresWest, new Vector2(1.2f, -9.4f)), new(9.2f, 0f), new(18.5f, 0f), .. MirroredWhen(!OmegaFiresWest, new(1.1f, 9f), new(1.6f, 18.3f))];
}
