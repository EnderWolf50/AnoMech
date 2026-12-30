using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Uwu.PrimalRoulette;

public enum Primal { Ifrit, Garuda, Titan }

public class PrimalRouletteState
{
    // When each summon's cast ends. Everything a primal does counts from there.
    public static readonly float[] SummonedAt = [9.9f, 30f, 50.1f];

    public IReadOnlyList<Primal> Order { get; }

    // In the order their Viscous Aetheroplasm bursts, one per primal.
    public IReadOnlyList<PartyRole> ViscousHolders { get; }

    public PrimalRouletteState(Rng rng, SimParty party, PrimalRouletteStateOverrides overrides)
    {
        var order = overrides.Order == PrimalOrder.Random ? (PrimalOrder)(1 + rng.Next(3)) : overrides.Order;
        Order = order switch
        {
            PrimalOrder.IfritGarudaTitan => [Primal.Ifrit, Primal.Garuda, Primal.Titan],
            PrimalOrder.GarudaIfritTitan => [Primal.Garuda, Primal.Ifrit, Primal.Titan],
            _ => [Primal.Titan, Primal.Ifrit, Primal.Garuda],
        };

        if (overrides.PlayerViscous == ViscousTurn.Random)
        {
            ViscousHolders = RoleList.Random(rng, party, SummonedAt.Length).List.ToList();
            return;
        }
        var holders = RoleList.AllExcept(rng, party, party.PlayerRole).List.Take(SummonedAt.Length).ToList();
        if (overrides.PlayerViscous != ViscousTurn.None) holders[overrides.PlayerViscous - ViscousTurn.First] = party.PlayerRole;
        ViscousHolders = holders;
    }
}
