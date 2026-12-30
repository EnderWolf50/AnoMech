using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P4BlueScreen;

// From the P3 boss going down to Blue Screen's raidwide. The boss's HP and the DPS check are left out.
public sealed class TopP4BlueScreenScenario : IScenario
{
    private static readonly Placement Centre = new(Vector3.Zero, MathF.PI);

    public string Name => "Blue Screen";
    public IPhase Phase => TopZone.P4;
    public float BgmSecondsAtStart => 169.16f;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly TopP4BlueScreenSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP4BlueScreenAi(), new TopP4BlueScreenTwAi()];

    private SimWorld world = null!;
    private TopP4BlueScreenState state = null!;
    private SimEnemy? omega;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new TopP4BlueScreenState(world.Rng, world.Party, settingsWindow.Overrides);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP4BlueScreenState>)AiStrats[idx]).Run(state, world);

        Run_Omega();
        Run_WaveCannons();
        Run_WaveRepeaters();
        Run_Arena();
    }

    private void Run_Omega()
    {
        world.Events.Add(0f, () => omega = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.OmegaFinal, NameId: BNpcNameId.OmegaFinal, Level: Level, Targetable: true, EnemyList: EnemyListMode.Always, Placement: new Placement(new Vector3(0f, 0f, -2.54f), MathF.PI))));
        world.Events.Add(1.91f, () => omega?.SetTargetable(false));
        world.Events.Add(2.00f, () => omega?.Cast(ActionId.P3End, animationLock: 7.1f));
        world.Events.Add(2.80f, () => omega?.SetModelState(0x04));
        world.Events.Add(9.11f, () => omega?.Cast(ActionId.P4Begin, animationLock: 8.1f));
        world.Events.Add(9.11f, () => omega?.SetTargetable(true));
        world.Events.Add(9.91f, () => omega?.SetModelState(0x0B));
        world.Events.Add(17.23f, () => omega?.Cast(ActionId.P4Teleport, Vector3.Zero, animationLock: 1.1f));
        world.Events.Add(17.81f, () => omega?.SetPosition(Centre));
        world.Events.Add(18.65f, () => omega?.Cast(ActionId.P4WaveCannonVisualStart, animationLock: 5.1f));
        world.Events.Add(28.77f, () => omega?.Cast(ActionId.P4WaveCannonVisual2, animationLock: 5.1f));
        world.Events.Add(33.86f, () => omega?.Cast(ActionId.P4WaveCannonVisual2, animationLock: 5.1f));
        world.Events.Add(38.99f, () => omega?.Cast(ActionId.P4WaveCannonVisual1, animationLock: 5.1f));
        world.Events.Add(39.77f, () => omega?.SetModelState(0x05));
        world.Events.Add(44.11f, () => omega?.Cast(ActionId.P4WaveCannonVisual3, animationLock: 5.1f));
        world.Events.Add(49.23f, () => omega?.Cast(ActionId.P4WaveCannonVisual4, animationLock: 5.1f));
        world.Events.Add(50.03f, () => omega?.SetModelState(0x06));
        world.Events.Add(56.36f, () => omega?.Cast(ActionId.BlueScreen, animationLock: 2.1f));
        world.Events.Add(64.33f, () => omega?.SetTargetable(false));
        world.Events.Add(64.42f, () => omega?.CastFromHelper(Actions.BlueScreenAoe));
    }

    private void Run_WaveCannons()
    {
        world.Events.Add(21.18f, () => MarkStackTargets(0));
        world.Events.Add(23.72f, AimLingeringLines);
        world.Events.Add(24.25f, FireProteans);
        world.Events.Add(29.20f, () => FireStacks(0));
        world.Events.Add(31.27f, () => MarkStackTargets(1));
        world.Events.Add(33.86f, AimLingeringLines);
        world.Events.Add(34.40f, FireProteans);
        world.Events.Add(39.30f, () => FireStacks(1));
        world.Events.Add(41.52f, () => MarkStackTargets(2));
        world.Events.Add(44.11f, AimLingeringLines);
        world.Events.Add(44.64f, FireProteans);
        world.Events.Add(49.55f, () => FireStacks(2));
    }

    private void Run_WaveRepeaters()
    {
        world.Events.Add(26.66f, () => omega?.CastFromHelper(Actions.WaveRepeater1, Vector3.Zero, Centre));
        world.Events.Add(33.76f, () => omega?.CastFromHelper(Actions.WaveRepeater2, at: Centre));
        world.Events.Add(35.81f, () => omega?.CastFromHelper(Actions.WaveRepeater3, at: Centre));
        world.Events.Add(37.87f, () => omega?.CastFromHelper(Actions.WaveRepeater4, at: Centre));
        world.Events.Add(44.11f, () => omega?.CastFromHelper(Actions.WaveRepeater1, Vector3.Zero, Centre));
        world.Events.Add(51.20f, () => omega?.CastFromHelper(Actions.WaveRepeater2, at: Centre));
        world.Events.Add(53.25f, () => omega?.CastFromHelper(Actions.WaveRepeater3, at: Centre));
        world.Events.Add(55.31f, () => omega?.CastFromHelper(Actions.WaveRepeater4, at: Centre));
    }

    private void Run_Arena()
    {
        world.Events.Add(3.92f, () => world.Map.AddEffect(packetFlags: 0x00020001U, index: 0x14));
        world.Events.Add(3.92f, () => world.Map.SetWeather(89, 2f));
        world.Events.Add(66.34f, () => world.Map.AddEffect(packetFlags: 0x00080004U, index: 0x14));
        world.Events.Add(66.34f, () => world.Map.SetWeather(174, 0f));
    }

    private void MarkStackTargets(int waveCannon)
    {
        state.ReplaceDeadStackTargets(waveCannon);
        state.StackTargets[waveCannon].ForEach(p => omega?.CastFromHelper(ActionId.P4WaveCannonStackMarker, p, Centre, animationLock: 8.1f));
    }

    private void AimLingeringLines()
    {
        foreach (var target in LineTargets())
            omega?.CastFromHelper(Actions.P4WaveCannonLingeringLine, at: Centre.Face(target.Position));
    }

    private void FireProteans()
    {
        foreach (var target in LineTargets())
            omega?.CastFromHelper(Actions.P4WaveCannonProtean, target, Centre);
    }

    // A target who died since the marker is replaced by a random living player.
    private void FireStacks(int waveCannon) => state.StackTargets[waveCannon].ForEach(marked =>
    {
        var target = marked.IsAlive() ? marked : world.Party.Find.RandomMember(world.Rng);
        if (target is not null) omega?.CastFromHelper(Actions.P4WaveCannonStack, target, Centre);
    });

    // Always eight lines: a dead player's goes to a random living one.
    private IEnumerable<SimCharacter> LineTargets() => PerRole.All
        .Select(r => world.Party.Get(r) is { } member && member.IsAlive() ? member : world.Party.Find.RandomMember(world.Rng))
        .OfType<SimCharacter>()
        .ToList();
}
