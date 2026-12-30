using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea.P2BjCc;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class TeaP2BjCcAiTests
{
    private const int Naur = 0;

    // Whoever holds the first nisis, each letter goes over within the pair.
    [TestCase(Naur, 45f, new[] { MeleeDpsA, MainTank, MeleeDpsB, RegenHealer, PhysRangedDps, OffTank, CasterDps, ShieldHealer })]
    public void NisisPassBetweenFixedPairs(int strat, float after, PartyRole[] pairs)
    {
        foreach (var nisiOnDps in new[] { false, true })
        {
            Dictionary<PartyRole, NisiLetter?> held = [];
            Execute(strat, o => o.NisiOnDps = nisiOnDps, (after, p => held = PerRole.All.ToDictionary(r => r, r => TeaP2BjCcScenario.NisiOf(p.Member(r)!))));
            Assert.Multiple(() =>
            {
                foreach (var pair in pairs.Chunk(2)) Assert.That(held[pair[0]], Is.Not.Null.And.EqualTo(held[pair[1]]), $"{pair[0]} and {pair[1]}");
            });
        }
    }

    // From the Gelid Gaol outwards, both of each Final Judgment on the same spot.
    [TestCase(Naur, new[] { NisiLetter.Alpha, NisiLetter.Gamma, NisiLetter.Beta, NisiLetter.Delta })]
    public void TheLineBehindTheGaolGoesByFinalJudgment(int strat, NisiLetter[] order)
    {
        Dictionary<PartyRole, float> fromTheGaol = [];
        TeaP2BjCcState? state = null;
        Execute(strat, _ => { }, (130.8f, p =>
        {
            state = State(p);
            foreach (var role in PerRole.All) fromTheGaol[role] = Vector3.Distance(p.Member(role)!.Position, state.Objects.GelidGaol!.Position);
        }));
        Assert.That(PerRole.All.OrderBy(r => fromTheGaol[r]).Select(r => state!.Judgment[r]), Is.EqualTo(order.SelectMany(letter => new[] { letter, letter })));
    }

    private static TeaP2BjCcState State(ScenarioProbe p) => p.Game.Catalog.Scenarios.OfType<TeaP2BjCcScenario>().Single().LastState!;

    private static void Execute(int strat, Action<TeaP2BjCcStateOverrides> set, params (float Time, Action<ScenarioProbe> Look)[] looks)
    {
        var run = ScenarioRun.Execute(typeof(TeaP2BjCcScenario), strat, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = looks.Max(l => l.Time) + 1f,
            Overrides = o => set((TeaP2BjCcStateOverrides)o),
            Probe = p =>
            {
                foreach (var (time, look) in looks)
                    if (p.Crossed(time)) look(p);
            },
        });
        Assert.That(run.Passed, run.ToString);
    }
}
