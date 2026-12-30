using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.P2BjCc;

public sealed class TeaP2BjCcTwAi : TeaP2BjCcBaseAi
{
    public override string Name => "Caviar";
    public override string? Group => "TW";

    private static readonly Vector2 WestStack = new(-13.8f, 0f);
    private static readonly Vector2 EastStack = new(17.5f, 0f);
    private static readonly Vector2 OffTankSpinCrusherBait = new(0f, 17.7f);
    private static readonly Vector2 BehindCruiseChaser = new(0.8f, 8.8f);
    private static readonly Vector2 MainTankWest = new(-9.2f, -13f);
    private static readonly Vector2 OffTankWest = new(-11.4f, 12f);
    private static readonly Vector2 RangedMinefieldSpot = new(9.4f, 14.3f);
    private static readonly Vector2 CasterMinefieldSpot = new(5.9f, 16.9f);
    private static readonly Vector2 MainTankIceSpot = new(-13.6f, -9.6f);
    private static readonly Vector2 OffTankIceSpot = new(-13.4f, 8.9f);
    private static readonly Vector2 OffTankPastTheMines = new(1.8f, 9.8f);
    private static readonly Vector2 OffTankBesideTheGaol = new(-16.8f, 1.1f);
    private static readonly Vector2 SuperJumpBait = new(16.3f, 1.6f);

    private static readonly float[][] WallBearings =
    [
        [38f, 140f, 263f, 87f, 50f, 238f, 307f, 101f],
        [336f, 161f, 283f, 105f, 0f, 181f, 314f, 145f],
        [0f, 180f, 232f, 134f, 15f, 197f, 328f, 169f],
        [9f, 193f, 252f, 62f, 27f, 212f, 274f, 80f],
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
        MainTank => new(0f, -3.4f),
        OffTank => new(0f, 3.5f),
        RegenHealer => new(-3.6f, 0f),
        ShieldHealer => new(3.5f, 0f),
        MeleeDpsA => new(2.5f, -2.5f),
        MeleeDpsB => new(-2.6f, 2.8f),
        PhysRangedDps => new(-2.5f, -2.4f),
        _ => new(2.8f, 2.8f),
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

    private void PassFirst()
    {
        walk.Pass(39.4f, MeleeDpsA, () => MainTank, until: 45f, spread: 0.8f);
        walk.Pass(39.4f, PhysRangedDps, () => RegenHealer, until: 45f, spread: 0.8f);
        walk.Pass(39.6f, CasterDps, () => ShieldHealer, until: 45f, spread: 0.8f);
        walk.Move(41.4f, OffTank, () => OffTankSpinCrusherBait, spread: 0.2f);
        walk.Move(45.9f, OffTank, () => BehindCruiseChaser);
        walk.Pass(47.2f, MeleeDpsB, () => OffTank, until: 51f);
    }

    private void StackFirst()
    {
        walk.Move(41.6f, MainTank, () => new(-12.4f, -7f), spread: 0.2f);
        walk.Move(42.4f, role => role.IsTank() || role == MeleeDpsB ? null : [FirstStackSpot(role)], spread: 0.8f);
        walk.Move(45.5f, role => role == MainTank ? [new(-12.5f, -10.8f), MainTankWest] : null);
        walk.Move(49f, role => role switch
        {
            OffTank => [OffTankWest],
            MeleeDpsB => [FirstStackSpot(role)],
            _ => null,
        });
        walk.Shun(WestStack, 8.5f, 57.4f, 71f);
    }

    private Vector2 FirstStackSpot(PartyRole role)
    {
        if (Has(role, StatusId.CompressedWater)) return WestStack;
        var lightning = Has(role, StatusId.CompressedLightning);
        return role switch
        {
            RegenHealer => new(0.5f, -2.3f),
            ShieldHealer => new(1.5f, 0.5f),
            MeleeDpsA => lightning ? new(0.2f, -5.2f) : new(-11.3f, -4f),
            MeleeDpsB => lightning ? new(3.2f, 3.2f) : new(2.5f, 10f),
            PhysRangedDps => lightning ? new(4.2f, -1f) : new(-11.4f, 0f),
            _ => lightning ? new(4.2f, -0.6f) : new(-10.6f, 3f),
        };
    }

    private void BaitMissilesAndMinefields()
    {
        walk.Move(54.3f, role => role switch
        {
            RegenHealer => [new(0f, -2.5f)],
            ShieldHealer => [new(0f, 2.5f)],
            MeleeDpsA => [new(-0.3f, -6.9f)],
            MeleeDpsB => [new(-1f, 6.6f)],
            PhysRangedDps => [new(14f, 10.7f)],
            CasterDps => [new(0f, 18.6f)],
            _ => null,
        }, spread: 0.8f);
        walk.Move(62f, PhysRangedDps, () => RangedMinefieldSpot, spread: 0.3f);
        walk.Move(62f, CasterDps, () => CasterMinefieldSpot, spread: 0.3f);
    }

    private bool RangedSwapCircles() => state.Enumerations.Contains(MeleeDpsA) == state.Enumerations.Contains(PhysRangedDps);

    private void SplitForEnumerationsAndIce()
    {
        walk.Move(63.75f, role => role switch
        {
            PhysRangedDps => [RangedSwapCircles() ? new(2.3f, 5.1f) : new(2.6f, -4.2f)],
            CasterDps => [RangedSwapCircles() ? new(1.9f, -4.5f) : new(1.5f, 5.3f)],
            _ => null,
        }, spread: 0.2f, sprint: true);
        walk.Move(64.2f, role => role switch
        {
            MainTank when state.IceTank == MainTank => [MainTankIceSpot],
            OffTank when state.IceTank == OffTank => [OffTankIceSpot],
            _ => null,
        });
    }

    private void SetOffMinesAndPassSecond()
    {
        walk.Move(69.1f, OffTank, () => new(1f, 12.9f), spread: 0.2f, sprint: true);
        walk.Move(70.4f, role => role == OffTank ? [new(1f, 12.9f), CasterMinefieldSpot, RangedMinefieldSpot, OffTankPastTheMines] : null, spread: 0.2f, sprint: true);
        walk.Move(69.5f, MeleeDpsA, () => new(-0.2f, -8.8f));
        walk.Move(69.7f, MainTank, () => new(-0.2f, -11.4f));
        walk.Pass(69.8f, PhysRangedDps, () => RangedSwapCircles() ? ShieldHealer : RegenHealer, until: 76f);
        walk.Pass(69.8f, CasterDps, () => RangedSwapCircles() ? RegenHealer : ShieldHealer, until: 76f);
        walk.Pass(71.5f, MeleeDpsA, () => MainTank, until: 76f);
        walk.Pass(74.2f, MeleeDpsB, () => OffTank, until: 80f);
    }

    private void WaterHolderGoesEastFirst(float time)
        => walk.Move(time, role => Has(role, StatusId.CompressedWater) ? [EastStack] : null, spread: 0f);

    private void StackSecond()
    {
        walk.Move(74f, role => role == MainTank ? [new(3.3f, -10.2f), new(10.2f, -9f), new(13f, -9.8f), new(9.4f, -12.7f), new(8.4f, -13.3f)] : null);
        WaterHolderGoesEastFirst(76.1f);
        walk.Move(76.9f, role => role switch
        {
            MainTank => null,
            OffTank => [new(-4.9f, 13f)],
            RegenHealer => [new(0f, -2.4f)],
            ShieldHealer => [new(0f, 2.4f)],
            MeleeDpsB => [new(5f, 14f)],
            _ when Has(role, StatusId.CompressedWater) => null,
            MeleeDpsA => [new(14.1f, -2.5f)],
            PhysRangedDps => [new(15.2f, 0f)],
            _ => [new(14.6f, 2.4f)],
        }, spread: 1f);
        walk.Shun(EastStack, 8.5f, 87.2f, 93f);
    }

    private void BreakTheShield()
    {
        walk.Move(84f, role => role switch
        {
            OffTank => [new(-4.4f, 5.1f)],
            MeleeDpsA => [new(0f, -11.5f)],
            MeleeDpsB => [new(-6f, 2.6f)],
            PhysRangedDps => [new(-6.4f, -6.2f)],
            CasterDps => [new(-7f, -1.8f)],
            _ => null,
        }, spread: 0.6f);
        walk.Move(87.5f, MainTank, FlarethrowerBaitSpot);
        walk.Move(93.6f, MainTank, () => new(0f, -8f), spread: 1f);
    }

    private Vector2 FlarethrowerBaitSpot()
    {
        if (state.Objects.BruteJustice is not { } bruteJustice) return new(8.9f, -7.7f);
        var from = Flat(bruteJustice.Position);
        return from + Vector2.Normalize(EastStack - from) * 2.3f;
    }

    private void PassThird()
    {
        foreach (var dps in Dps) walk.Pass(97.5f, dps, () => SupportOfTheThirdPass(dps), until: 106f, spread: 1.5f);
    }

    private void StackThird()
    {
        WaterHolderGoesEastFirst(104.2f);
        walk.Move(105f, role => Has(role, StatusId.CompressedWater) ? null : [ThirdStackSpot(role)], spread: 1f);
        walk.Move(108f, role => role == OffTank ? [new(-9f, 13f), new(-12f, 12.7f)] : null);
        walk.Shun(EastStack, 8.5f, 117f, 134f);
    }

    private Vector2 ThirdStackSpot(PartyRole role)
    {
        if (Has(role, StatusId.CompressedLightning)) return new(-9.4f, 0.4f);
        if (Has(role, StatusId.WaterResistanceDownII)) return new(-7.4f, -2.2f);
        return role switch
        {
            MainTank => new(-2f, -12f),
            OffTank => new(-5f, 12.2f),
            MeleeDpsA => new(14.3f, -2.3f),
            MeleeDpsB => new(0f, 13.5f),
            PhysRangedDps => new(15f, 0.2f),
            CasterDps => new(14.3f, 2.4f),
            _ => new(12.6f, 0f),
        };
    }

    private Vector2 LineSlot(PartyRole role) => state.Judgment[role] switch
    {
        NisiLetter.Alpha => new(-13.6f, -3.3f),
        NisiLetter.Beta => new(-13.5f, -6.1f),
        NisiLetter.Delta => new(-13.4f, -8.9f),
        _ => new(-13.2f, -12f),
    };

    private static Vector2 BesideTheLine(Vector2 slot) => slot + new Vector2(3.4f, 0f);

    private Vector2[]? HoldersLineUpFirst(PartyRole role)
    {
        if (HoldsOwnJudgment(role)) return [BesideTheLine(LineSlot(role)), LineSlot(role)];
        return world.Party.Get(role) is { } member && Vector2.Distance(Flat(member.Position), EastStack) < 10f
            ? [Flat(member.Position) - new Vector2(10f, 0f)]
            : null;
    }

    private Vector2[] AlongTheWestWall() => state.Judgment[OffTank] switch
    {
        NisiLetter.Alpha => [new(-17f, -2.7f)],
        NisiLetter.Beta => [new(-17f, -5.8f)],
        NisiLetter.Delta => [new(-17f, -5.8f), new(-16.3f, -8.7f)],
        _ => [new(-17f, -5.8f), new(-15.7f, -10.4f)],
    };

    private void LineUpBehindTheGaol()
    {
        walk.Move(114.2f, role => role == OffTank ? [new(-12.6f, 10.6f), new(-16.4f, 2.2f), OffTankBesideTheGaol] : HoldersLineUpFirst(role), spread: 1f);
        walk.Move(120.5f, role => role == OffTank || HoldsOwnJudgment(role) ? null : [BesideTheLine(LineSlot(role))], spread: 1f);
        walk.Move(125.3f, role => role == OffTank ? AlongTheWestWall() : null, spread: 0.2f);
        foreach (var role in PerRole.All)
            walk.Pass(role == OffTank ? 128f : 127f, role, () => HoldsOwnJudgment(role) ? null : JudgmentPartner(role), until: 133f, spread: role == OffTank ? 0.2f : 1f);
        walk.Move(128.2f, role => [LineSlot(role)], spread: 0f);
    }

    private void FinishTheRobots()
    {
        walk.Move(135.6f, role =>
        [
            role switch
            {
                MainTank => new(-15.8f, 3.8f),
                OffTank => new(-16.6f, 3.6f),
                RegenHealer => new(-15.2f, -5.8f),
                ShieldHealer => new(-14.8f, -6.4f),
                MeleeDpsA => new(-13.8f, -6.4f),
                MeleeDpsB => new(-14.8f, -5.7f),
                PhysRangedDps => new(-12f, -5.8f),
                _ => new(-14.4f, -6.3f),
            },
        ], spread: 2f);
        walk.Move(149f, PhysRangedDps, () => SuperJumpBait, spread: 1f);
        walk.Move(159.2f, role => role == PhysRangedDps ? [new(16f, 6.5f), new(15.1f, 9.2f)] : null, spread: 0.3f);
    }
}
