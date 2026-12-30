using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;

public sealed class DsrP5DeathOfTheHeavensTwAi : DsrP5DeathOfTheHeavensAi
{
    public override string Name => "Tuufless: MT OT H1 H2 M1 M2 R1 R2 lineup, Dooms north, Dooms plant; left cross north, right cross south";
    public override string Group => "TW";

    protected override IReadOnlyList<PartyRole> Lineup { get; } =
    [
        PartyRole.MainTank, PartyRole.OffTank, PartyRole.RegenHealer, PartyRole.ShieldHealer,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];

    protected override Vector3? StepBehindTheSecondRing(PartyRole role) => (IsDoomed(role), LineNumber(role)) switch
    {
        (true, 0) => Rel(-7.4f, -2.8f),
        (true, 1) => Rel(-6.5f, -10.9f),
        (true, 2) => Rel(6.5f, -10.9f),
        (true, _) => Rel(7.4f, -2.8f),
        (false, 0) => Rel(-15.4f, 4.6f),
        (false, 1) => Rel(-5.6f, 11.8f),
        (false, 2) => Rel(5.6f, 11.8f),
        (false, _) => Rel(15.4f, 4.6f),
    };

    protected override Vector3? WaitForMarkersSpot(PartyRole role) => (IsDoomed(role), LineNumber(role)) switch
    {
        (true, 0) => Rel(-7.3f, 0f),
        (true, 1) => Rel(-2.3f, 2.4f),
        (true, 2) => Rel(2.3f, 2.4f),
        (true, _) => Rel(7.3f, 0f),
        (false, var n) => Rel(-5.4f + 3.6f * n, -4.1f),
    };
}
