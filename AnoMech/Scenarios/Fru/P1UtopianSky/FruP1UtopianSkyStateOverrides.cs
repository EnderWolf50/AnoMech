namespace AnoMech.Scenarios.Fru.P1UtopianSky;

// User-forced rolls for FruP1UtopianSkyState; null leaves a field randomized.
public sealed class FruP1UtopianSkyStateOverrides
{
    public bool? Fire { get; set; }
    // Clockwise from the north-south lane.
    public int? SafeLane { get; set; }
    // An image that raises its hand, clockwise from north.
    public int? RaisedImage { get; set; }

    // An image on the safe lane never raises its hand, so the later pick drops the other.
    public void PickSafeLane(int? lane)
    {
        SafeLane = lane;
        if (RaisedImage % FruP1UtopianSkyState.Lanes == lane) RaisedImage = null;
    }

    public void PickRaisedImage(int? image)
    {
        RaisedImage = image;
        if (image % FruP1UtopianSkyState.Lanes == SafeLane) SafeLane = null;
    }
}
