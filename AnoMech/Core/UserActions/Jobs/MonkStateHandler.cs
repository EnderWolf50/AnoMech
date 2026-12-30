using System;
using System.Linq;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.SimObjects;
using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Core.UserActions.Jobs;

// Monk's Beast Chakra / Masterful Blitz gauge — three ordered BeastChakra slots, the Nadi bitfield and
// the blitz-window timer — and the Fury stacks packed into BeastChakraStacks (Opo-opo bits 0-1,
// Raptor 2-3, Coeurl 4-5). A scalar ResourceGauge can't hold this. It also opens Chakra, whose cap is
// Brotherhood's. Every Form / Perfect Balance / Formless Fist status stays in the JobActions data table
// (do not write them here), as does spending Chakra.
//
// Beast Chakra opens ONLY inside the Perfect Balance window — verified from the PB tooltip ("Grants
// Opo-opo/Coeurl/Raptor Chakra depending on the form changed to"); the form GCDs themselves grant
// none. The PB status (110, 3 stacks) is the game's window counter, but JobActionHandler runs before
// us and already decremented it on the current GCD, so it reads 0 on the third build GCD — we track
// the three build-GCDs with our own counter instead of reading the status.
internal sealed unsafe class MonkStateHandler : IUserActionHandler
{
    internal const ushort MeditativeBrotherhood = 1182, RiddleOfEarth = 1179, EarthsResolve = 1180;
    private const ushort OpoOpoForm = 107, FormlessFist = 2513, PerfectBalance = 110;
    private const uint SixSidedStar = 16476;
    private const int ChakraCap = 5, BrotherhoodChakraCap = 10;

    // An ordinary weaponskill's chance to crit, which no gear stat reaches the sim for.
    private const float CritRate = 0.25f;
    private const float BrotherhoodRate = 0.20f;
    private const float PartyGcd = 2.5f;

    private static readonly AnyWeaponskillPredicate Weaponskill = new();
    private readonly Random rng = new();
    private float untilPartyGcd;
    private int blitzBuildGcdsLeft;

    private const uint Bootshine = 53, TrueStrike = 54, SnapPunch = 56, TwinSnakes = 61, Demolish = 66, DragonKick = 74;
    private const uint LeapingOpo = 36945, RisingRaptor = 36946, PouncingCoeurl = 36947;
    private const int OpoOpoFury = 0, RaptorFury = 2, CoeurlFury = 4;
    private const int TwinSnakesFuryLevel = 30;

    // The chance a crit opens a Chakra: Deep Meditation, then its upgrade.
    internal static float CritChakraRate(int level) => level < 38 ? 0f : level < 74 ? 0.80f : 1f;

    // The chance Meditative Brotherhood opens one for the monk's own weaponskill; Enhanced Brotherhood makes it sure.
    internal static float BrotherhoodChakraRate(int level) => level < 88 ? BrotherhoodRate : 1f;

    internal static int OpenChakra(int current, int gained, bool brotherhood)
        => Math.Max(current, Math.Min(brotherhood ? BrotherhoodChakraCap : ChakraCap, current + gained));

    private static bool InOpoOpoForm()
        => JobActions.HeldAtPress(OpoOpoForm) || JobActions.HeldAtPress(FormlessFist) || JobActions.HeldAtPress(PerfectBalance);

    private int ChakraFrom(uint actionId, ulong targetId, SimPlayer player)
    {
        // Meditation: one, or all five out of combat.
        if (actionId is >= 36940 and <= 36943) return Plugin.Condition[ConditionFlag.InCombat] ? 1 : ChakraCap;
        if (!Weaponskill.Matches(actionId) || actionId == SixSidedStar
            || ActionTargets.Hostile(new ActionContext(actionId, targetId, player, rng)).Count == 0) return 0;
        var level = PlayerJob.Level;
        var crit = actionId is Bootshine or LeapingOpo && InOpoOpoForm() ? 1f : CritRate;
        var gained = rng.NextSingle() < crit * CritChakraRate(level) ? 1 : 0;
        if (JobActions.HeldAtPress(MeditativeBrotherhood) && rng.NextSingle() < BrotherhoodChakraRate(level)) gained++;
        return gained;
    }

    // The rest of the party under Brotherhood opens Chakra too; bots press nothing, so each is taken to
    // land one GCD every 2.5s.
    private int PartyChakra(float deltaSeconds)
    {
        if (Plugin.Game is not { Player: { } player } game || !player.HasStatus(MeditativeBrotherhood) || game.Paused) return 0;
        untilPartyGcd -= deltaSeconds * game.EventTimeScale;
        if (untilPartyGcd > 0f) return 0;
        untilPartyGcd += PartyGcd;
        if (!game.World.Children.OfType<SimEnemy>().Any(e => e.IsActive && e.Targetable && !e.Dead && e.SpawnConfig.IsHostile)) return 0;
        return game.World.Party.ActiveMembers().Count(member => !ReferenceEquals(member, player) && !member.Dead
            && member.FindStatus(MeditativeBrotherhood, player.GameObjectId) != null && rng.NextSingle() < BrotherhoodRate);
    }

    internal static void OnDamageTaken(SimCharacter target)
    {
        if (target is SimPlayer player && player.HasStatus(RiddleOfEarth)) player.AddStatus(EarthsResolve, 15f);
    }

    public void OnAction(ActionType actionType, uint actionId, ulong targetId)
    {
        if (actionType != ActionType.Action) return;
        if (PlayerJob.Current != JobId.Monk || Plugin.Game?.Player is not { } player) return;
        var chakra = ChakraFrom(actionId, targetId, player);
        using var edit = JobGaugeEdit.Begin();
        var jgm = edit.Gauge;
        if (jgm == null) return;
        var g = &jgm->Monk;
        Fury(g, actionId);
        if (actionId == SixSidedStar) g->Chakra = 0;
        else if (chakra > 0) g->Chakra = (byte)OpenChakra(g->Chakra, chakra, player.HasStatus(MeditativeBrotherhood));

        switch (actionId)
        {
            case 69:   // Perfect Balance opens the free-form build window (3 GCDs / 20s)
                blitzBuildGcdsLeft = 3;
                g->BlitzTimeRemaining = 20000;
                break;

            // Opo-opo form GCDs (Bootshine / Leaping Opo, Dragon Kick, Arm / Shadow of the Destroyer):
            case 53 or 36945 or 74 or 62 or 25767: OpenChakra(g, BeastChakraType.OpoOpo); break;
            // Raptor form GCDs (True Strike / Rising Raptor, Twin Snakes, Four-point Fury):
            case 54 or 36946 or 61 or 16473: OpenChakra(g, BeastChakraType.Raptor); break;
            // Coeurl form GCDs (Snap Punch / Pouncing Coeurl, Demolish, Rockbreaker):
            case 56 or 36947 or 66 or 70: OpenChakra(g, BeastChakraType.Coeurl); break;

            // Masterful Blitz base + the finishers it resolves to, at every level (Elixir Field / Burst,
            // Celestial Revolution, Flint Strike / Rising Phoenix, Tornado Kick / Phantom Rush): open a
            // Nadi and clear the chakra.
            case 25764 or 3545 or 36948 or 25765 or 25882 or 25768 or 3543 or 25769: ReleaseBlitz(g); break;
        }
    }

    public void OnScenarioStart()
    {
        blitzBuildGcdsLeft = 0;
        untilPartyGcd = PartyGcd;
    }

    // The window also closes on its own timer; tick it so the gauge countdown stays honest and stops
    // generation if the player is slow. Built chakra is kept (Masterful Blitz has no separate gate).
    public void OnTick(float deltaSeconds)
    {
        if (PlayerJob.Current != JobId.Monk) return;
        var partyChakra = PartyChakra(deltaSeconds);
        using var edit = JobGaugeEdit.Begin();
        var jgm = edit.Gauge;
        if (jgm == null) return;
        var g = &jgm->Monk;
        if (partyChakra > 0) g->Chakra = (byte)OpenChakra(g->Chakra, partyChakra, brotherhood: true);
        if (g->BlitzTimeRemaining == 0) return;

        var ms = g->BlitzTimeRemaining - deltaSeconds * 1000f;
        if (ms <= 0f) { g->BlitzTimeRemaining = 0; blitzBuildGcdsLeft = 0; }
        else g->BlitzTimeRemaining = (ushort)ms;
    }

    private void OpenChakra(MonkGauge* g, BeastChakraType type)
    {
        if (blitzBuildGcdsLeft <= 0) return;   // chakra only opens during Perfect Balance
        blitzBuildGcdsLeft--;

        if (g->BeastChakra1 == BeastChakraType.None) g->BeastChakra1 = type;
        else if (g->BeastChakra2 == BeastChakraType.None) g->BeastChakra2 = type;
        else if (g->BeastChakra3 == BeastChakraType.None) g->BeastChakra3 = type;
    }

    // Nadi opened is set by the three chakra types (Masterful Blitz tooltip): all-same -> Elixir Burst
    // (Lunar); all-distinct -> Rising Phoenix (Solar); two types -> Celestial Revolution (Lunar, or
    // Solar if Lunar is already open). With both Nadi already open it is Phantom Rush, which spends them.
    private void ReleaseBlitz(MonkGauge* g)
    {
        var nadi = g->Nadi;
        if (nadi.HasFlag(NadiFlags.Lunar) && nadi.HasFlag(NadiFlags.Solar))
            g->Nadi = default;   // Phantom Rush consumes both Nadi
        else
        {
            var distinct = DistinctChakra(g);
            if (distinct <= 1) g->Nadi |= NadiFlags.Lunar;
            else if (distinct >= 3) g->Nadi |= NadiFlags.Solar;
            else g->Nadi |= nadi.HasFlag(NadiFlags.Lunar) ? NadiFlags.Solar : NadiFlags.Lunar;
        }

        g->BeastChakra1 = g->BeastChakra2 = g->BeastChakra3 = BeastChakraType.None;
        blitzBuildGcdsLeft = 0;
    }

    private static int DistinctChakra(MonkGauge* g)
    {
        var a = g->BeastChakra1; var b = g->BeastChakra2; var c = g->BeastChakra3;
        var n = 0;
        if (a != BeastChakraType.None) n++;
        if (b != BeastChakraType.None && b != a) n++;
        if (c != BeastChakraType.None && c != a && c != b) n++;
        return n;
    }

    // Dragon Kick, Twin Snakes and Demolish fill their form's Fury; the form's other weaponskill spends a
    // stack for its bonus.
    private static void Fury(MonkGauge* g, uint actionId)
    {
        switch (actionId)
        {
            case DragonKick when InOpoOpoForm(): SetFury(g, OpoOpoFury, 1); break;
            case TwinSnakes when Plugin.ObjectTable.LocalPlayer?.Level >= TwinSnakesFuryLevel: SetFury(g, RaptorFury, 1); break;
            case Demolish: SetFury(g, CoeurlFury, 2); break;
            case Bootshine or LeapingOpo: SetFury(g, OpoOpoFury, FuryOf(g, OpoOpoFury) - 1); break;
            case TrueStrike or RisingRaptor: SetFury(g, RaptorFury, FuryOf(g, RaptorFury) - 1); break;
            case SnapPunch or PouncingCoeurl: SetFury(g, CoeurlFury, FuryOf(g, CoeurlFury) - 1); break;
        }
    }

    private static int FuryOf(MonkGauge* g, int shift) => (g->BeastChakraStacks >> shift) & 3;

    private static void SetFury(MonkGauge* g, int shift, int stacks)
        => g->BeastChakraStacks = (byte)((g->BeastChakraStacks & ~(3 << shift)) | (Math.Max(stacks, 0) << shift));
}
