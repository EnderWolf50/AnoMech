using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P3UltimateRelativity;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class FruP3UltimateRelativityTwAiTests
{
    private static readonly int Taiwan = new FruP3UltimateRelativityScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is FruP3UltimateRelativityTwAi)
        .index;

    private static readonly Dictionary<PartyRole, RelativityDebuff> Debuffs = new()
    {
        [MeleeDpsA] = RelativityDebuff.ShortDps,
        [MeleeDpsB] = RelativityDebuff.ShortDps,
        [PhysRangedDps] = RelativityDebuff.MediumDps,
        [CasterDps] = RelativityDebuff.LongDps,
        [MainTank] = RelativityDebuff.LongSupport,
        [OffTank] = RelativityDebuff.LongSupport,
        [RegenHealer] = RelativityDebuff.MediumSupport,
        [ShieldHealer] = RelativityDebuff.ShortSupport,
    };

    // The tank or healer with Blizzard shares the first Unholy Darkness; with fire they take it outside.
    [Test]
    public void SupportWithBlizzardStacksInTheMiddle([Values] bool dpsIce, [Range(1, 4)] int seed)
    {
        var distance = float.NaN;
        var run = ScenarioRun.Execute(typeof(FruP3UltimateRelativityScenario), Taiwan, seed, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsA,
            Overrides = o =>
            {
                var overrides = (FruP3UltimateRelativityStateOverrides)o;
                overrides.DpsIce = dpsIce;
                overrides.Debuffs = Debuffs;
            },
            Probe = p =>
            {
                if (p.Crossed(FruP3UltimateRelativityState.FireAt(0) - 0.05f)) distance = p.Member(ShieldHealer)!.Position.Length();
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(distance, dpsIce ? Is.GreaterThan(12f) : Is.LessThan(3f));
    }
}
