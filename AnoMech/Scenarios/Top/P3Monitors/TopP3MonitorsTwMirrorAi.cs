using System.Collections.Generic;
using System.Numerics;

namespace AnoMech.Scenarios.Top.P3Monitors;

public sealed class TopP3MonitorsTwMirrorAi : TopP3MonitorsTwAi
{
    public override string Name => "Moogle Mirror: line up H1 MT ST D1-D4 H2; monitors across from Omega's side, all spots mirrored with it";

    protected override IReadOnlyList<Vector2> MonitorSpots() => MirroredWhen(!OmegaFiresWest, new(7f, -16.1f), new(15f, -6.2f), new(14.8f, 6.4f));

    protected override IReadOnlyList<Vector2> OtherSpots()
        => MirroredWhen(!OmegaFiresWest, new(0.7f, -9.4f), new(-3.5f, -0.2f), new(-16.2f, 0f), new(1.1f, 9f), new(1.5f, 18.2f));
}
