using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P4DarklitDragonsong;

public sealed class FruP4DarklitDragonsongTwAi : FruP4DarklitDragonsongJpAi
{
    public override string Name => "Nukemaru";
    public override string Group => "TW";

    private static readonly Vector3 LeftOfHerFromTheCenter = new(-7f, 0, -10f);
    private static readonly Vector3 RightOfHerFromTheCenter = new(7f, 0, -10f);
    private static readonly Vector3 PullingHerToTheCenter = new(0, 0, 5f);

    private float FromNorth => state.UsurperNorth ? 1 : -1;

    protected override float SafeHalfStackRadius => 8.2f;

    protected override bool SwapsWatersBeforeTheCones => false;

    protected override bool BaitsSomberDanceEast() => !state.EastWing;

    protected override void MoveUntilTheChains(AiManager ai)
    {
        ai.Move(0.5f, () => ByRole(BaitAkhRhai), arrivalTime: 3.5f);
        ai.Move(6.65f, () => ByRole(LeaveAkhRhai), arrivalTime: 8.8f);
        ai.Move(13f, () => ByRole(LineupBeforeDarklit), arrivalTime: 15.9f);
    }

    private Vector3? BaitAkhRhai(PartyRole role)
        => (role == PartyRole.MainTank ? LeftOfHerFromTheCenter : RightOfHerFromTheCenter) * FromNorth + Middle(role)!.Value * 0.3f;

    private Vector3? LeaveAkhRhai(PartyRole role)
        => role == PartyRole.MainTank ? PullingHerToTheCenter * FromNorth : Middle(role);

    private static Vector3? LineupBeforeDarklit(PartyRole role) => role switch
    {
        PartyRole.RegenHealer => new(-9.2f, 0, -4.8f),
        PartyRole.ShieldHealer => new(-3.6f, 0, -6.9f),
        PartyRole.MainTank => new(3.6f, 0, -6.9f),
        PartyRole.OffTank => new(9.2f, 0, -4.8f),
        PartyRole.MeleeDpsA => new(-9.2f, 0, 6f),
        PartyRole.MeleeDpsB => new(-3.6f, 0, 8.6f),
        PartyRole.PhysRangedDps => new(3.6f, 0, 8.6f),
        _ => new(9.2f, 0, 6f),
    };

    protected override PartyRole[] ChainedFromNorthwestClockwise()
    {
        var loop = Enumerable.Range(0, 4).Select(link => state.ChainLink(link).Item1).ToArray();
        var healer = loop.Single(IsHealer);
        var tank = loop.Single(role => role.IsTank());
        var dps = loop.Where(role => role != healer && role != tank).Order().ToArray();
        var (west, east) = (dps[0], dps[1]);
        if (!Linked(loop, healer, tank)) return [healer, tank, east, west];
        return Linked(loop, tank, east) ? [healer, east, tank, west] : [healer, west, east, tank];
    }

    protected override Vector3? SpiritTakerSpread(PartyRole role)
    {
        var west = SeatInTheTowers(role) is 0 or 3 or 4 or 7;
        return SeatInTheTowers(role) switch
        {
            0 or 1 => new Vector3(west ? -5.8f : 5.8f, 0, -5.8f),
            2 or 3 => new Vector3(west ? -4.7f : 4.7f, 0, 8.5f),
            _ when IsHealer(role) => Vector3.Zero,
            _ when role.IsTank() => new Vector3(12f, 0, -2.4f),
            _ => west ? new Vector3(-12f, 0, 1.6f) : new Vector3(12f, 0, 5.9f),
        };
    }

    private static bool IsHealer(PartyRole role) => role is PartyRole.RegenHealer or PartyRole.ShieldHealer;

    private static bool Linked(PartyRole[] loop, PartyRole a, PartyRole b)
        => (Array.IndexOf(loop, a) - Array.IndexOf(loop, b)) % 2 != 0;
}
