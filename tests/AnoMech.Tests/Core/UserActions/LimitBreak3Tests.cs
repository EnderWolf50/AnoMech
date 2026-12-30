using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.UltimaOrbs;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class LimitBreak3Tests
{
    [Test]
    public void EveryPresetJobHasTheLimitBreakOfItsSeat()
    {
        FakeGame.Install();
        foreach (var role in PerRole.All)
            Assert.That(LimitBreak3.KindOf(LimitBreakHandler.ActionId(PartyPresets.Standard[(int)role].ClassJob, 3)), Is.EqualTo(LimitBreak3.KindOf(role)), role.ToString());
    }

    // Every combat job, base classes aside: 19 PLD to 42 PCT.
    [Test]
    public void EveryJobsLimitBreakHasAKind()
    {
        FakeGame.Install();
        foreach (var job in Enumerable.Range(19, 24).Where(j => j is not (26 or 29 or 36)))
            Assert.That(LimitBreak3.KindOf(LimitBreakHandler.ActionId((uint)job, 3)), Is.Not.Null, $"job {job}");
    }

    [TestCase(CasterDps, 3.97f)]
    [TestCase(PhysRangedDps, 3.97f)]
    [TestCase(MeleeDpsA, 3.97f)]
    [TestCase(RegenHealer, 1.47f)]
    [TestCase(MainTank, 0f)]
    public void ALimitBreakSpendsTheGaugeAsItLands(PartyRole role, float landsAfter)
    {
        const float Pressed = 1f;
        float? spentAt = null;
        ScenarioRun.Execute(typeof(UltimaOrbsScenario), 0, 1, new ScenarioRunOptions
        {
            StopAt = 6f,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.Crossed(Pressed))
                {
                    p.World.Party.LimitBreak.Set(3f);
                    p.World.Party.UseLimitBreak3(role, Vector3.Zero);
                }
                if (p.Time > Pressed && p.World.Party.LimitBreak.FilledBars == 0) spentAt ??= p.Time;
            },
        });
        Assert.That(spentAt, Is.EqualTo(Pressed + landsAfter).Within(0.06f));
    }

    [Test]
    public void AGaugeFillsUpToThreeBars()
    {
        FakeGame.Install();
        var gauge = SimPartyGauge();
        gauge.Set(1.5f);
        gauge.Add(0.6f);
        Assert.That(gauge.FilledBars, Is.EqualTo(2));
        gauge.Add(5f);
        Assert.That(gauge.FilledBars, Is.EqualTo(3));
    }

    private static LimitBreakGauge SimPartyGauge() => new SimParty().LimitBreak;
}
