using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P4CrystallizeTime;

// User-forced rolls for FruP4CrystallizeTimeState; null leaves a field randomized.
public sealed class FruP4CrystallizeTimeStateOverrides
{
    // The player gets one of these.
    public IReadOnlyList<CrystallizeDebuff>? PlayerDebuffs { get; set; }

    // Whether the player, given red ice, is the one with no Eruption to the north, by WestToEast. It
    // decides SlowNorthwest.
    public bool? PlayerIsLoneIce { get; set; }

    public bool? SlowNorthwest { get; set; }
    public CrystallizeCorner? Corner { get; set; }

    // The Attack mark 1-4 the player takes with a blue debuff; it brings one unless PlayerDebuffs
    // asks for red.
    public int? PlayerMark { get; set; }

    // Every role's debuff, overriding PlayerDebuffs: two of each red, one of each blue.
    public IReadOnlyDictionary<PartyRole, CrystallizeDebuff>? Debuffs { get; set; }
    public IReadOnlyList<PartyRole>? Quietus { get; set; }
    public PartyRole? SpiritTakerTarget { get; set; }
}
