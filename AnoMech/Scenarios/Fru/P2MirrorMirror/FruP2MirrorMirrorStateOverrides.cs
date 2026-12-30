namespace AnoMech.Scenarios.Fru.P2MirrorMirror;

// User-forced rolls for FruP2MirrorMirrorState; null leaves a field randomized.
public sealed class FruP2MirrorMirrorStateOverrides
{
    // Clock spots from north.
    public int? WhiteMirror { get; set; }
    // The counterclockwise one; the other is a quarter turn clockwise of it.
    public int? FirstRedMirror { get; set; }
    public bool? Pairs { get; set; }

    // No red mirror shares the white one's spot, so the pick made last wins.
    public void PickWhiteMirror(int? mirror)
    {
        WhiteMirror = mirror;
        if (Overlap()) FirstRedMirror = null;
    }

    public void PickFirstRedMirror(int? mirror)
    {
        FirstRedMirror = mirror;
        if (Overlap()) WhiteMirror = null;
    }

    private bool Overlap()
        => WhiteMirror is { } white && FirstRedMirror is { } red
           && (white == red || white == FruP2MirrorMirrorState.SecondRedMirror(red));
}
