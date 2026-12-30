namespace AnoMech.Scenarios.Fru.P1UtopianSky;

// User-forced rolls for FruP1UtopianSkyState; null leaves a field randomized.
public sealed class FruP1UtopianSkyStateOverrides
{
    public bool? Fire { get; set; }
    // Clockwise from the north-south lane.
    public int? SafeLane { get; set; }
    // An image that raises its hand, clockwise from north.
    public int? RaisedImage { get; set; }

    // An image on the safe lane never raises its hand.
    public bool AllowsSafeLane(int lane) => RaisedImage % FruP1UtopianSkyState.Lanes != lane;
    public bool AllowsRaisedImage(int image) => SafeLane != image % FruP1UtopianSkyState.Lanes;
}
