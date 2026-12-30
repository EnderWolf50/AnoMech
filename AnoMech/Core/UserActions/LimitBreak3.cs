using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Core.UserActions;

public enum LimitBreakKind
{
    Tank,
    Healer,
    Melee,
    PhysicalRanged,
    Caster,
}

// Each kind's level 3 limit breaks, one per job.
public static class LimitBreak3
{
    // Measured from a replay: how long before its sheet cast time one takes effect.
    public const float LandsBeforeCastEnd = 0.53f;

    private static readonly Dictionary<LimitBreakKind, uint[]> Actions = new()
    {
        [LimitBreakKind.Tank] = [199, 4240, 4241, 17105],
        [LimitBreakKind.Healer] = [208, 4247, 4248, 24859],
        [LimitBreakKind.Melee] = [202, 4242, 4243, 7861, 24858, 34866],
        [LimitBreakKind.PhysicalRanged] = [4244, 4245, 17106],
        [LimitBreakKind.Caster] = [205, 4246, 7862, 34867],
    };

    public static LimitBreakKind? KindOf(uint actionId)
        => Actions.Where(kind => kind.Value.Contains(actionId)).Select(kind => (LimitBreakKind?)kind.Key).FirstOrDefault();

    public static LimitBreakKind KindOf(PartyRole role) => role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => LimitBreakKind.Tank,
        PartyRole.RegenHealer or PartyRole.ShieldHealer => LimitBreakKind.Healer,
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => LimitBreakKind.Melee,
        PartyRole.PhysRangedDps => LimitBreakKind.PhysicalRanged,
        PartyRole.CasterDps => LimitBreakKind.Caster,
        _ => throw new ArgumentOutOfRangeException(nameof(role)),
    };

    // For a seat whose job has another kind.
    public static uint DefaultAction(LimitBreakKind kind) => Actions[kind][0];

    public static float AnimationLock(LimitBreakKind kind) => kind switch
    {
        LimitBreakKind.Tank => 3.86f,
        LimitBreakKind.Healer or LimitBreakKind.Caster => 8.1f,
        _ => 3.7f,
    };
}
