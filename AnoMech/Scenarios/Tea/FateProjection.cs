using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea;

// The stage of both Fate Calibrations: Perfect Alexander, his four images to the north, and a
// projection of every player that lives through the future first.
public sealed class FateProjection(SimWorld world)
{
    private const float ImageRadius = 23.5f;
    private const float ProjectionFade = 0.5f;

    // The engine takes a few frames to create a projection; a tether to it sent before that draws nothing.
    private const float TetherAfterSpawn = 0.25f;
    private static readonly float[] ImageBearings = [-67.5f, -22.5f, 22.5f, 67.5f];

    private readonly SimEnemy?[] images = new SimEnemy?[ImageBearings.Length];
    private readonly Dictionary<PartyRole, SimEnemy> projections = [];

    public SimEnemy? PerfectAlexander { get; private set; }

    // West to east.
    public IReadOnlyList<SimEnemy?> Images => images;

    public static Placement ImagePlacement(int image)
        => new Placement(Geometry.OnCompass(ImageBearings[image], ImageRadius), 0f).Face(Vector3.Zero);

    public void SpawnPerfectAlexander()
    {
        PerfectAlexander = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.PerfectAlexander, NameId: BNpcNameId.PerfectAlexander, Level: Level,
            Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            Placement: new Placement(Vector3.Zero, 0f)));
        for (var i = 0; i < images.Length; i++)
            images[i] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.PerfectAlexander, NameId: BNpcNameId.PerfectAlexander, Level: Level,
                Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.HiddenUntilShown,
                Placement: ImagePlacement(i)));
    }

    public void PerfectAlexanderLeaves()
    {
        PerfectAlexander?.SetTargetable(false);
        PerfectAlexander?.PlayActionTimeline(ActionTimelineId.WarpStart);
    }

    public void PerfectAlexanderReturns()
    {
        PerfectAlexander?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        PerfectAlexander?.SetTargetable(true);
    }

    public void VisionBegins()
    {
        foreach (var slot in (byte[])[1, 4, 5]) world.Map.AddEffect(0x00800040, slot);
        PerfectAlexander?.SetModelState(4);
    }

    public void VisionEnds()
    {
        world.Map.AddEffect(0x00020001, 1);
        world.Map.AddEffect(0x00200001, 4);
        world.Map.AddEffect(0x00200001, 5);
        PerfectAlexander?.SetModelState(0);
    }

    public void ShowImages()
    {
        for (var i = 0; i < images.Length; i++)
        {
            images[i]?.SetPosition(ImagePlacement(i));
            images[i]?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        }
    }

    public void HideImages()
    {
        foreach (var image in images) image?.PlayActionTimeline(ActionTimelineId.WarpStart);
    }

    // The codex from Inception is what lets the party see its projections.
    public void GiveEnigmaCodex()
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive())) member.AddStatus(StatusId.EnigmaCodex);
    }

    // UNVERIFIED: each looks like its player, and stays tethered to them for as long as it lives.
    public void SpawnProjections()
    {
        foreach (var (role, member) in world.Party.FilledSlots())
        {
            if (!member.IsAlive()) continue;
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: BNpcBaseId.FateProjection, Level: Level, EnemyList: EnemyListMode.Never,
                    Visibility: SpawnVisibility.Visible, Placement: member.Placement(), Engaged: false, IsHostile: false,
                    Appearance: member.Appearance)) is not { } projection) continue;
            projections[role] = projection;
            world.Events.Add(TetherAfterSpawn, () =>
            {
                projection.SetTranslucent();
                world.Tether(member, projection, TetherId.FateProjection);
            });
            world.Events.Add(0.5f, projection.SetTranslucent);
        }
    }

    public SimEnemy? ProjectionOf(PartyRole role)
        => projections.TryGetValue(role, out var projection) && projection.IsAlive() ? projection : null;

    public void Send(PartyRole role, Vector3 to, float speed = 6f) => ProjectionOf(role)?.MoveTo(to, speed);

    // What strikes a projection, shown on it.
    public void Strike(PartyRole role, uint fateActionId, bool kill)
    {
        if (ProjectionOf(role) is not { } projection) return;
        PerfectAlexander?.CastFromHelper(fateActionId, projection, at: projection.Placement());
        if (!kill) return;
        projection.StopMoving();
        projection.Defeat(ProjectionFade);
    }

    // Every seat one entry of `deck`, the asked ones first; an entry already taken leaves its seat to the roll.
    public static IReadOnlyDictionary<PartyRole, T> Deal<T>(Rng rng, IReadOnlyList<T> deck, IReadOnlyList<(PartyRole Role, T Value)> asked)
        where T : struct, Enum
    {
        var left = rng.Shuffle(deck).ToList();
        var dealt = new Dictionary<PartyRole, T>();
        foreach (var (role, wanted) in asked)
        {
            if (left.Remove(wanted)) dealt[role] = wanted;
            else DiagnosticLog.Warn($"[FateProjection] {role} asked for {wanted}, already dealt -- leaving {role} to the roll.");
        }
        foreach (var (role, value) in PerRole.All.Where(r => !dealt.ContainsKey(r)).ToList().Zip(left)) dealt[role] = value;
        return dealt;
    }
}
