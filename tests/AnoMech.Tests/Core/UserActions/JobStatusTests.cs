using System.Reflection;
using System.Runtime.InteropServices;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Implementations.Pointers;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Core.UserActions.Jobs;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Tests;

// The client allows an action, and picks what a button becomes, by exact status ids; a press has to
// leave the one it checks at the player's synced level.
public unsafe class JobStatusTests
{
    private static readonly JobGaugeManager* Gauge = (JobGaugeManager*)NativeMemory.AllocZeroed((nuint)sizeof(JobGaugeManager));

    private IObjectTable originalObjects = null!;
    private Game? originalGame;
    private IPlayerState originalState = null!;
    private nint originalManager;
    private PacketDispatcherPointers.HandleActorGaugePacketDelegate originalHandler = null!;
    private SimWorld world = null!;
    private SimPlayer player = null!;

    [SetUp]
    public void Install()
    {
        FakeGame.Install().UserActions.Enable();
        originalObjects = Plugin.ObjectTable;
        originalGame = Plugin.Game;
        originalState = Plugin.PlayerState;
        DalamudServices.Install(nameof(Plugin.PlayerState), DispatchProxy.Create<IPlayerState, DalamudServices.NullService>());
        originalManager = JobGaugeManager.Addresses.Instance.Value;
        JobGaugeManager.Addresses.Instance.Value = (nint)Gauge;
        new Span<byte>(Gauge, sizeof(JobGaugeManager)).Clear();
        Gauge->CurrentGauge = &Gauge->EmptyGauge;
        originalHandler = PacketDispatcherPointers.HandleActorGaugePacket;
        HandleGaugeWith((manager, packet) => Buffer.MemoryCopy(packet->Values,
            (byte*)manager + ActorGaugePacket.ManagerValuesOffset, ActorGaugePacket.ValuesLength, ActorGaugePacket.ValuesLength));
        world = new SimWorld(new EventScheduler());
        player = new SimPlayer(world.Coordinates, world.Obstacles);
    }

    [TearDown]
    public void Restore()
    {
        world.Dispose();
        DalamudServices.Install(nameof(Plugin.Game), originalGame!);
        DalamudServices.Install(nameof(Plugin.ObjectTable), originalObjects);
        DalamudServices.Install(nameof(Plugin.PlayerState), originalState);
        JobGaugeManager.Addresses.Instance.Value = originalManager;
        HandleGaugeWith(originalHandler);
    }

    // DRG
    [TestCase(100, 3555u, new[] { 3177, 3844 }, new int[0])]
    [TestCase(60, 3555u, new int[0], new[] { 3177, 3844 })]
    [TestCase(80, 96u, new int[0], new[] { 3845 })]
    [TestCase(80, 16480u, new int[0], new[] { 3846 })]
    [TestCase(100, 16480u, new[] { 3846 }, new int[0])]
    // DRK: Delirium frees Bloodspiller below 96 and turns it into Scarlet Delirium from there
    [TestCase(80, 7390u, new[] { 1972, 742 }, new[] { 3836 })]
    [TestCase(100, 7390u, new[] { 3836, 742 }, new[] { 1972 })]
    [TestCase(80, 3639u, new[] { 749 }, new int[0])]
    [TestCase(80, 3636u, new[] { 747 }, new[] { 3835 })]
    [TestCase(100, 36927u, new[] { 3835 }, new[] { 747 })]
    [TestCase(80, 16472u, new int[0], new[] { 3837 })]
    // GNB
    [TestCase(80, 16162u, new int[0], new[] { 2686 })]
    [TestCase(100, 16162u, new[] { 2686 }, new int[0])]
    [TestCase(80, 16164u, new int[0], new[] { 3840 })]
    [TestCase(100, 16164u, new[] { 3840 }, new int[0])]
    [TestCase(80, 16148u, new[] { 1834 }, new[] { 3838 })]
    // RPR: Plentiful Harvest waits for Bloodsown Circle, 2972
    [TestCase(80, 24405u, new[] { 2599 }, new[] { 2600, 2972 })]
    [TestCase(90, 24405u, new[] { 2599, 2600, 2972 }, new[] { 2601 })]
    // SAM: a Tsubame-gaeshi of its own for each iaijutsu
    [TestCase(80, 7488u, new[] { 3852 }, new[] { 4216 })]
    [TestCase(80, 7487u, new[] { 4216 }, new[] { 3852 })]
    [TestCase(100, 36965u, new[] { 4217 }, new[] { 3852, 4216 })]
    [TestCase(100, 36966u, new[] { 4218 }, new[] { 3852, 4216 })]
    [TestCase(70, 7487u, new int[0], new[] { 4216 })]
    [TestCase(80, 16482u, new int[0], new[] { 2959, 3855 })]
    [TestCase(100, 16482u, new[] { 2959, 3855 }, new int[0])]
    // PCT
    [TestCase(80, 34675u, new[] { 3690 }, new[] { 3681, 3688, 3689 })]
    [TestCase(100, 34675u, new[] { 3690, 3681, 3688, 3689 }, new int[0])]
    [TestCase(80, 34683u, new[] { 3674 }, new[] { 3691 })]
    // RDM
    [TestCase(70, 7521u, new[] { 3875 }, new[] { 1971, 3878 })]
    [TestCase(100, 7521u, new[] { 3875, 1971 }, new[] { 3878 })]
    // MNK, NIN, AST, role
    [TestCase(80, 7394u, new[] { 1179, 3841 }, new int[0])]
    [TestCase(80, 16489u, new int[0], new[] { 2689 })]
    [TestCase(80, 2241u, new[] { 488 }, new int[0])]
    [TestCase(80, 3606u, new[] { 841 }, new int[0])]
    [TestCase(80, 7546u, new[] { 1250 }, new int[0])]
    public void APressGivesWhatTheSyncedLevelHas(int level, uint action, int[] given, int[] withheld)
    {
        At(level);
        Press(action);
        foreach (var status in given) Assert.That(player.HasStatus((ushort)status), Is.True, $"status {status}");
        foreach (var status in withheld) Assert.That(player.HasStatus((ushort)status), Is.False, $"status {status}");
    }

    [Test]
    public void ANewIaijutsuReplacesTheRepeatReadyBeforeItAndTheRepeatSpendsIt()
    {
        At(100);
        Press(7488);
        Press(36966);
        Assert.That(player.HasStatus(3852), Is.False);
        Press(36968);
        Assert.That(player.HasStatus(4218), Is.False);
    }

    [Test]
    public void IaijutsuLeaveMeikyoShisui()
    {
        At(100);
        Press(7499);
        Press(7489);   // Higanbana
        Press(36966);  // Tendo Setsugekka
        Assert.That(player.FindStatus(SamuraiStateHandler.MeikyoShisui)?.Stacks, Is.EqualTo(3));
        JobActions.ClearStatuses(player, 7481);   // Gekko
        Assert.That(player.FindStatus(SamuraiStateHandler.MeikyoShisui)?.Stacks, Is.EqualTo(2));
        JobActions.ClearStatuses(player, 7486);   // Enpi
        JobActions.ClearStatuses(player, 7480);   // the last stack still counts for the press that spends it
        Assert.That(player.HasStatus(SamuraiStateHandler.MeikyoShisui), Is.False);
        Assert.That(SamuraiStateHandler.IgnoresComboOrder(7480), Is.True);
        JobActions.ClearStatuses(player, 7481);
        Assert.That(SamuraiStateHandler.IgnoresComboOrder(7481), Is.False);
    }

    [Test]
    public void DeliriumFreesThreeBloodspillers()
    {
        At(80);
        Press(7390);
        for (var i = 0; i < 3; i++)
        {
            Assert.That(JobActions.IsFree(player, 7392), Is.True);
            Press(7392);
        }
        Assert.That(JobActions.IsFree(player, 7392), Is.False);
    }

    // The step the client asks for: 1 and 2 for the Gnashing Fang route, 3 for Noble Blood, 4 for Lion Heart.
    [Test]
    public void ReignOfBeastsOpensNobleBloodThenLionHeart()
    {
        At(100);
        foreach (var (action, step) in new[] { (36937u, 3), (36938u, 4), (36939u, 0), (16146u, 1), (16147u, 2), (16150u, 0) })
        {
            Press(action);
            Assert.That(Gauge->Gunbreaker.AmmoComboStep, Is.EqualTo(step), $"after {action}");
        }
        Press(36937);
        Press(16137);   // Keen Edge
        Assert.That(Gauge->Gunbreaker.AmmoComboStep, Is.Zero);
    }

    [TestCase(80, 2)]
    [TestCase(100, 3)]
    public void BloodfestFillsTheSyncedCartridges(int level, int cartridges)
    {
        At(level);
        Press(16164);
        Assert.That(Gauge->Gunbreaker.Ammo, Is.EqualTo(cartridges));
    }

    [Test]
    public void JoltJudgesTheLeadBeforeThePress()
    {
        At(100);
        Gauge->RedMage.WhiteMana = 50;
        Gauge->RedMage.BlackMana = 21;
        Press(37004);
        Assert.That((Gauge->RedMage.WhiteMana, Gauge->RedMage.BlackMana), Is.EqualTo(((byte)52, (byte)23)));
    }

    [TestCase(7477u)]
    [TestCase(7483u)]
    public void TheFirstWeaponskillsPayKenkiBeforeTheirUpgrades(uint action)
    {
        At(80);
        Press(action);
        Assert.That(Gauge->Samurai.Kenki, Is.EqualTo(5));
    }

    [TestCase(70, 0)]
    [TestCase(80, 1)]
    public void MeditationStacksStartWithShoha(int level, int stacks)
    {
        At(level);
        Press(7487);
        Assert.That(Gauge->Samurai.MeditationStacks, Is.EqualTo(stacks));
    }

    [Test]
    public void VerholyUnderALeadOfBlackIsSureOfItsProc()
    {
        At(80);
        for (var i = 0; i < 10; i++)
        {
            Gauge->RedMage.WhiteMana = 20;
            Gauge->RedMage.BlackMana = 25;
            Press(7526);
            Assert.That(player.HasStatus(1235), Is.True);
            Assert.That(Gauge->RedMage.WhiteMana, Is.EqualTo(31));
            player.RemoveStatus(1235);
        }
    }

    [Test]
    public void AccelerationMakesTheProcSure()
    {
        At(80);
        for (var i = 0; i < 20; i++)
        {
            Press(7518);
            Press(7505);
            Assert.That(player.HasStatus(1234), Is.True);
            Assert.That(player.HasStatus(RedMageStateHandler.Acceleration), Is.False);
            player.RemoveStatus(1234);
        }
    }

    // Strengths and times the sheet gives by level.
    [TestCase(70, 24291u, 2607, 375, 30f)]
    [TestCase(90, 24291u, 2607, 540, 30f)]
    [TestCase(80, 24292u, 2609, 230, 30f)]
    [TestCase(90, 24292u, 2609, 320, 30f)]
    [TestCase(100, 37034u, 2609, 360, 30f)]
    [TestCase(90, 16889u, 1951, 10, 15f)]
    [TestCase(100, 16889u, 1951, 15, 15f)]
    [TestCase(80, 7521u, 1971, 5, 30f)]
    [TestCase(90, 7521u, 1971, 6, 30f)]
    public void StatusesFollowTheLevel(int level, uint action, int status, int param, float seconds)
    {
        At(level);
        TakeASeat();
        Press(action);
        var given = player.ActiveStatuses.FirstOrDefault(s => s.StatusId == status);
        Assert.That(given?.StatusParam, Is.EqualTo(param));
        Assert.That(given!.RemainingTime, Is.EqualTo(seconds));
    }

    [Test]
    public void ZoeEnlargesTheNextBarrier()
    {
        At(90);
        TakeASeat();
        Press(24300);
        Press(24291);
        Assert.That(player.ActiveStatuses.Single(s => s.StatusId == 2607).StatusParam, Is.EqualTo(810));
        Assert.That(player.HasStatus(2611), Is.False);
    }

    [Test]
    public void TaurocholeReplacesKerachole()
    {
        At(90);
        TakeASeat();
        Press(24298);
        Press(24303);
        Assert.That(player.HasStatus(2619), Is.True);
        Assert.That(player.HasStatus(2618), Is.False);
    }

    // Stopped but not left, a press still lands; the player goes back to the inn without it.
    [Test]
    public void LeavingTakesStatusesAndSpentManaOffThePlayer()
    {
        var client = Natives.BattleCharas.LocalPlayer;
        player.AddStatus(2604);   // Kardia, which never runs out
        player.SetMana(1000);
        Assert.That(client.Mana, Is.EqualTo(1000));
        player.Despawn();
        Assert.That(client.Mana, Is.EqualTo(client.MaxMana));
        Assert.That(player.HasStatus(2604), Is.False);
    }

    [Test]
    public void OnlyMagicAttacksSpendManafication()
    {
        At(100);
        Press(7521);
        Press(7514);   // Vercure
        Press(7517);   // Fleche
        Assert.That(player.FindStatus(RedMageStateHandler.Manafication)?.StatusParam, Is.EqualTo(6));
        Press(7527);   // how many are left is the client's sheet's to say: the suite's newer one has no stacks
        Assert.That(player.FindStatus(RedMageStateHandler.Manafication)?.StatusParam ?? 0, Is.LessThan(6));
    }

    [Test]
    public void HammersLeaveHyperphantasiaAlone()
    {
        At(100);
        Press(34675);
        Press(34678);
        Press(34688);
        Assert.That(player.FindStatus(PictomancerStateHandler.Hyperphantasia)?.Stacks, Is.EqualTo(5));
        Press(34653);
        Press(34663);
        Press(34681);
        Assert.That(player.FindStatus(PictomancerStateHandler.Hyperphantasia)?.Stacks, Is.EqualTo(2));
    }

    [Test]
    public void TheFirstHitUnderTengentsuLeavesItsForesight()
    {
        At(100);
        Press(36962);
        SamuraiStateHandler.OnDamageTaken(player);
        Assert.That(player.HasStatus(SamuraiStateHandler.Tengentsu), Is.False);
        Assert.That(player.HasStatus(SamuraiStateHandler.TengentsuForesight), Is.True);
    }

    [TestCase(0f, 30f)]
    [TestCase(20f, 50f)]
    [TestCase(45f, 60f)]
    public void DarksideExtendsToAMinute(float remaining, float extended)
        => Assert.That(DarkKnightStateHandler.ExtendDarkside(remaining), Is.EqualTo(extended));

    [TestCase(4, 1, false, 5)]
    [TestCase(5, 1, false, 5)]
    [TestCase(5, 2, true, 7)]
    [TestCase(10, 1, true, 10)]
    [TestCase(8, 1, false, 8)]   // what Brotherhood banked stays after it ends
    public void ChakraIsCappedByBrotherhood(int current, int gained, bool brotherhood, int expected)
        => Assert.That(MonkStateHandler.OpenChakra(current, gained, brotherhood), Is.EqualTo(expected));

    [TestCase(7, 60, 30, 7)]
    [TestCase(7, 29, 60, 3)]
    [TestCase(-20, 20, 60, -20)]
    public void AManaColourFarBehindGainsHalf(int amount, int own, int other, int expected)
        => Assert.That(RedMageStateHandler.GainFor(amount, own, other), Is.EqualTo(expected));

    [TestCase(SenFlags.None, 0)]
    [TestCase(SenFlags.Setsu | SenFlags.Ka, 2)]
    [TestCase(SenFlags.Setsu | SenFlags.Getsu | SenFlags.Ka, 3)]
    public void HagakureCountsEachSen(SenFlags sen, int count) => Assert.That(SamuraiStateHandler.SenCount(sen), Is.EqualTo(count));

    // As JobActionHandler resolves a press.
    // What reaches the party looks for its members in the game's own world.
    private void TakeASeat()
    {
        var game = new Game();
        DalamudServices.Install(nameof(Plugin.Game), game);
        game.World.SeatParty([new PlayerSlot(), null, null, null, null, null, null, null]);
        player = game.World.Party.Player!;
    }

    private void Press(uint action)
    {
        JobActions.ClearStatuses(player, action);
        JobActions.ApplyEffects(player, action, (ulong)player.GameObjectId, new Random(1));
    }

    private static void At(int level)
    {
        PlayerAtLevel.Level = (byte)level;
        DalamudServices.Install(nameof(Plugin.ObjectTable), DispatchProxy.Create<IObjectTable, Objects>());
    }

    private static void HandleGaugeWith(PacketDispatcherPointers.HandleActorGaugePacketDelegate handler)
        => typeof(PacketDispatcherPointers).GetProperty(nameof(PacketDispatcherPointers.HandleActorGaugePacket))!.SetValue(null, handler);

    public class Objects : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method?.Name == "get_LocalPlayer" ? Create<IPlayerCharacter, PlayerAtLevel>() : null;
    }

    public class PlayerAtLevel : DispatchProxy
    {
        internal static byte Level;
        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method?.Name == "get_Level" ? Level : null;
    }
}
