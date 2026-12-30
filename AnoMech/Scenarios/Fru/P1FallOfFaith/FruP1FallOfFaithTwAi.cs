using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.P1FallOfFaith.FruP1FallOfFaithState;

namespace AnoMech.Scenarios.Fru.P1FallOfFaith;

public sealed class FruP1FallOfFaithTwAi : IScenarioAi<FruP1FallOfFaithState>
{
    public string Name => "Line up south, H1 H2 MT OT M1 M2 R1 R2";
    public string Group => "TW";

    private static readonly PartyRole[] WestToEast =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];

    private const float FrontX = 5.5f;
    private const float BackX = 9.4f;
    private const float LightningZ = 3.9f;
    private static readonly Vector3 PullNorth = new(0f, 0f, -7.7f);

    private FruP1FallOfFaithState state = null!;
    private IReadOnlyList<PartyRole> untethered = [];

    public void Run(FruP1FallOfFaithState runState, SimWorld world)
    {
        state = runState;
        untethered = WestToEast.Where(role => !state.Tethered.Contains(role)).ToList();
        var ai = new AiManager(world);

        ai.Move(0.5f, () => ByRole(role => role == PartyRole.MainTank ? PullNorth : QueueSpot(role)), arrivalTime: CastAt - 0.3f);
        ai.Move(CastAt + 0.3f, () => ByRole(role => role == PartyRole.MainTank && state.Tethered[0] != role ? QueueSpot(role) : null));
        for (var i = 0; i < Tethers; i++)
        {
            var tether = i;
            ai.Move(TetherAt(tether) + 0.8f, () => Only(tether, IsFirstOnItsSide(tether) ? FrontSpot(tether) : BackSpot(tether)));
        }
        for (var i = 0; i < 2; i++)
        {
            var first = i;
            var second = first + 2;
            ai.Move(TetherAt(3) + 1f, () => UntetheredOnSideOf(first));
            ai.Move(LightningConesAt(first) + 0.05f, () => Only(second, FrontSpot(second)), arrivalTime: FettersAt(second) - 0.1f);
            ai.Move(FettersAt(first) + FettersDuration + 0.1f, () => Only(first, BackSpot(first)));
            ai.Move(LightningConesAt(first) + 0.5f, () => UntetheredOnSideOf(second));
        }
    }

    private static float SideOf(int tether) => tether % 2 == 0 ? -1f : 1f;

    private static bool IsFirstOnItsSide(int tether) => tether < 2;

    private static Vector3? QueueSpot(PartyRole role) => new(-11.9f + 3.4f * Array.IndexOf(WestToEast, role), 0f, 5.8f);

    private static Vector3 FrontSpot(int tether) => new(SideOf(tether) * FrontX, 0f, 0f);

    private static Vector3 BackSpot(int tether) => new(SideOf(tether) * BackX, 0f, 0f);

    private IAiMove UntetheredOnSideOf(int tether) => ByRole(role => UntetheredSpot(tether, role));

    private Vector3? UntetheredSpot(int tether, PartyRole role)
    {
        var side = SideOf(tether);
        var onThisSide = side < 0f ? untethered.Take(2) : untethered.Skip(2);
        if (!onThisSide.Contains(role)) return null;
        var north = onThisSide.First() == role;
        return state.Fire[tether]
            ? new(side * BackX, 0f, north ? -0.6f : 0.6f)
            : new(side * FrontX, 0f, north ? -LightningZ : LightningZ);
    }

    private IAiMove Only(int tether, Vector3 spot)
        => ByRole(role => role == state.Tethered[tether] ? spot : null);

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>()
                .Select(role => at(role) is { } spot ? new Vector2(spot.X, spot.Z) : (Vector2?)null).ToArray())
            .NaturalOrder();
}
