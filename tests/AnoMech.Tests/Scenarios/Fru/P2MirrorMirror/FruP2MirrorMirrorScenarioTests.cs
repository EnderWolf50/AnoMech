using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P2MirrorMirror;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P2MirrorMirror.FruP2MirrorMirrorState;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Pinned: the white mirror south, the red ones north and east.
//
//   MT, OT, M1 and M2 bait the Usurper north of the centre, RH (-3,19.2), SH (3,19.2), R (-1.8,17.5)
//   and C (1.8,17.5) the white mirror. Then MT, M1, M2 and OT stand west to east at the north mirror,
//   C, SH, R and RH at the east one, 28y away. Banish goes off where they stand.
public class FruP2MirrorMirrorScenarioTests
{
    private const int North = 0;
    private const int South = 4;

    private static void Pin(FruP2MirrorMirrorStateOverrides overrides, bool pairs)
    {
        overrides.WhiteMirror = South;
        overrides.FirstRedMirror = North;
        overrides.Pairs = pairs;
    }

    private static NegativeRun<FruP2MirrorMirrorScenario> Mirrors(PartyRole player, bool pairs = true)
        => Negative<FruP2MirrorMirrorScenario>(player).Overrides<FruP2MirrorMirrorStateOverrides>(o => Pin(o, pairs));

    [Test]
    public void AwayFromTheUsurperDiesToHerKick()
        => Mirrors(MeleeDpsA)
            .TeleportAt(KickAt - 0.5f, to: new(0f, 2f))
            .ShouldKill(ActionId.ScytheKick, MeleeDpsA);

    [Test]
    public void UsurperLeftInTheMiddleKicksTheRanged()
        => Mirrors(MainTank)
            .TeleportAt(MirrorsShowAt, to: new(0f, -1f))
            .ShouldKill(ActionId.ScytheKick, RegenHealer, ShieldHealer, PhysRangedDps, CasterDps);

    [Test]
    public void AwayFromTheWhiteMirrorDiesToItsKick()
        => Mirrors(PhysRangedDps)
            .TeleportAt(WhiteKickAt - 0.05f, to: new(-1.8f, 12f))
            .ShouldKill(ActionId.ReflectedScytheKickWhite, PhysRangedDps);

    [Test]
    public void BaitingWhereAnotherConeGoesKillsBoth()
        => Mirrors(PhysRangedDps)
            .TeleportAt(WhiteConesAt - 0.2f, to: new(-3f, 18.8f))
            .ShouldKill(ActionId.HouseOfLightDiamondDust, PhysRangedDps, RegenHealer);

    [Test]
    public void AwayFromTheRedMirrorsDiesToTheirKick()
        => Mirrors(OffTank)
            .TeleportAt(RedKicksAt - 1f, to: new(3f, -12f))
            .ShouldKill(ActionId.ReflectedScytheKickRed, OffTank);

    [Test]
    public void ConeAimedAtTheOtherRedMirrorCatchesItsGroup()
        => Mirrors(MeleeDpsB)
            .TeleportAt(RedConesAt - 0.2f, to: new(2.1f, -17.9f))
            .ShouldKillSomeone(ActionId.HouseOfLightDiamondDust);

    [Test]
    public void PairShortABodyKillsThePartner()
        => Mirrors(MainTank)
            .TeleportAt(BanishAt - 0.2f, to: new(0f, 0f))
            .ShouldKill(ActionId.BanishPairs, MeleeDpsA);

    [Test]
    public void SpreadCirclesOverlappingKillBoth()
        => Mirrors(MainTank, pairs: false)
            .TeleportAt(BanishAt - 0.2f, to: new(-3.3f, -14f))
            .ShouldKill(ActionId.BanishSpread, MainTank, MeleeDpsA);

    [Test]
    public void MirrorsTakeThePickedSpots([Range(0, Spots - 1)] int white, [Range(0, Spots - 1)] int firstRed)
    {
        var overrides = new FruP2MirrorMirrorStateOverrides();
        overrides.PickWhiteMirror(white);
        overrides.PickFirstRedMirror(firstRed);
        var state = new FruP2MirrorMirrorState(new Rng(white * Spots + firstRed), overrides);
        Assert.That(state.RedMirrors, Is.EqualTo(new[] { firstRed, (firstRed + 2) % Spots }), "the pick made last wins");
        Assert.That(state.RedMirrors, Does.Not.Contain(state.WhiteMirror));
        if (firstRed != white && (firstRed + 2) % Spots != white) Assert.That(state.WhiteMirror, Is.EqualTo(white));
    }

    [Test]
    public void EveryLayoutComesUp()
    {
        var layouts = Enumerable.Range(0, 2000)
            .Select(seed => new FruP2MirrorMirrorState(new Rng(seed), new FruP2MirrorMirrorStateOverrides()))
            .Select(state => (state.WhiteMirror, state.RedMirrors[0]))
            .ToHashSet();
        Assert.That(layouts, Has.Count.EqualTo(Spots * 6));
    }
}
