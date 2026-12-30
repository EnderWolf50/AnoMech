using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P3Nidhogg;

public sealed class DsrP3NidhoggTwAi() : DsrP3NidhoggAi(ArrowFacing.East)
{
    public override string Name => "Easthogg (Tuufless): stack N; circle S, up W, down E, face east; towers MT-R1 NW, OT-R2 NE, H1-M1 SW, H2-M2 SE; tanks stack for Soul Tether, both invulnerable";
    public override string Group => "TW";

    private const float InvulnerabilityAt = 85.5f;
    private const float ShoulderToShoulder = 1.4f;

    protected override IReadOnlyDictionary<PartyRole, int> HomeCounterTower { get; } = new Dictionary<PartyRole, int>
    {
        [PartyRole.OffTank] = 0, [PartyRole.CasterDps] = 0,
        [PartyRole.ShieldHealer] = 1, [PartyRole.MeleeDpsB] = 1,
        [PartyRole.RegenHealer] = 2, [PartyRole.MeleeDpsA] = 2,
        [PartyRole.MainTank] = 3, [PartyRole.PhysRangedDps] = 3,
    };

    public override void Run(DsrP3NidhoggState stateParam, SimWorld worldParam)
    {
        base.Run(stateParam, worldParam);
        new AiManager(worldParam).Invulnerability(InvulnerabilityAt, [PartyRole.MainTank, PartyRole.OffTank]);
    }

    protected override bool LeavesTheBaitToOthers(PartyRole role) => IsMelee(role);

    protected override float HolderIsOnTheSourceWithin => 1f;

    protected override Vector3 OffTankTetherSpot(SimEnemy source)
        => TankSpot() + new Vector3(source.Position.X < 0f ? -ShoulderToShoulder : ShoulderToShoulder, 0f, 0f);
}
