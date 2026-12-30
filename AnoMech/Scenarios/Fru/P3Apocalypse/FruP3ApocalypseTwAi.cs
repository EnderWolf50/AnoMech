namespace AnoMech.Scenarios.Fru.P3Apocalypse;

public sealed class FruP3ApocalypseTwSafeSpotAi : FruP3ApocalypseJpAi
{
    public override string Name => "JP · Mana · by the safe spot";
    public override string Group => "TW";

    protected override int TankHealerSafeSpoke => OnTankHealerMarkers(FirstSafeSpoke);
}

public sealed class FruP3ApocalypseTwLightAi : FruP3ApocalypseJpAi
{
    public override string Name => "JP · Mana · by the first light";
    public override string Group => "TW";
}
