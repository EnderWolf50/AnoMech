using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.P2BjCc;

public sealed class TeaP2BjCcAi : TeaP2BjCcBaseAi
{
    public override string Name => "NAUR";
    public override string? Group => "NA";

    private static readonly Vector2 D = new(-13.75f, 0f);
    private static readonly Vector2 B = new(13.75f, -8.25f);
    private static readonly Vector2 MainTankNorth = new(0f, -17f);
    private static readonly Vector2 MainTankBehindBruteJustice = new(0f, -14.8f);
    private static readonly Vector2 EastOfTheMainTank = new(3.8f, 1.2f);
    private static readonly Vector2 WestOfTheMainTank = new(-3.8f, 1f);
    private static readonly Vector2 MainTankIceSpot = new(-11.5f, -11.7f);
    private static readonly Vector2 OffTankIceSpot = new(-12.6f, 9.1f);
    private static readonly Vector2 OffTankOutOfTheMinefield = new(-9f, 12.2f);
    private static readonly Vector2 OffTankMinefieldSpot = new(-2.8f, 12.2f);
    private static readonly Vector2 RangedMinefieldSpot = new(1.4f, 12.4f);
    private static readonly Vector2 OffTankPastTheMines = new(1.8f, 11.1f);
    private static readonly Vector2 NorthOfTheMines = new(1.6f, 2.5f);
    private static readonly Vector2 MainTankPullsBruteJusticeBack = new(5.5f, -10.5f);
    private static readonly Vector2 AloneWithWaterResistanceDown = new(9f, 6.2f);
    private static readonly Vector2 SuperJumpBait = new(17.5f, 0f);

    private static readonly float[][] WallBearings =
    [
        [46.5f, 219.7f, 270f, 90f, 58.6f, 35.4f, 230.4f, 133.3f],
        [350f, 171f, 286f, 108f, 8f, 333f, 244f, 138f],
        [0.3f, 180.6f, 321.3f, 122.8f, 17.5f, 346.8f, 222f, 148.7f],
        [12f, 195f, 266f, 77f, 28f, 359f, 225f, 133f],
    ];

    protected override void Plan()
    {
        TakeClockSpots();
        DodgeChakramsAndHawkBlasters();
        PassFirst();
        StackFirst();
        BaitMissilesAndMinefields();
        SplitForEnumerationsAndIce();
        SetOffMinesAndPassSecond();
        StackSecond();
        BreakTheShield();
        PassThird();
        StackThird();
        LineUpBehindTheGaol();
        FinishTheRobots();
    }

    private static Vector2 ClockSpot(PartyRole role) => role switch
    {
        MainTank => new(0f, -3.2f),
        OffTank => new(0f, 3.4f),
        RegenHealer => new(-3f, 0f),
        ShieldHealer => new(3f, 0f),
        MeleeDpsA => new(2.3f, -2f),
        MeleeDpsB => new(-2.5f, -2.5f),
        PhysRangedDps => new(-2.1f, 2.4f),
        _ => new(2.3f, 2.4f),
    };

    private void TakeClockSpots()
    {
        walk.Move(2.5f, role => role.IsTank() ? null : [ClockSpot(role)], spread: 2f);
        walk.Move(6f, MainTank, () => MainTankPullsPastTheCentre);
        walk.Move(6f, OffTank, () => OffTankPullsPastTheCentre);
        walk.Move(9f, role => role.IsTank() ? [ClockSpot(role)] : null);
    }

    private void DodgeChakramsAndHawkBlasters()
    {
        Dictionary<PartyRole, Vector2> wall = [];
        world.Events.Add(25.3f, () => wall = WallSpots(WallBearings[(int)(state.ChakramBearing / 45f)]));
        walk.Move(25.5f, role => [wall[role]], spread: 1.5f);
        walk.Move(32.5f, role => [ClockSpot(role)], spread: 0.8f);
    }

    private static PartyRole SupportOf(PartyRole dps) => dps switch
    {
        MeleeDpsA => MainTank,
        MeleeDpsB => RegenHealer,
        PhysRangedDps => OffTank,
        _ => ShieldHealer,
    };

    private void PassFirst()
    {
        foreach (var dps in Dps) walk.Pass(39.4f, dps, () => SupportOf(dps), until: 45f, spread: 1.2f);
    }

    private void StackFirst()
    {
        walk.Move(41.4f, OffTank, () => FirstStackSpot(OffTank), spread: 0.2f);
        walk.Move(42.2f, role => role == OffTank ? null : [FirstStackSpot(role)], spread: 0.8f);
        walk.Move(45.9f, OffTank, BesideCruiseChaser);
        walk.Move(49f, OffTank, () => new(-2.6f, 18f));
        walk.Shun(D, 8.5f, 57.4f, 71f);
        walk.Move(54.4f, LeaveTheFirstStacks, spread: 0.8f);
    }

    private Vector2 FirstStackSpot(PartyRole role)
    {
        if (Has(role, StatusId.CompressedWater)) return D;
        if (Has(role, StatusId.CompressedLightning)) return MainTankNorth + (role == MeleeDpsB ? WestOfTheMainTank : EastOfTheMainTank);
        return role switch
        {
            MainTank => MainTankNorth,
            OffTank => new(-2f, 17.5f),
            RegenHealer => new(-12.5f, -4.5f),
            ShieldHealer => new(-9f, -1f),
            MeleeDpsA => new(1.8f, -4.7f),
            MeleeDpsB => new(-2.2f, -5.1f),
            PhysRangedDps => new(-13.6f, 3.4f),
            _ => new(-10.5f, 4f),
        };
    }

    private Vector2 BesideCruiseChaser()
        => state.Objects.CruiseChaser is { } cruiseChaser
            ? Flat(cruiseChaser.Position) + new Vector2(System.MathF.Cos(cruiseChaser.Rotation), -System.MathF.Sin(cruiseChaser.Rotation)) * 4.5f
            : new(4.5f, 9f);

    private Vector2[]? LeaveTheFirstStacks(PartyRole role) => role switch
    {
        MeleeDpsA => [new(1.8f, -4.7f)],
        MeleeDpsB => [new(-2.2f, -5.1f)],
        RegenHealer => [new(-2.6f, -2.3f)],
        ShieldHealer => [new(-2.5f, 2.2f), new(5.6f, -1.2f)],
        PhysRangedDps when Has(role, StatusId.LightningResistanceDownII) => [new(9.5f, -11f), new(9.5f, 9f), new(1.6f, 18.3f)],
        PhysRangedDps => [new(1.6f, 18.3f)],
        CasterDps when Has(role, StatusId.LightningResistanceDownII) => [new(8.5f, -8f), new(7.3f, -3.6f)],
        CasterDps => [new(1.5f, 4.5f), new(7.3f, -3.6f)],
        _ => null,
    };

    private void BaitMissilesAndMinefields()
    {
        walk.Move(62f, OffTank, () => OffTankMinefieldSpot, spread: 0.3f, sprint: true);
        walk.Move(62f, PhysRangedDps, () => RangedMinefieldSpot, spread: 0.3f, sprint: true);
        walk.Move(64f, OffTank, () => state.IceTank == OffTank ? OffTankIceSpot : OffTankOutOfTheMinefield);
    }

    private bool MeleeOrRangedBothEnumerate()
        => state.Enumerations.All(r => r is MeleeDpsA or MeleeDpsB) || state.Enumerations.All(r => r is PhysRangedDps or CasterDps);

    private void SplitForEnumerationsAndIce()
    {
        walk.Move(64.2f, role => role switch
        {
            MainTank when state.IceTank == MainTank => [MainTankIceSpot],
            MeleeDpsA => MeleeOrRangedBothEnumerate() ? [new(9.5f, -6.5f), new(9.6f, -2f)] : [new(0.3f, -5.2f)],
            PhysRangedDps => [MeleeOrRangedBothEnumerate() ? new(0.3f, -5.2f) : new(7.9f, -0.4f)],
            _ => null,
        });
    }

    private void SetOffMinesAndPassSecond()
    {
        walk.Move(69.1f, role => role switch
        {
            OffTank => [OffTankMinefieldSpot, RangedMinefieldSpot, OffTankPastTheMines],
            MainTank when state.IceTank == MainTank => [MainTankPullsBruteJusticeBack, MainTankNorth],
            _ => null,
        }, sprint: true);
        walk.Move(69.5f, PhysRangedDps, () => NorthOfTheMines);
        walk.Pass(70f, MeleeDpsA, () => MainTank, until: 76f);
        walk.Pass(70.3f, CasterDps, () => ShieldHealer, until: 76f);
        walk.Pass(70.5f, MeleeDpsB, () => RegenHealer, until: 76f);
        walk.Pass(71.3f, PhysRangedDps, () => OffTank, until: 76f);
    }

    private void StackSecond()
    {
        walk.Move(76.5f, role => role switch
        {
            OffTank => [BesideCruiseChaserFacingNorthEast()],
            MainTank => null,
            _ => [SecondStackSpot(role)],
        }, spread: 1f);
        walk.Shun(B, 8.5f, 87.2f, 93f);
    }

    private Vector2 SecondStackSpot(PartyRole role)
    {
        if (Has(role, StatusId.CompressedWater)) return B;
        var iceNorthWest = state.IceTank == MainTank;
        return role switch
        {
            MeleeDpsA => iceNorthWest ? new(-2f, -4.2f) : new(-5f, -7f),
            MeleeDpsB => iceNorthWest ? new(0.3f, -5.6f) : new(-2.4f, -5.1f),
            PhysRangedDps => new(14.8f, -4.8f),
            CasterDps => new(12.4f, -3.4f),
            _ => role == state.FirstWater ? MainTankNorth + new Vector2(4f, 0.9f) : new(10f, -5.6f),
        };
    }

    private Vector2 BesideCruiseChaserFacingNorthEast()
        => state.Objects.CruiseChaser is { } cruiseChaser ? Flat(cruiseChaser.Position) + OnCompass(40f, 5f) : new(1.1f, 7.2f);

    private void BreakTheShield()
    {
        walk.Move(84.1f, role => role switch
        {
            RegenHealer or ShieldHealer => [Has(role, StatusId.CompressedLightning) ? new(1.8f, -2f) : new(0.5f, 1.5f)],
            PhysRangedDps => [new(13.2f, 1.5f), FacingTheShield(20f, 6.8f)],
            CasterDps => [new(10.4f, -0.6f), FacingTheShield(-20f, 4.2f)],
            _ => null,
        }, spread: 0.6f);
        walk.Move(88.2f, MainTank, FlarethrowerBaitSpot);
        walk.Move(93.6f, MainTank, () => MainTankBehindBruteJustice, spread: 1f);
    }

    private Vector2 FacingTheShield(float degrees, float distance)
        => BesideCruiseChaserFacingNorthEast() + OnCompass(40f + degrees, distance);

    private Vector2 FlarethrowerBaitSpot()
    {
        if (state.Objects.BruteJustice is not { } bruteJustice) return new(1.1f, -10.4f);
        var toTornado = B - Flat(bruteJustice.Position);
        var bearing = float.RadiansToDegrees(System.MathF.Atan2(toTornado.X, -toTornado.Y));
        return Flat(bruteJustice.Position) + OnCompass(bearing - 10f, 1.1f);
    }

    private void PassThird()
    {
        foreach (var dps in Dps) walk.Pass(97.5f, dps, () => SupportOfTheThirdPass(dps), until: 106f, spread: 1.5f);
    }

    private void StackThird()
    {
        walk.Move(104.4f, ThirdStackSpots, spread: 1f);
        walk.Shun(B, 8.5f, 117f, 134f);
    }

    private Vector2[]? ThirdStackSpots(PartyRole role)
    {
        if (role == OffTank) return [D + new Vector2(-3.2f, 8.2f), D + new Vector2(-4.9f, -2.5f), D + new Vector2(-3.6f, -7.6f)];
        if (Has(role, StatusId.CompressedWater)) return [B];
        if (Has(role, StatusId.CompressedLightning)) return [AloneWithWaterResistanceDown + new Vector2(-3f, 2.4f)];
        if (Has(role, StatusId.WaterResistanceDownII)) return [AloneWithWaterResistanceDown];
        return role switch
        {
            MainTank => null,
            MeleeDpsA => [new(7.5f, -11.5f)],
            MeleeDpsB => [new(7f, -7.7f)],
            PhysRangedDps => [new(14.9f, -4.6f)],
            CasterDps => [new(11.8f, -3f)],
            _ => [new(8.8f, -4.9f)],
        };
    }

    private Vector2 LineSlot(PartyRole role) => D + new Vector2(state.Judgment[role] switch
    {
        NisiLetter.Alpha => 3.2f,
        NisiLetter.Gamma => 6.6f,
        NisiLetter.Beta => 10f,
        _ => 13.4f,
    }, 0f);

    private Vector2 BesideTheLineSlot(PartyRole role) => LineSlot(role) + new Vector2(0f, role is MainTank or OffTank or MeleeDpsA or MeleeDpsB ? -3.4f : 3.4f);

    private Vector2[] LineUp(PartyRole role) => HoldsOwnJudgment(role) ? [BesideTheLineSlot(role), LineSlot(role)] : [BesideTheLineSlot(role)];

    private void LineUpBehindTheGaol()
    {
        walk.Move(114.2f, role => role == OffTank ? null : LineUp(role), spread: 1f);
        walk.Move(125.5f, role => role == OffTank ? LineUp(role) : null);
        foreach (var role in PerRole.All)
            walk.Pass(127f, role, () => HoldsOwnJudgment(role) ? null : JudgmentPartner(role), until: 133f, spread: 1f);
        walk.Move(128f, role => [LineSlot(role)], spread: 0f);
    }

    private void FinishTheRobots()
    {
        walk.Move(135.6f, role =>
        [
            role switch
            {
                MainTank => new(-15.1f, -4.9f),
                OffTank => new(-15.4f, -3.9f),
                RegenHealer => new(-9.1f, 7.2f),
                ShieldHealer => new(-7.2f, -1.7f),
                MeleeDpsA => new(-7.2f, 3.1f),
                MeleeDpsB => new(-6.3f, 0.2f),
                PhysRangedDps => new(-3.5f, 1.5f),
                _ => new(-8.4f, 5.4f),
            },
        ], spread: 2f);
        walk.Move(149f, PhysRangedDps, () => SuperJumpBait, spread: 1f);
        walk.Move(155f, role => role switch
        {
            RegenHealer => [new(-12.8f, 3.7f)],
            ShieldHealer => [new(-15.5f, 4.1f)],
            MeleeDpsA => [new(-12.8f, 1f)],
            MeleeDpsB => [new(-11.2f, 3.1f)],
            CasterDps => [new(-14.6f, 3.4f)],
            _ => null,
        }, spread: 1f);
        walk.Move(159.2f, PhysRangedDps, () => new(17.4f, -4.6f), spread: 0.3f);
    }
}
