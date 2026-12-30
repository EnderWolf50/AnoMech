namespace AnoMech.Scenarios.Uwu.PrimalRoulette;

public enum PrimalOrder { Random, IfritGarudaTitan, GarudaIfritTitan, TitanIfritGaruda }

public enum ViscousTurn { Random, First, Second, Third, None }

public class PrimalRouletteStateOverrides
{
    public PrimalOrder Order { get; set; }
    public ViscousTurn PlayerViscous { get; set; }
}
