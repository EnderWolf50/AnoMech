using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;

namespace AnoMech.Scenarios.Tea;

// IDs and tunables shared by the phases of The Epic of Alexander (Ultimate).
public static class TeaConstants
{
    public const byte Level = 80;
    public const ushort ItemLevel = 475;

    public static IReadOnlyList<Waymark> CaviarWaymarks =>
    [
        new(WaymarkSlot.A,     new Vector3(     0f, 0f,  -13.9f)),
        new(WaymarkSlot.B,     new Vector3(  17.5f, 0f,      0f)),
        new(WaymarkSlot.C,     new Vector3(     0f, 0f,   13.7f)),
        new(WaymarkSlot.D,     new Vector3( -13.8f, 0f,      0f)),
        new(WaymarkSlot.One,   new Vector3(   7.4f, 0f,    7.4f)),
        new(WaymarkSlot.Two,   new Vector3(   7.4f, 0f,      0f)),
        new(WaymarkSlot.Three, new Vector3(  15.4f, 0f,    1.8f)),
        new(WaymarkSlot.Four,  new Vector3(  15.4f, 0f,   -1.7f)),
    ];

    public static IReadOnlyList<Waymark> PfTrinesWaymarks =>
    [
        new(WaymarkSlot.A,     new Vector3(     0f, 0f, -13.75f)),
        new(WaymarkSlot.B,     new Vector3( 13.75f, 0f,  -8.25f)),
        new(WaymarkSlot.C,     new Vector3(     0f, 0f,  13.75f)),
        new(WaymarkSlot.D,     new Vector3(-13.75f, 0f,      0f)),
        new(WaymarkSlot.One,   new Vector3(     8f, 0f,      0f)),
        new(WaymarkSlot.Two,   new Vector3( 13.75f, 0f,      0f)),
        new(WaymarkSlot.Three, new Vector3(     0f, 0f,      8f)),
        new(WaymarkSlot.Four,  new Vector3(     8f, 0f,      8f)),
    ];

    public static class BNpcBaseId
    {
        public const uint BruteJustice = 11340;
        public const uint SteamChakram = 11341;
        public const uint CruiseChaser = 11342;
        public const uint AlexanderPrime = 11347;
        public const uint PerfectAlexander = 11349;
        public const uint FateProjection = 11350;

        // P2
        public const uint LiquidRage = 11337;
        public const uint PlasmaShield = 11343;
        public const uint GelidGaol = 11393;
    }

    public static class BNpcNameId
    {
        public const uint BruteJustice = 9216;
        public const uint SteamChakram = 9217;
        public const uint CruiseChaser = 9218;
        public const uint AlexanderPrime = 9220;
        public const uint PerfectAlexander = 9042;

        // P2
        public const uint PlasmaShield = 8658;
        public const uint LiquidRage = 9213;
        public const uint GelidGaol = 9219;
    }

    public static class BNpcLayoutId
    {
        public const uint BruteJustice = 0x7C2580;
        public const uint SteamChakram = 0x7C2581;
        public const uint CruiseChaser = 0x7C2582;
        public const uint AlexanderPrime = 0x7C2586;
    }

    public static class EObjId
    {
        // The content director every real voidzone is bound to.
        public const uint DirectorEventId = 0x80037586;

        // The wormholes' three sizes, radius 8, 6 and 3: each soak swaps in the next.
        public const uint Wormhole1 = 0x1EA1DF;
        public const uint Wormhole2 = 0x1EA1E0;
        public const uint Wormhole3 = 0x1EA1E1;
        public const uint WormholesEntityId = 0x4000EC28u;

        // P2's voidzones: the two missiles', and the ice before and after it grows.
        public const uint EarthMissileVoidzone = 0x1E958C;
        public const uint SmallIceVoidzone = 0x1E958D;
        public const uint LargeIceVoidzone = 0x1E958E;
        public const uint MissileVoidzonesEntityId = 0x4000EC10u;
        public const uint IceVoidzonesEntityId = 0x4000EC12u;
    }

    public static class ActionId
    {
        // Limit Cut
        public const uint HawkBlaster = 18480;
        public const uint AlphaSword = 18484;
        public const uint SuperBlasstyCharge = 19279;
        public const uint JKick = 18516;

        // P2
        public const uint Whirlwind = 18882;
        public const uint JudgmentNisi = 18494;
        public const uint OpticalSight = 18479;
        public const uint HawkBlasterP2 = 18481;
        public const uint Photon = 18486;
        public const uint PhotonHit = 18487;
        public const uint SpinCrusher = 19058;
        public const uint CrashingWave = 18496;
        public const uint CrashingThunder = 18497;
        public const uint PunishingWave = 18498;
        public const uint PunishingThunder = 18499;
        public const uint Drainage = 18500;
        public const uint SevereContamination = 18891;
        public const uint EarthMissile = 18510;
        public const uint EarthMissileIce = 18511;
        public const uint HiddenMinefield = 18513;
        public const uint HiddenMine = 18514;
        public const uint HiddenMineShrapnel = 18515;
        public const uint Verdict = 18491;
        public const uint LimitCutP2 = 18483;
        public const uint Flarethrower = 18501;
        public const uint FlarethrowerCone = 18502;
        public const uint PropellerWind = 18482;
        public const uint Gavel = 18492;
        public const uint FinalSentence = 18493;
        public const uint DoubleRocketPunch = 18503;

        // Temporal Stasis
        public const uint TemporalStasis = 18522;
        public const uint AlphaSwordStasis = 18539;
        public const uint FlarethrowerStasis = 18540;

        // Wormhole's robots
        public const uint LinkUp = 18495;
        public const uint EyeOfTheChakram = 18517;
        public const uint MissileCommand = 18509;
        public const uint Enumeration = 18512;
        public const uint SuperJump = 18505;
        public const uint SuperJumpHit = 18506;
        public const uint ApocalypticRay = 18507;
        public const uint ApocalypticRayHit = 18508;

        // P3
        public const uint WormholeFormation = 18542;
        public const uint LimitCutP3 = 19215;
        public const uint VoidOfRepentance = 18534;
        public const uint SuperBlasstyChargeP3 = 18883;
        public const uint SacramentWormhole = 18519;
        public const uint Repentance1 = 18537;
        public const uint Repentance2 = 18536;
        public const uint Repentance3 = 18535;
        public const uint Confession = 18538;
        public const uint IncineratingHeat = 19025;

        // The Fate Calibrations' verdicts on the party
        public const uint PlaintOfObloquy = 18528;
        public const uint PlaintOfSeverity = 18529;
        public const uint PlaintOfSolidarity = 18530;
        public const uint PlaintOfSurety = 18531;

        // The Final Word
        public const uint FinalWord = 18557;
        public const uint OrdainedMotionCast = 18558;
        public const uint OrdainedStillnessCast = 18559;
        public const uint OpticalSightSpreadCast = 18570;
        public const uint OpticalSightStackCast = 18571;

        // Fate Calibration alpha
        public const uint FateProjectionAlpha = 18555;
        public const uint FateCalibrationAlpha = 18556;
        public const uint OrdainedMotion = 18859;
        public const uint OrdainedStillness = 18860;
        public const uint OrdainedMotionObeyed = 19039;
        public const uint OrdainedStillnessObeyed = 19040;
        public const uint OrdainedMotionDisobeyed = 18560;
        public const uint OrdainedStillnessDisobeyed = 18561;
        public const uint SacramentAlpha = 18569;

        // Fate Calibration beta
        public const uint FateProjectionBeta = 19219;
        public const uint FateCalibrationBeta = 19220;
        // UNVERIFIED which of the two goes with which beacon.
        public const uint DivineRetributionDark = 18562;
        public const uint DivineRetributionLight = 18563;
        public const uint JJump = 18565;
        public const uint RadiantSacrament = 18566;
        public const uint IndividualReprobation = 18572;
        public const uint CollectiveReprobation = 18573;
        public const uint OpticalSightSpread = 18861;
        public const uint OpticalSightStack = 18862;
    }

    // What the projections go through: nameless actions that only show.
    public static class FateActionId
    {
        public const uint FirstOrder = 18584;
        public const uint SecondOrder = 18858;
        public const uint FirstMotion = 19213;
        public const uint FirstStillness = 19214;
        public const uint SecondMotion = 18585;
        public const uint SecondStillness = 18586;
        public const uint Defamation = 18596;
        public const uint AggravatedAssault = 18597;
        public const uint SharedSentence = 18598;
        public const uint Sacrament = 18591;

        public const uint DarkRetribution = 18587;
        public const uint LightRetribution = 18588;
        public const uint JJump = 18589;
        public const uint RadiantSacrament = 18590;
        public const uint OpticalSightSpread = 18592;
        public const uint OpticalSightStack = 18593;
        public const uint IndividualReprobation = 18594;
        public const uint CollectiveReprobation = 18595;
    }

    public static class TetherId
    {
        // Red and green: the two must end up close.
        public const ushort HouseArrest = 28;
        // Blue: the two must end up far apart.
        public const ushort RestrainingOrder = 29;
        public const ushort FateProjection = 98;
    }

    public static class StatusId
    {
        public const ushort MagicVulnerabilityUp = 1138;
        public const ushort PhysicalVulnerabilityUp = 695;
        public const ushort EnigmaCodex = 2146;
        public const ushort VulnerabilityUp = 444;

        // P2, the nisis and Final Judgments in the order α, β, γ, δ.
        public static readonly ushort[] FinalDecreeNisi = [2222, 2223, 2137, 2138];
        public static readonly ushort[] FinalJudgment = [2224, 2225, 2139, 2140];
        public const ushort FinalJudgmentPenaltyIII = 1035;
        public const ushort CompressedWater = 2142;
        public const ushort CompressedLightning = 2143;
        public const ushort WaterResistanceDownII = 2144;
        public const ushort LightningResistanceDownII = 2145;
        public const ushort Frostbite = 285;
        public const ushort Sludge = 287;
        public const ushort DamageUp = 290;
        public const ushort Invincibility = 775;

        // Temporal Stasis
        public const ushort TemporalDisplacement = 1119;
        public const ushort AggravatedAssaultDecided = 1121;
        public const ushort FireResistanceDownII = 2098;

        // The light or dark orb over a projection, by its param.
        public const ushort FateOrb = 2195;

        // On both ends of Temporal Stasis' and β's tethers.
        public const ushort HouseArrestDecided = 1123;
        public const ushort RestrainingOrderDecided = 1124;

        // The Final Word's, which turn into the orders below.
        public const ushort ContactProhibitionDecided = 2152;
        public const ushort ContactRegulationDecided = 2153;
        public const ushort EscapeProhibitionDecided = 2154;
        public const ushort EscapeDetectionDecided = 2155;
        public const ushort ContactProhibitionOrdained = 3055;
        public const ushort ContactRegulationOrdained = 3056;
        public const ushort EscapeProhibitionOrdained = 3057;
        public const ushort EscapeDetectionOrdained = 3058;
    }

    // Limit Cut numbers 1..8.
    public static readonly uint[] LimitCutLockons = [79, 80, 81, 82, 83, 84, 85, 86];

    public static class LockonId
    {
        public const uint Enumeration = 65;
        public const uint OpticalSightStack = 62;
        public const uint OpticalSightSpread = 139;
        public const uint IncineratingHeat = 93;
        public const uint EarthMissileIce = 67;
        public const uint CompressedWater = 68;
        public const uint CompressedLightning = 69;
    }

    public static class KnockbackId
    {
        public const uint AlphaSword = 2;
        public const uint SuperBlasstyCharge = 3;
    }

    // InstanceContentTextData rows.
    public static class BattleTalkId
    {
        public const uint DesignationBlassty = 24000;
        public const uint BruteJusticeArrives = 24001;
        public const uint FinalJudgmentProtocol = 24002;
        public const uint GavelPasses = 24003;
        public const uint GavelFails = 24004;
        public const uint AlexanderPrimeArrives = 24005;
    }

    public static class Weather
    {
        public const byte FairSkies = 2;
        // Also named Fair Skies; the weather from J Kick on.
        public const byte FairSkiesP2 = 105;
        public const byte BeyondTime = 71;
        // Also named Beyond Time.
        public const byte BeyondTimeStopped = 72;
        public const byte BeyondTimeP4 = 108;
    }

    public static class Bgm
    {
        public const ushort P1 = 706;
        public const ushort P2 = 723;
        public const ushort TimeStop = 724;
        public const ushort P3 = 725;
        public const ushort P4 = 726;
    }

    // MapEffect slots 1..7 as every restart sets them.
    public static readonly ushort[] ArenaStates = [1, 4, 1, 4, 4, 4, 4];

    // The arena's SharedGroups, each bound to its own EObj, all in timeline state 4.
    public const uint ArenaEObjId = 2007457;
    public static readonly (uint Layout, uint Gimmick)[] ArenaLayouts =
    [
        (0x7C86C6, 0x7C5C3E), (0x7C86C8, 0x7C5C3F), (0x7C86C9, 0x7C5C40), (0x7C86CA, 0x7C5C41),
        (0x7C86CB, 0x7C5C42), (0x7C86CC, 0x7C5C43), (0x7C86CD, 0x7C5C44), (0x7C86CE, 0x7C5C45),
    ];

    public static class Geometry
    {
        // Crossing it kills; the wall a knockback stops at stands past it, about 23.5y out.
        public const float ArenaRadius = 20f;

        // Hawk Blaster pairs land this far out.
        public const float BlasterRadius = 14f;

        // Scenario-local position at `radius` along compass heading `degrees` (0 = north, clockwise).
        public static Vector3 OnCompass(float degrees, float radius)
        {
            var heading = float.DegreesToRadians(degrees);
            return new Vector3(radius * MathF.Sin(heading), 0f, -radius * MathF.Cos(heading));
        }
    }
}
