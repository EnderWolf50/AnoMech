using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P3Monitors;

public abstract class TopP3MonitorsTwAi : TopP3MonitorsAi
{
    public override string Group => "TW";

    protected override IReadOnlyList<PartyRole> LineUpFromNorth =>
    [
        PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    protected override bool MarksEveryone => State.ChosenMarks.Count > 0;

    protected override IAiMove LineUpWestOfOmega() => InLine(x: -9.2f, north: -9.2f, step: 2.63f);

    protected override IReadOnlyList<float> MonitorTargetBearings() => [OmegaFiresWest ? 90f : 270f, 0f, 180f];

    protected override List<PartyRole> InOrder(bool monitors)
    {
        var order = base.InOrder(monitors);
        foreach (var (role, mark) in State.ChosenMarks.OrderBy(chosen => chosen.Value))
            if (order.Remove(role)) order.Insert(mark - (monitors ? MonitorMark.Bind1 : MonitorMark.Attack1), role);
        return order;
    }
}
