using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.I2TemporalStasis;

public enum StasisDebuff { None, AggravatedAssault, HouseArrest, RestrainingOrder }

public sealed class TeaI2TemporalStasisState
{
    // Cruise Chaser takes the other side.
    public bool BruteJusticeEast { get; }

    // One tank or healer and one DPS each.
    public IReadOnlyDictionary<PartyRole, StasisDebuff> Debuffs { get; }

    public TeaI2TemporalStasisState(Rng rng, SimParty party, TeaI2TemporalStasisStateOverrides overrides)
    {
        BruteJusticeEast = overrides.BruteJusticeEast ?? rng.NextBool();
        var asked = overrides.Debuff.Resolve(party.PlayerRole);
        var debuffs = new Dictionary<PartyRole, StasisDebuff>();
        foreach (var half in PerRole.All.GroupBy(r => r.IsDps()))
        {
            var left = rng.Shuffle(Enum.GetValues<StasisDebuff>()).ToList();
            foreach (var (role, wanted) in asked.Where(a => half.Contains(a.Role)))
            {
                if (left.Remove(wanted)) debuffs[role] = wanted;
                else DiagnosticLog.Warn($"[TeaI2TemporalStasis] {role} asked for {wanted}, already dealt -- leaving {role} to the roll.");
            }
            foreach (var (role, debuff) in half.Where(r => !debuffs.ContainsKey(r)).ToList().Zip(left)) debuffs[role] = debuff;
        }
        Debuffs = debuffs;
    }

    public IEnumerable<PartyRole> With(StasisDebuff debuff) => PerRole.All.Where(r => Debuffs[r] == debuff);
}
