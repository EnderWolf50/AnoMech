namespace AnoMech.Scenarios.Fru.P3Apocalypse;

public sealed class FruP3ApocalypseTwSafeSpotAi : FruP3ApocalypseJpAi
{
    public override string Name => "Safe spot reference";
    public override string Group => "TW";

    protected override int TankHealerSafeSpoke => OnTankHealerMarkers(FirstSafeSpoke);
}

public sealed class FruP3ApocalypseTwLightAi : FruP3ApocalypseJpAi
{
    public override string Name => "Apocalypse reference";
    public override string Group => "TW";
}
