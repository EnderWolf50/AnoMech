using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea.I2TemporalStasis;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class TeaI2TemporalStasisAiTests
{
    private const int Naur = 0;
    private const int Caviar = 1;

    private const float TimeStops = 16.7f;

    // Room for the bots' jitter, up to 0.3y on each axis.
    private const float Tolerance = 0.43f;

    // Restraining Order goes by role, whoever stood further west; the rest goes by east and west and
    // not by which robot stands there, but for Aggravated Assault, always behind Brute Justice.
    [Test]
    public void CaviarTakesSpotsByRoleAndSide([Values] StasisDebuff debuff, [Values] PartyRole role, [Values] bool bruteJusticeEast)
    {
        var dps = role.IsDps();
        var expected = debuff switch
        {
            StasisDebuff.None => new Vector2(-6f, dps ? 1.8f : -1.4f),
            StasisDebuff.HouseArrest => new Vector2(6f, dps ? 1.8f : -1.4f),
            StasisDebuff.AggravatedAssault => new Vector2(bruteJusticeEast ? 18.6f : -18.6f, dps ? 0.5f : -0.5f),
            _ => new Vector2(dps ? bruteJusticeEast ? 18.6f : 15f : bruteJusticeEast ? -14f : -18.6f, 0f),
        };
        var at = AsTimeStops(Caviar, bruteJusticeEast, (role, debuff))[role];
        Assert.That(Vector2.Distance(at, expected), Is.LessThan(Tolerance), $"{at}");
    }

    // M1 and R both start further west than OT, so NAUR sends the DPS west where Caviar never does.
    [TestCase(Naur, MeleeDpsA, -1f)]
    [TestCase(Naur, PhysRangedDps, -1f)]
    [TestCase(Caviar, MeleeDpsA, 1f)]
    [TestCase(Caviar, PhysRangedDps, 1f)]
    public void OnlyNaurLetsTheStartingSideDecideRestrainingOrder(int strat, PartyRole dps, float side)
    {
        var at = AsTimeStops(strat, bruteJusticeEast: true, (OffTank, StasisDebuff.RestrainingOrder), (dps, StasisDebuff.RestrainingOrder));
        Assert.Multiple(() =>
        {
            Assert.That(MathF.Sign(at[dps].X), Is.EqualTo(side));
            Assert.That(MathF.Sign(at[OffTank].X), Is.EqualTo(-side));
        });
    }

    private static Dictionary<PartyRole, Vector2> AsTimeStops(int strat, bool bruteJusticeEast, params (PartyRole Role, StasisDebuff Debuff)[] forced)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(TeaI2TemporalStasisScenario), strat, Random.Shared.Next(), new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var overrides = (TeaI2TemporalStasisStateOverrides)o;
                overrides.BruteJusticeEast = bruteJusticeEast;
                foreach (var (role, debuff) in forced) overrides.Debuff[role] = debuff;
            },
            Probe = p =>
            {
                if (!p.Crossed(TimeStops)) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role)!.Position is var position) at[role] = new(position.X, position.Z);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return at;
    }
}
