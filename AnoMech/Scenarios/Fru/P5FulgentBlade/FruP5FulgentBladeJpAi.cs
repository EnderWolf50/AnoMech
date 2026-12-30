using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Fru.P5FulgentBlade;

public class FruP5FulgentBladeJpAi : IScenarioAi<FruP5FulgentBladeState>
{
    public virtual string Name => "JP · Mana";
    public virtual string Group => "JP";

    public void Run(FruP5FulgentBladeState state, SimWorld world) => new FruP5FulgentBladeAi().Run(state, world);
}
