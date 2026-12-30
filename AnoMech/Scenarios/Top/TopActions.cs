using System;
using System.Linq;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.Top;

public static class TopActions
{
    private static readonly VulnSpec MagicVulns = VulnSpec.None
        .VulnerableTo(StatusId.MagicVulnerabilityUp)
        .VulnerableTo(StatusId.VulnerabilityUp)
        .VulnerableTo(StatusId.MagicVulnerabilityUpMini, minStacks: 2);


    private static readonly RuinSpec ComeRuin = new((2, StatusId.TwiceComeRuin), (3, StatusId.TriceComeRuin));

    private static IEnemyActionEffect ApplyMagicVuln(float duration) => ApplyStatus(StatusId.MagicVulnerabilityUp, duration, amplitude: 1500);

    // -- Sword/shield/leg/staff body forms --
    public static readonly EnemyAction EfficientBladework = new(ActionId.EfficientBladework)
    {
        Cast = new() { OmenDelay = Duration.OmegaAttackOmenDelay, AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 0.9f },
        Effects = [Damage(Lethal)],
    };

    public static readonly EnemyAction BeyondStrength = new(ActionId.BeyondStrength)
    {
        Cast = new() { OmenDelay = Duration.OmegaAttackOmenDelay, AnimationLock = 3.1f },
        Area = new() { Size = Geometry.BeyondStrengthSafeRadius },
        Effects = [Damage(Lethal)],
    };

    public static readonly EnemyAction OptimizedBlizzardIII = new(ActionId.OptimizedBlizzardIII)
    {
        Cast = new() { OmenDelay = Duration.OmegaAttackOmenDelay, AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 1.14f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    // Visual only: the two helpers' SuperliminalSteelL/R deal the damage.
    public static readonly EnemyAction SuperliminalSteel = new(ActionId.SuperliminalSteel)
    {
        Cast = new() { AnimationLock = 3.1f },
    };

    public static readonly EnemyAction SuperliminalSteelL = SuperliminalSteelSide(ActionId.SuperliminalSteelOmenL);
    public static readonly EnemyAction SuperliminalSteelR = SuperliminalSteelSide(ActionId.SuperliminalSteelOmenR);

    private static EnemyAction SuperliminalSteelSide(uint actionId) => new(actionId)
    {
        Cast = new() { OmenDelay = Duration.OmegaAttackOmenDelay, AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.48f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction BeyondDefense = new(ActionId.BeyondDefenseAOE)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 0.76f },
        Effects =
        [
            On(ExceptCastTarget, Damage(Lethal)),
            On(OnlyCastTarget, Damage()),
            On(OnlyCastTarget, ApplyRuin(ComeRuin, 2, 6.96f)),
        ],
    };

    public static readonly EnemyAction PilePitch = new(ActionId.PilePitch)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 0.8f },
        Effects = [Damage(MagicVulns, split: Stack(3)), ApplyRuin(ComeRuin, 2, 6.96f)],
    };

    // -- Omega-M / Omega-F form swaps --
    public static readonly EnemyAction SubjectSimulationF = FormSwap(ActionId.SubjectSimulationF, 2.1f, 1.07f, 0x06, (StatusId.Superfluid, Transformation.Superfluid));
    public static readonly EnemyAction SubjectSimulationM = FormSwap(ActionId.SubjectSimulationM, 2.1f, 1.63f, 0x05, (StatusId.Superfluid, Transformation.Superfluid));
    public static readonly EnemyAction SubjectSimulationFDynamis = FormSwap(ActionId.SubjectSimulationFDynamis, 2.1f, 1.09f, 0x06, (StatusId.Superfluid, Transformation.Superfluid));
    public static readonly EnemyAction SubjectSimulationFWarpDown = FormSwap(ActionId.SubjectSimulationFWarpDown, 4.1f, 0.54f, 0x0B);
    public static readonly EnemyAction Unknown7b17 = FormSwap(ActionId.Unknown7b17, 4.1f, 0.65f, 0x0B);
    public static readonly EnemyAction Unknown7b1d = FormSwap(ActionId.Unknown7b1d, 4.1f, 3.30f, 0x06, (StatusId.OmegaM_D7E, Transformation.OmegaM));
    public static readonly EnemyAction SubjectSimulationFWarpUp = FormSwap(ActionId.SubjectSimulationFWarpUp, 4.1f, 3.65f, 0x05, (StatusId.OmegaF, Transformation.OmegaF));
    public static readonly EnemyAction Unknown7f30 = FormSwap(ActionId.Unknown7f30, 4.1f, 3.69f, 0x05, (StatusId.OmegaF, Transformation.OmegaFDynamis));
    public static readonly EnemyAction Unknown7b1f = FormSwap(ActionId.Unknown7b1f, 2.1f, 0.79f, 0x0B);
    public static readonly EnemyAction Unknown7b20 = FormSwap(ActionId.Unknown7b20, 2.1f, 0.61f, 0x0B);

    private static EnemyAction FormSwap(uint actionId, float animationLock, float impactDelay, byte modelState, (ushort Status, ushort Transformation)? form = null) => new(actionId)
    {
        Cast = new() { AnimationLock = animationLock },
        Timing = new() { ImpactDelay = impactDelay },
        Effects = form is { } f
            ? [ApplyStatus(f.Status, 0f, statusParam: f.Transformation), SetCasterModelState(modelState)]
            : [SetCasterModelState(modelState)],
    };

    public static readonly EnemyAction Discharger = new(ActionId.Discharger)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 0.77f },
        Effects = [Knockback(KnockbackId.Discharger, knockbackDelay: 0.73f)],
    };

    public static readonly EnemyAction OptimizedFireIII = new(ActionId.OptimizedFireIII)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.62f },
        Effects = [Damage(MagicVulns), ApplyMagicVuln(1.96f)],
    };

    // -- Wave Cannon / Oversampled / Diffuse --
    public static readonly EnemyAction OversampledWaveCannon = new(ActionId.OversampledWaveCannonAoe)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.64f },
        Effects =
        [
            Damage(MagicVulns),
            ApplyMagicVuln(4.96f),
            ApplyRuin(ComeRuin, 2, 6.96f),
        ],
    };

    public static readonly EnemyAction WaveCannon = new(ActionId.WaveCannonAoe)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.66f },
        Effects = [Damage(MagicVulns), ApplyMagicVuln(1.96f)],
    };

    public static readonly EnemyAction DiffuseWaveCannon = new(ActionId.OmegaDiffuseWaveCannonAOE)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 3f },
        Timing = new() { ImpactDelay = 0.48f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    // -- Omega-specific --
    public static readonly EnemyAction RunMiOmegaVersion = new(ActionId.RunMiOmegaVersion)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 1.16f },
        Effects = [Damage(MagicVulns)],
    };

    public static readonly EnemyAction Blaster = new(ActionId.BlasterAoe)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.64f },
        Effects =
        [
            Damage(MagicVulns),
            // amplitude UNVERIFIED: retail's byte read as signed.
            ApplyStatus(StatusId.HPPenalty, 3f, atImpact: true, amplitude: -99),
            ApplyRuin(ComeRuin, 2, 10.96f),
            ApplyMagicVuln(4.96f),
        ],
    };

    // -- Towers --
    public static readonly EnemyAction StorageViolationSolo = StorageViolation(ActionId.StorageViolationSolo, 0.63f);
    public static readonly EnemyAction StorageViolationPair = StorageViolation(ActionId.StorageViolationPair, 0.66f);

    private static EnemyAction StorageViolation(uint actionId, float impactDelay) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = impactDelay },
        Effects =
        [
            Damage(MagicVulns),
            ApplyRuin(ComeRuin, 2, 10.96f),
            RemoveStatus(StatusId.Looper, inActionEffect: false),
        ],
    };

    public static readonly EnemyAction StorageViolationObliteration = new(ActionId.StorageViolationObliteration)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.67f },
        Effects = [Damage(MagicVulns, Lethal)],
        DeathExplanation = "tower unfilled",
    };

    // -- P1 Program Loop --
    // Only those with a Looper are hit.
    public static readonly EnemyAction StorageViolationP1 = StorageViolationSolo with
    {
        Area = new() { AdjustTargets = HavingStatus(StatusId.Looper) },
        Effects =
        [
            .. StorageViolationSolo.Effects,
            RemoveStatus(StatusId.FirstInLine),
            RemoveStatus(StatusId.SecondInLine),
            RemoveStatus(StatusId.ThirdInLine),
            RemoveStatus(StatusId.FourthInLine),
        ],
    };

    public static readonly EnemyAction StorageViolationObliterationP1 = StorageViolationObliteration with
    {
        Effects = [Damage(MagicVulns), ApplyRuin(ComeRuin, 2, 10.96f)],
    };

    public static readonly EnemyAction BlasterP1 = new(ActionId.Blaster_7B0A)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.62f },
        Effects =
        [
            Damage(MagicVulns),
            ApplyRuin(ComeRuin, 2, 10.96f),
            ApplyStatus(StatusId.HPPenalty, 9f, atImpact: true),
        ],
    };

    // -- P1 Pantokrator --
    // UNVERIFIED: the ImpactDelay and AnimationLock of all of these.
    public static readonly EnemyAction FirstFlameThrower = AvoidableHit(ActionId.FlameThrower_7B0D, omenDelay: 0f);
    public static readonly EnemyAction FlameThrower = AvoidableHit(ActionId.FlameThrower, omenDelay: 2f);
    public static readonly EnemyAction BallisticImpact = AvoidableHit(ActionId.BallisticImpact, omenDelay: 0f);

    private static EnemyAction AvoidableHit(uint actionId, float omenDelay) => new(actionId)
    {
        Cast = new() { OmenDelay = omenDelay, AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.6f },
        Effects = [Damage(MagicVulns), ApplyStatus(StatusId.DamageDown, 180f, atImpact: true)],
    };

    public static readonly EnemyAction GuidedMissileKyrios = new(ActionId.GuidedMissileKyrios)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.6f },
        Effects = [Damage(MagicVulns), ApplyStatus(StatusId.MagicVulnerabilityUp, 1.96f)],
    };

    public static readonly EnemyAction CondensedWaveCannonKyrios = new(ActionId.CondensedWaveCannonKyrios)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.6f },
        Effects = [Damage(MagicVulns, split: Stack(3)), ApplyStatus(StatusId.MagicVulnerabilityUp, 1.96f)],
    };

    public static readonly EnemyAction WaveCannonKyrios = new(ActionId.WaveCannonKyrios)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.6f },
        Effects = [Damage(MagicVulns), ApplyStatus(StatusId.MagicVulnerabilityUp, 9.96f)],
    };

    // Two cones at once, so whoever takes both needs to be invulnerable.
    public static readonly EnemyAction DiffuseWaveCannonKyrios = new(ActionId.DiffuseWaveCannonKyrios)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 3f },
        Timing = new() { ImpactDelay = 0.6f },
        Effects = [Damage(VulnerableTo(StatusId.MagicVulnerabilityUp, requiredMitigation: 1f), TankBuster), ApplyStatus(StatusId.MagicVulnerabilityUp, 1.96f)],
    };

    // -- Hyper Pulse --
    public static readonly EnemyAction HyperPulseSigma = new(ActionId.HyperPulseSigma)
    {
        Cast = new() { AnimationLock = 2.1f },
        Timing = new() { ImpactDelay = 0.48f },
        Effects = [Damage(MagicVulns), ApplyMagicVuln(4.96f)],
    };

    public static readonly EnemyAction HyperPulseCharging = new(ActionId.HyperPulseDeltaCharging)
    {
        Timing = new() { ImpactDelay = 0.79f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction HyperPulseShoot = new(ActionId.HyperPulseDeltaShoot)
    {
        Timing = new() { ImpactDelay = 0.49f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    // -- Delta-specific --
    public static readonly EnemyAction RunMiDeltaVersion = new(ActionId.RunMiDeltaVersion)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 1.15f },
        Effects = [Damage(MagicVulns)],
    };

    public static readonly EnemyAction DeltaExplosion = new(ActionId.DeltaExplosion)
    {
        Cast = new() { AnimationLock = 2.1f },
        Timing = new() { ImpactDelay = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction DeltaUnmitigatedExplosion = new(ActionId.DeltaUnmitigatedExplosion)
    {
        Timing = new() { ImpactDelay = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction SwivelCannonLeft = SwivelCannon(ActionId.SwivelCannonL, MathF.PI / 2);
    public static readonly EnemyAction SwivelCannonRight = SwivelCannon(ActionId.SwivelCannonR, -MathF.PI / 2);

    private static EnemyAction SwivelCannon(uint actionId, float rotation) => new(actionId)
    {
        Cast = new() { OmenDelay = 8.0f, Rotation = rotation, AnimationLock = 3.1f },
        Area = new() { Size = Geometry.SwivelCannonHalfAngle },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction HwTetherBreak = new(ActionId.HwTetherBreak)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.63f },
        Effects =
        [
            Damage(MagicVulns),
            // amplitude UNVERIFIED: 244 or 500, both send the same byte.
            ApplyStatus(StatusId.MagicVulnerabilityUpMini, Duration.HwTetherBreakStack, amplitude: 244),
            ApplyRuin(ComeRuin, 3, Duration.HwTetherBreakStack),
        ],
    };

    public static readonly EnemyAction HwTetherFail = new(ActionId.HwTetherFail)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.63f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    // -- Sigma-specific --
    public static readonly EnemyAction RunMiSigmaVersion = new(ActionId.RunMiSigmaVersion)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 1.03f },
        Effects = [Damage(MagicVulns)],
    };

    public static readonly EnemyAction RearLasersCharging = new(ActionId.RearLasersCharging)
    {
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction RearLasersShoot = new(ActionId.RearLasersShoot)
    {
        Effects = [Damage(MagicVulns, Lethal)],
    };

    // -- Hello World --
    public static readonly EnemyAction HelloWorldFail = new(ActionId.HelloWorldFail)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.63f },
        Effects = [Damage(MagicVulns, Lethal)],
        DeathExplanation = "Failed Hello World mechanic",
    };

    public static readonly EnemyAction HelloNearWorld = HelloWorldSoak(ActionId.HelloNearWorld, 0.63f);
    public static readonly EnemyAction HelloNearWorldJump = HelloWorldSoak(ActionId.HelloNearWorldJump, 0.61f);
    public static readonly EnemyAction HelloDistantWorld = HelloWorldSoak(ActionId.HelloDistantWorld, 0.63f);
    public static readonly EnemyAction HelloDistantWorldJump = HelloWorldSoak(ActionId.HelloDistantWorldJump, 0.61f);

    private static EnemyAction HelloWorldSoak(uint actionId, float impactDelay) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = impactDelay },
        Effects =
        [
            Damage(MagicVulns, split: Exactly(1)),
            ApplyStatus(StatusId.QuickeningDynamis, 0f),
            ApplyMagicVuln(4.96f),
        ],
    };

    // -- Optical Unit --
    public static readonly EnemyAction OpticalLaser = new(ActionId.OpticalLaser)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.48f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    // -- P2 Party Synergy --
    public static readonly EnemyAction Spotlight = new(ActionId.Spotlight)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.6f },
        Effects = [Damage(MagicVulns, split: Stack(4)), ApplyMagicVuln(1.96f)],
    };

    // -- P3 Intermission --
    public static readonly EnemyAction SniperCannon = new(ActionId.SniperCannon)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            On(ExceptCastTarget, Damage(Lethal)),
            On(OnlyCastTarget, Damage(MagicVulns)),
            On(OnlyCastTarget, ApplyStatus(StatusId.MagicVulnerabilityUp, 1.96f)),
        ],
    };

    public static readonly EnemyAction HighPoweredSniperCannon = new(ActionId.HighPoweredSniperCannon)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, split: Stack(2)), ApplyStatus(StatusId.MagicVulnerabilityUp, 1.96f)],
    };

    public static readonly EnemyAction ColossalBlow = new(ActionId.ColossalBlow)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
    };

    public static readonly EnemyAction WaveRepeater1 = new(ActionId.WaveRepeater1)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction WaveRepeater2 = WaveRepeaterRing(ActionId.WaveRepeater2, 6f);
    public static readonly EnemyAction WaveRepeater3 = WaveRepeaterRing(ActionId.WaveRepeater3, 12f);
    public static readonly EnemyAction WaveRepeater4 = WaveRepeaterRing(ActionId.WaveRepeater4, 18f);

    private static EnemyAction WaveRepeaterRing(uint actionId, float innerRadius) => new(actionId)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = innerRadius },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    // -- P4 Blue Screen --
    public static readonly EnemyAction P4WaveCannonProtean = new(ActionId.P4WaveCannonProtean)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns), ApplyStatus(StatusId.MagicVulnerabilityUp, 1.96f)],
    };

    public static readonly EnemyAction P4WaveCannonLingeringLine = new(ActionId.WaveCannon_7B80)
    {
        Cast = new() { OmenDelay = 4.3f, AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction P4WaveCannonStack = new(ActionId.P4WaveCannonStack)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, split: Stack(4)), ApplyStatus(StatusId.MagicVulnerabilityUp, 1.96f)],
    };

    // Survivable: it kills only when the boss's HP is still too high, and the DPS check is left out.
    public static readonly EnemyAction BlueScreenAoe = new(ActionId.BlueScreenAoe)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns)],
    };

    // -- P6 Wave Cannon 2 --
    public static readonly EnemyAction CosmoArrow = new(ActionId.CosmoArrow)
    {
        Cast = new() { AnimationLock = 8.1f },
    };

    public static readonly EnemyAction Inhale = new(ActionId.Inhale)
    {
        Cast = new() { AnimationLock = 2.1f },
    };

    public static readonly EnemyAction CosmoArrowOmen = new(ActionId.CosmoArrowOmen)
    {
        Cast = new() { OmenDelay = 2.0f, AnimationLock = 2.1f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction CosmoArrowLine = new(ActionId.CosmoArrowDamage)
    {
        Cast = new() { AnimationLock = 2.1f },
        Timing = new() { ImpactDelay = 0.63f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction AlphaOmegaWaveCannon = new(ActionId.WaveCannon_7BA9)
    {
        Cast = new() { AnimationLock = 0.2f },
    };

    public static readonly EnemyAction WaveCannonProtean = new(ActionId.WaveCannonProtean)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.64f },
        Effects = [Damage(MagicVulns), ApplyMagicVuln(1.96f)],
    };

    public static readonly EnemyAction WaveCannonWildCharge = new(ActionId.WaveCannonWildCharge)
    {
        Cast = new() { AnimationLock = 4.1f },
        Timing = new() { ImpactDelay = 0.78f },
        Effects = [Damage(MagicVulns, split: WildCharge(front: 2, min: 8, frontHit: TankBuster))],
    };

    // -- P6 Alpha Omega --
    // How much of the hit the tank's own mitigation has to take off, by cast.
    private static readonly float[] CosmoDiveMitigation = [0.36f, 0.43f];
    private static readonly float[] WildChargeMitigation = [0.51f, 0.43f];

    private static readonly VulnSpec UnderTankLimitBreak3 = ProtectedBy(StatusId.LastBastion)
        .ProtectedBy(StatusId.LandWaker).ProtectedBy(StatusId.DarkForce).ProtectedBy(StatusId.GunmetalSoul);

    public static readonly EnemyAction CosmoMemory = new(ActionId.CosmoMemory)
    {
        Cast = new() { AnimationLock = 4.1f },
        Timing = new() { ImpactDelay = 1.96f },
        Effects = [Damage(UnderTankLimitBreak3, Lethal)],
    };

    public static readonly EnemyAction MagicNumber = new(ActionId.MagicNumber)
    {
        Cast = new() { AnimationLock = 5.1f },
        Timing = new() { ImpactDelay = 1.96f },
        Effects = [Damage(UnderTankLimitBreak3, Lethal), ApplyStatus(StatusId.MagicNumber, 6f, atImpact: true)],
    };

    public static readonly EnemyAction RunMi = new(ActionId.RunMi)
    {
        Cast = new() { AnimationLock = 16.1f },
        Effects = [Damage()],
    };

    public static readonly EnemyAction FlashGale = new(ActionId.FlashGale)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.62f },
        Effects = [Damage(MagicVulns, TankBuster), ApplyStatus(StatusId.MagicVulnerabilityUp, 1.96f)],
    };

    public static readonly EnemyAction CosmoDive = new(ActionId.CosmoDive)
    {
        Cast = new() { AnimationLock = 9.1f },
    };

    public static readonly EnemyAction[] CosmoDiveTankbusters = [.. CosmoDiveMitigation.Select(mitigation => new EnemyAction(ActionId.CosmoDive_7BA7)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.62f },
        Effects = [Damage(MagicVulns, TankBuster.MinMit(mitigation)), ApplyStatus(StatusId.MagicVulnerabilityUp, 1.96f)],
    })];

    public static readonly EnemyAction CosmoDiveStack = new(ActionId.CosmoDive_7BA8)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.62f },
        Effects = [Damage(MagicVulns, split: Stack(6)), ApplyStatus(StatusId.MagicVulnerabilityUp, 1.96f)],
    };

    public static readonly EnemyAction[] WildCharges = [.. WildChargeMitigation.Select(mitigation => WaveCannonWildCharge with
    {
        Effects = [Damage(MagicVulns, split: WildCharge(front: 2, min: 8, frontHit: TankBuster.MinMit(mitigation)))],
    })];

    public static readonly EnemyAction UnlimitedWaveCannon = new(ActionId.UnlimitedWaveCannon)
    {
        Cast = new() { AnimationLock = 5.1f },
    };

    public static readonly EnemyAction ExaflareFirst = LethalCircle(ActionId.WaveCannon_7BAD);
    public static readonly EnemyAction ExaflareRest = LethalCircle(ActionId.WaveCannon_7BAE);
    public static readonly EnemyAction UnlimitedWaveCannonPuddle = LethalCircle(ActionId.WaveCannon_7BAF);
    public static readonly EnemyAction CosmoMeteorPuddle = LethalCircle(ActionId.CosmoMeteorPuddle);

    private static EnemyAction LethalCircle(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.62f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction CosmoMeteor = new(ActionId.CosmoMeteor)
    {
        Cast = new() { AnimationLock = 3.1f },
    };

    public static readonly EnemyAction CosmoMeteorSpread = new(ActionId.CosmoMeteorSpread)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.62f },
        Effects = [Damage(MagicVulns), ApplyStatus(StatusId.MagicVulnerabilityUp, 1.96f)],
    };

    public static readonly EnemyAction CosmoMeteorStack = new(ActionId.CosmoMeteorStack)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.62f },
        Effects = [Damage(MagicVulns, split: Stack(5))],
    };

    // UNVERIFIED: how close is lethal; no replay shows anyone inside 20y.
    public static readonly EnemyAction CosmoMeteorFlare = new(ActionId.CosmoMeteorFlare)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.62f },
        Effects = [On(OnlyCastTarget, Damage(MagicVulns)), On(ExceptCastTarget, Damage(MagicVulns, split: Falloff(20f)))],
    };

    public static readonly EnemyAction CosmoMeteorEnrage = new(ActionId.CosmoMeteorEnrage)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        DeathExplanation = "the limit break that clears them never came",
    };

    // -- P3 Hello World --
    public static readonly EnemyAction AutoAttackP3 = new(ActionId.AutoAttackP3)
    {
        Cast = new() { AnimationLock = 0.1f },
        Timing = new() { ImpactDelay = 0.8f },
        Effects = [Damage()],
    };

    public static readonly EnemyAction HelloWorld = new(ActionId.HelloWorld)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 1.26f },
        Effects = [Damage(MagicVulns)],
    };

    public static readonly EnemyAction CriticalError = new(ActionId.CriticalError)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 1.26f },
        Effects =
        [
            Damage(ProtectedBy(StatusId.HWImmuneDefamation), Lethal),
            RemoveStatus(StatusId.HWImmuneDefamation),
            ApplyStatus(StatusId.MagicVulnerabilityUp, 1f),
        ],
    };

    public static readonly EnemyAction CascadingLatentDefect = HelloWorldTower(ActionId.CascadingLatentDefect, StatusId.HWRedTower);
    public static readonly EnemyAction LatentPerformanceDefect = HelloWorldTower(ActionId.LatentPerformanceDefect, StatusId.HWBlueTower);

    private static EnemyAction HelloWorldTower(uint actionId, ushort debuff) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.92f },
        Effects = [Damage(Harmless), ApplyStatus(debuff, 10f, atImpact: true)],
    };

    // UNVERIFIED: never seen cast.
    public static readonly EnemyAction CascadingLatentDefectUnsoaked = HelloWorldWipe(ActionId.CascadingLatentDefectUnsoaked, 1f, "a tower went unsoaked");
    public static readonly EnemyAction LatentPerformanceDefectUnsoaked = HelloWorldWipe(ActionId.LatentPerformanceDefectUnsoaked, 1f, "a tower went unsoaked");

    // UNVERIFIED: the red one's damage delay, taken from the blue one's.
    public static readonly EnemyAction CascadingLatentDefectExpired = HelloWorldWipe(ActionId.CascadingLatentDefectExpired, 0.78f, "a tower debuff ran out before its rot");
    public static readonly EnemyAction LatentPerformanceDefectExpired = HelloWorldWipe(ActionId.LatentPerformanceDefectExpired, 0.78f, "a tower debuff ran out before its rot");

    private static EnemyAction HelloWorldWipe(uint actionId, float damageDelay, string explanation) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = damageDelay },
        Effects = [Damage(Lethal)],
        DeathExplanation = explanation,
    };

    public static readonly EnemyAction CriticalSynchronizationBug = new(ActionId.CriticalSynchronizationBug)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.67f },
        Effects =
        [
            Damage(MagicVulns, split: Stack(2)),
            ApplyStatus(StatusId.MagicVulnerabilityUp, 0.96f),
            RemoveStatus(StatusId.HWNeedStack),
        ],
    };

    public static readonly EnemyAction CriticalOverflowBug = new(ActionId.CriticalOverflowBug)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.65f },
        Effects =
        [
            Damage(MagicVulns),
            ApplyStatus(StatusId.MagicVulnerabilityUp, 0.96f),
            On(ExceptCastTarget, RemoveStatus(StatusId.HWNeedDefamation)),
        ],
    };

    public static readonly EnemyAction CriticalUnderflowBug = RotBurst(ActionId.CriticalUnderflowBug, StatusId.HWRedTower);
    public static readonly EnemyAction CriticalPerformanceBug = RotBurst(ActionId.CriticalPerformanceBug, StatusId.HWBlueTower);

    // Its holder takes nothing while carrying that colour's tower debuff, which the burst spends.
    // UNVERIFIED: that it kills a holder without one.
    private static EnemyAction RotBurst(uint actionId, ushort towerDebuff) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.63f },
        Effects =
        [
            On(OnlyCastTarget, On(HavingStatus(towerDebuff), Damage(Harmless))),
            On(OnlyCastTarget, On(NotHavingStatus(towerDebuff), Damage(Lethal))),
            On(ExceptCastTarget, Damage(Lethal)),
            On(OnlyCastTarget, RemoveStatus(towerDebuff)),
        ],
    };
}
