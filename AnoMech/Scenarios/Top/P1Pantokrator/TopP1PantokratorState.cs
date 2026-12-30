using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P1Pantokrator;

public sealed class TopP1PantokratorState
{
    public const int FlameDirections = 6;
    private const float FlameStep = 30f;

    // Two seats for each In Line number, from 1.
    private readonly RoleList inLine;

    // Steps of 30° clockwise from north to the first pair of flames.
    public int FirstFlames { get; }
    public bool Clockwise { get; }

    // The three of the first Wave Cannons, then the three of the second.
    public IReadOnlyList<PartyRole> WaveCannonTargets { get; }

    public TopP1PantokratorState(Rng rng, SimParty party, TopP1PantokratorStateOverrides overrides)
    {
        inLine = new RoleListBuilder
        {
            Slots = overrides.Number.Resolve(party.PlayerRole).ToDictionary(r => r.Role, r => new[] { 2 * r.Value - 2, 2 * r.Value - 1 }),
        }.Build(rng, party);
        FirstFlames = overrides.FirstFlames ?? rng.Next(FlameDirections);
        Clockwise = overrides.Clockwise ?? rng.NextBool();
        WaveCannonTargets = overrides.WaveCannonTargets ?? rng.Shuffle(PerRole.All.Except([PartyRole.MainTank, PartyRole.OffTank]));
    }

    public IReadOnlyList<PartyRole> WithNumber(int number) => [inLine[2 * number - 2], inLine[2 * number - 1]];

    // Who the stacks of a round, from 1, go off on: numbers 3, 4, 1, 2.
    public IReadOnlyList<PartyRole> StackTargets(int round) => WithNumber((round + 1) % 4 + 1);

    // Degrees clockwise from north of one of the pair; the other is opposite.
    public float FlameBearing(int wave) => FlameStep * (FirstFlames + (Clockwise ? wave : -wave));
}
