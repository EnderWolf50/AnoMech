using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P2BjCc;

public enum NisiLetter { Alpha, Beta, Gamma, Delta }

public enum Compressed { Neither, Water, Lightning }

public sealed class TeaP2BjCcState
{
    public static readonly PartyRole[] Supports = [PartyRole.MainTank, PartyRole.OffTank, PartyRole.RegenHealer, PartyRole.ShieldHealer];
    public static readonly PartyRole[] Dps = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    private readonly Rng rng;
    private readonly Dictionary<PartyRole, Compressed>[] compressedAsked;

    public TeaP2BjCcScenarioObjects Objects { get; } = new();

    public bool NisiOnDps { get; }

    // The four letters on the four tanks and healers, or on the four DPS.
    public IReadOnlyDictionary<PartyRole, NisiLetter> Nisi { get; }

    // Each letter on one tank or healer and one DPS.
    public IReadOnlyDictionary<PartyRole, NisiLetter> Judgment { get; }

    public PartyRole FirstWater { get; }
    public PartyRole FirstLightning { get; }

    // The first chakram's compass bearing; the other comes from across.
    public float ChakramBearing { get; }

    // Two DPS.
    public IReadOnlyList<PartyRole> Enumerations { get; }
    public PartyRole IceTank { get; }

    public TeaP2BjCcState(Rng rng, SimParty party, TeaP2BjCcStateOverrides overrides)
    {
        this.rng = rng;
        var player = party.PlayerRole;
        var askedNisi = overrides.Nisi.Resolve(player);
        NisiOnDps = askedNisi.Count > 0 ? askedNisi[0].Role.IsDps() : overrides.NisiOnDps ?? rng.NextBool();
        Nisi = DealLetters(NisiOnDps ? Dps : Supports, askedNisi);
        var askedJudgment = overrides.Judgment.Resolve(player);
        Judgment = DealLetters(Supports, askedJudgment).Concat(DealLetters(Dps, askedJudgment)).ToDictionary();
        compressedAsked = new[] { overrides.FirstCompressed, overrides.SecondCompressed, overrides.ThirdCompressed }
            .Select(asked => asked.Resolve(player).ToDictionary(a => a.Role, a => a.Value)).ToArray();
        PartyRole[] healers = [PartyRole.RegenHealer, PartyRole.ShieldHealer];
        var waterAsked = healers.Any(r => compressedAsked[0].GetValueOrDefault(r) == Compressed.Water);
        FirstWater = !waterAsked && overrides.FirstWaterHealer is { } healer && !compressedAsked[0].ContainsKey(healer) ? healer : NextCompressed(Compressed.Water, 0, healers);
        FirstLightning = NextCompressed(Compressed.Lightning, 0, Dps);
        ChakramBearing = 45f * (overrides.ChakramAxis ?? rng.NextInt(4));
        var askedEnumeration = overrides.Enumeration.Resolve(player).ToDictionary(a => a.Role, a => a.Value);
        Enumerations = rng.Shuffle(Dps).OrderBy(r => askedEnumeration.TryGetValue(r, out var yes) ? yes ? 0 : 2 : 1).Take(2).ToList();
        IceTank = overrides.IceTank ?? rng.NextTankRole();
    }

    public T PickRandom<T>(IReadOnlyList<T> values) => values[rng.Next(values.Count)];

    // Who of `candidates` carries the element of the stack after `stacksGone` of them: those who asked
    // for it, else anyone who asked for nothing.
    public PartyRole NextCompressed(Compressed element, int stacksGone, IReadOnlyList<PartyRole> candidates)
    {
        var asked = stacksGone < compressedAsked.Length ? compressedAsked[stacksGone] : [];
        var willing = candidates.Where(r => asked.TryGetValue(r, out var wanted) && wanted == element).ToList();
        if (willing.Count == 0) willing = candidates.Where(r => !asked.ContainsKey(r)).ToList();
        return PickRandom(willing.Count > 0 ? willing : candidates);
    }

    private Dictionary<PartyRole, NisiLetter> DealLetters(IReadOnlyList<PartyRole> holders, IReadOnlyList<(PartyRole Role, NisiLetter Value)> asked)
    {
        var left = rng.Shuffle(Enum.GetValues<NisiLetter>()).ToList();
        var letters = new Dictionary<PartyRole, NisiLetter>();
        foreach (var (role, wanted) in asked.Where(a => holders.Contains(a.Role)))
        {
            if (left.Remove(wanted)) letters[role] = wanted;
            else DiagnosticLog.Warn($"[TeaP2BjCc] {role} asked for {wanted}, already dealt -- leaving {role} to the roll.");
        }
        foreach (var (role, letter) in holders.Where(r => !letters.ContainsKey(r)).ToList().Zip(left)) letters[role] = letter;
        return letters;
    }
}
