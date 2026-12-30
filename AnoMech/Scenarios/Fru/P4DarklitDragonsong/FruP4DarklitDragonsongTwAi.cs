using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P4DarklitDragonsong;

public sealed class FruP4DarklitDragonsongTwAi : FruP4DarklitDragonsongJpAi
{
    public override string Name => "Nukemaru";
    public override string Group => "TW";

    private static readonly Vector3 LeftMarkerFacingHer = new(-7.07f, 0, -7.07f);
    private static readonly Vector3 RightMarkerFacingHer = new(7.07f, 0, -7.07f);
    private static readonly Vector3 BehindTheCenterOnTheTanksSide = new(-7f, 0, 7.5f);

    private float FromNorth => state.UsurperNorth ? 1 : -1;

    protected override float SafeHalfStackRadius => 8.2f;

    protected override Vector3? BaitAkhRhai(PartyRole role)
        => (role == PartyRole.MainTank ? LeftMarkerFacingHer : RightMarkerFacingHer) * FromNorth + Middle(role)!.Value * 0.3f;

    protected override Vector3? LeaveAkhRhai(PartyRole role)
        => role == PartyRole.MainTank ? BehindTheCenterOnTheTanksSide * FromNorth : Middle(role);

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
        var west = Seat(role) is 0 or 3 or 4 or 7;
        return Seat(role) switch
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
