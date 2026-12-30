using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P5ParadiseRegained;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// First tower south: MT straight north, the healers in the first tower and all four DPS in the
// tower on the side the first wing spares; then the melee cross to the other one round the boss's front,
// and the healers run out behind the safe one.
public class FruP5ParadiseRegainedTwAiTests
{
    private static readonly int Taiwan = new FruP5ParadiseRegainedScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is FruP5ParadiseRegainedTwAi)
        .index;

    [TestCase(false)]
    [TestCase(true)]
    public void AllFourDpsWaitInTheSafeTowerThenTheMeleeCross(bool darkFirst)
    {
        var first = new Dictionary<PartyRole, Vector3>();
        var crossing = new Dictionary<PartyRole, Vector3>();
        var second = new Dictionary<PartyRole, Vector3>();
        var run = ScenarioRun.Execute(typeof(FruP5ParadiseRegainedScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o =>
            {
                var overrides = (FruP5ParadiseRegainedStateOverrides)o;
                overrides.Rotation = 0;
                overrides.EastSecond = true;
                overrides.DarkFirst = darkFirst;
            },
            Probe = p =>
            {
                if (p.Crossed(FruP5ParadiseRegainedState.TowerHitAt(0) - 0.1f)) Capture(p, first);
                if (p.Crossed(17.8f)) Capture(p, crossing);
                if (p.Crossed(FruP5ParadiseRegainedState.TowerHitAt(1) - 0.1f)) Capture(p, second);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);

        var safe = new Vector3(darkFirst ? -6.06f : 6.06f, 0, -3.5f);
        var cleaved = safe with { X = -safe.X };
        Assert.Multiple(() =>
        {
            Assert.That(first[MainTank].X, Is.EqualTo(0f).Within(0.3f));
            Assert.That(first[MainTank].Z, Is.LessThan(0f));
            Assert.That(first[OffTank].Length(), darkFirst ? Is.LessThan(2f) : Is.GreaterThan(15f), "ST nearest for dark, farthest for light");
            foreach (var role in new[] { RegenHealer, ShieldHealer })
                Assert.That(Vector3.Distance(first[role], new(0, 0, 7)), Is.LessThan(3f), $"{role} at {first[role]}");
            foreach (var role in new[] { RegenHealer, ShieldHealer })
                Assert.That(first[role].X * safe.X, Is.GreaterThan(0f), $"{role} on the safe side");
            foreach (var role in new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps })
                Assert.That(Vector3.Distance(first[role], safe), Is.LessThan(3f), $"{role} at {first[role]}");
            foreach (var role in new[] { MeleeDpsA, MeleeDpsB })
                Assert.That(Vector3.Distance(crossing[role], new(0, 0, -6.5f)), Is.LessThan(1f), $"{role} crosses at {crossing[role]}");
            foreach (var role in new[] { RegenHealer, ShieldHealer })
                Assert.That(second[role].Length() > 10f && second[role].X * safe.X > 0 && Vector3.Distance(second[role], safe) > 3.5f, Is.True, $"{role} behind the safe tower at {second[role]}");
            foreach (var role in new[] { MeleeDpsA, MeleeDpsB })
                Assert.That(Vector3.Distance(second[role], cleaved), Is.LessThan(3f), $"{role} at {second[role]}");
            foreach (var role in new[] { PhysRangedDps, CasterDps })
                Assert.That(Vector3.Distance(second[role], safe), Is.LessThan(3f), $"{role} at {second[role]}");
        });
    }

    private static void Capture(ScenarioProbe probe, Dictionary<PartyRole, Vector3> into)
    {
        foreach (var role in PerRole.All)
            if (probe.Member(role) is { } member)
                into[role] = member.Position;
    }
}
