using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea;

public static class TeaActions
{
    private static readonly VulnSpec MagicallyVulnerable = VulnerableTo(StatusId.MagicVulnerabilityUp).VulnerableTo(StatusId.VulnerabilityUp);
    private static readonly VulnSpec PhysicallyVulnerable = VulnerableTo(StatusId.PhysicalVulnerabilityUp).VulnerableTo(StatusId.VulnerabilityUp);

    // -- Limit Cut --
    public static readonly EnemyAction HawkBlaster = new(ActionId.HawkBlaster)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction AlphaSword = new(ActionId.AlphaSword)
    {
        Cast = new() { AnimationLock = 1.5f },
        Area = new() { Size = MathF.PI / 4f },
        Effects =
        [
            Damage(PhysicallyVulnerable), 
            ApplyStatus(StatusId.MagicVulnerabilityUp, 10f, amplitude: 88),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, 17f, amplitude: 88),
            Knockback(KnockbackId.AlphaSword, ignoresKbi: false),
        ],
        Timing = new() { ImpactDelay = 0.31f },
    };

    public static readonly EnemyAction SuperBlasstyCharge = new(ActionId.SuperBlasstyCharge)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects =
        [
            Damage(PhysicallyVulnerable),
            ApplyStatus(StatusId.MagicVulnerabilityUp, 10f, amplitude: 88),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, 17f, amplitude: 88),
            On(NotFacingCaster, Knockback(KnockbackId.SuperBlasstyCharge, ignoresKbi: false)),
        ],
        Timing = new() { ImpactDelay = 0.53f },
    };

    public static readonly EnemyAction JKick = new(ActionId.JKick)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 1.16f },
    };

    // -- P2 --

    public static readonly EnemyAction Whirlwind = new(ActionId.Whirlwind)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 1.24f },
    };

    public static readonly EnemyAction WhirlwindWithDamageUp = Whirlwind with
    {
        Effects = [Damage(Lethal)],
        DeathExplanation = "the Plasma Shield wasn't broken",
    };

    public static readonly EnemyAction HawkBlasterP2 = HawkBlaster with { ActionId = ActionId.HawkBlasterP2 };

    public static readonly EnemyAction PhotonHit = new(ActionId.PhotonHit)
    {
        Effects = [Damage(Harmless)],
        Timing = new() { ImpactDelay = 0.62f },
    };

    public static readonly EnemyAction SpinCrusher = new(ActionId.SpinCrusher)
    {
        Cast = new() { AnimationLock = 3.1f },
        Area = new() { Size = MathF.PI / 4f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.5f },
    };

    private const float ResistanceDownSeconds = 31f;

    public static readonly EnemyAction CrashingWave = new(ActionId.CrashingWave)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects =
        [
            Damage(VulnerableTo(StatusId.WaterResistanceDownII), split: Distribution.Stack(3)),
            On(Front(1), ApplyStatus(StatusId.WaterResistanceDownII, ResistanceDownSeconds, atImpact: true)),
        ],
        Timing = new() { ImpactDelay = 0.6f },
    };

    // Two share it. It also hits harder with everyone it catches: three live, four don't.
    public static readonly EnemyAction CrashingThunder = new(ActionId.CrashingThunder)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects =
        [
            Damage(VulnerableTo(StatusId.LightningResistanceDownII)),
            new FilteredEffect([Damage(Lethal)], (_, hits) => hits.Count is < 2 or > 3 ? hits : []),
            On(Front(1), ApplyStatus(StatusId.LightningResistanceDownII, ResistanceDownSeconds, atImpact: true)),
        ],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction PunishingWave = new(ActionId.PunishingWave)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Compressed Water's holder died",
    };

    public static readonly EnemyAction PunishingThunder = PunishingWave with
    {
        ActionId = ActionId.PunishingThunder,
        DeathExplanation = "Compressed Lightning's holder died",
    };

    public static readonly EnemyAction Drainage = new(ActionId.Drainage)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.49f },
        DeathExplanation = "too close to a Liquid Rage",
    };

    public static readonly EnemyAction SevereContamination = new(ActionId.SevereContamination)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.49f },
        DeathExplanation = "a Liquid Rage was neither frozen nor burnt",
    };

    public static readonly EnemyAction EarthMissile = HawkBlaster with { ActionId = ActionId.EarthMissile };
    public static readonly EnemyAction HiddenMinefield = HawkBlaster with { ActionId = ActionId.HiddenMinefield };

    public static readonly EnemyAction EarthMissileIce = new(ActionId.EarthMissileIce)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [On(OnlyCastTarget, Damage()), On(ExceptCastTarget, Damage(Lethal))],
        Timing = new() { ImpactDelay = 0.62f },
    };

    public static readonly EnemyAction HiddenMine = new(ActionId.HiddenMine)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.31f },
    };

    public static readonly EnemyAction HiddenMineShrapnel = new(ActionId.HiddenMineShrapnel)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "nobody set off a Hidden Mine",
    };

    // UNVERIFIED: 90 degrees wide.
    public static readonly EnemyAction FlarethrowerCone = new(ActionId.FlarethrowerCone)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = MathF.PI / 4f },
        Effects = [On(Front(1), Damage(TankBuster), ApplyStatus(StatusId.FireResistanceDownII, 6f)), On(BehindFront(1), Damage(Lethal))],
        Timing = new() { ImpactDelay = 0.85f },
    };

    public static readonly EnemyAction PropellerWind = new(ActionId.PropellerWind)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "not behind the Gelid Gaol",
    };

    public static readonly EnemyAction Gavel = new(ActionId.Gavel)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 1.32f },
    };

    public static readonly EnemyAction FinalSentenceForTouching = FinalSentence("touched a different nisi");
    public static readonly EnemyAction FinalSentenceAtGavel = FinalSentence("a nisi didn't match its Final Judgment");

    private static EnemyAction FinalSentence(string explanation) => new(ActionId.FinalSentence)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = explanation,
    };

    public static readonly EnemyAction DoubleRocketPunch = new(ActionId.DoubleRocketPunch)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(TankBuster, split: Distribution.Stack(2))],
        Timing = new() { ImpactDelay = 1.11f },
    };

    // -- Temporal Stasis --

    // UNVERIFIED: 90 degrees wide.
    public static readonly EnemyAction AlphaSwordStasis = new(ActionId.AlphaSwordStasis)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 4f },
        Effects =
        [
            Damage(PhysicallyVulnerable),
            ApplyStatus(StatusId.MagicVulnerabilityUp, 5f),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, 5f),
        ],
        Timing = new() { ImpactDelay = 0.31f },
    };

    // UNVERIFIED: 90 degrees wide.
    public static readonly EnemyAction FlarethrowerStasis = new(ActionId.FlarethrowerStasis)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = MathF.PI / 4f },
        Effects = [Damage(MagicallyVulnerable.VulnerableTo(StatusId.FireResistanceDownII)), ApplyStatus(StatusId.FireResistanceDownII, 6f)],
        Timing = new() { ImpactDelay = 0.85f },
    };

    public static readonly EnemyAction PlaintOfSeverityStasis = new(ActionId.PlaintOfSeverity)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(), ApplyStatus(StatusId.MagicVulnerabilityUp, 4f), ApplyStatus(StatusId.PhysicalVulnerabilityUp, 11f)],
        Timing = new() { ImpactDelay = 0.62f },
    };

    public static readonly EnemyAction PlaintOfSuretyObeyed = PlaintOfSurety(Harmless);

    public static readonly EnemyAction HouseArrestDisobeyed = PlaintOfSurety(Lethal) with
    {
        DeathExplanation = "too far from the red/green tether's partner",
    };

    public static readonly EnemyAction RestrainingOrderDisobeyed = PlaintOfSurety(Lethal) with
    {
        DeathExplanation = "too close to the blue tether's partner",
    };

    private static EnemyAction PlaintOfSurety(Severity severity) => new(ActionId.PlaintOfSurety)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [On(OnlyCastTarget, Damage(severity))],
        Timing = new() { ImpactDelay = 0.66f },
    };

    // -- Wormhole --

    public static readonly EnemyAction EyeOfTheChakram = new(ActionId.EyeOfTheChakram)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.15f },
    };

    // A player standing in both stacks: retail kills everyone in both stacks. Simplified here to kill
    // only that player.
    public static readonly EnemyAction Enumeration = new(ActionId.Enumeration)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { AdjustTargets = Targets.Enumeration(3) },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "an Enumeration takes exactly 3, and nobody in both",
    };

    public static readonly EnemyAction SuperJumpHit = new(ActionId.SuperJumpHit)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [On(OnlyCastTarget, Damage()), On(ExceptCastTarget, Damage(Lethal))],
        Timing = new() { ImpactDelay = 0.98f },
    };

    // UNVERIFIED: 90 degrees wide.
    public static readonly EnemyAction ApocalypticRayHit = new(ActionId.ApocalypticRayHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 4f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.18f },
    };

    // -- Boss-body casts --
    public static readonly EnemyAction WormholeFormation = BodyCast(ActionId.WormholeFormation, 3.1f);
    public static readonly EnemyAction LinkUp = BodyCast(ActionId.LinkUp, 2.1f);
    public static readonly EnemyAction VoidOfRepentance = BodyCast(ActionId.VoidOfRepentance, 2.1f);
    public static readonly EnemyAction SuperJump = BodyCast(ActionId.SuperJump, 0.2f);
    public static readonly EnemyAction ApocalypticRay = BodyCast(ActionId.ApocalypticRay, 7.1f);
    public static readonly EnemyAction MissileCommand = BodyCast(ActionId.MissileCommand, 3.1f);

    private static EnemyAction BodyCast(uint actionId, float animationLock) => new(actionId)
    {
        Cast = new() { AnimationLock = animationLock },
        Effects = [Unknown3D()],
    };

    public static readonly EnemyAction LimitCutP3 = new(ActionId.LimitCutP3)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 0.97f },
        Effects = [SetCasterAnimationState(1, 1)],
    };

    public static readonly EnemyAction SacramentWormhole = new(ActionId.SacramentWormhole)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    // It knocks back; UNVERIFIED that it does so only when the target isn't facing Cruise Chaser.
    public static readonly EnemyAction SuperBlasstyChargeP3 = SuperBlasstyCharge with
    {
        ActionId = ActionId.SuperBlasstyChargeP3,
        Cast = new() { AnimationLock = 1.7f },
    };

    public static readonly EnemyAction Confession = new(ActionId.Confession)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "a wormhole nobody soaked",
    };

    public static readonly EnemyAction Repentance1 = Repentance(ActionId.Repentance1);
    public static readonly EnemyAction Repentance2 = Repentance(ActionId.Repentance2);
    public static readonly EnemyAction Repentance3 = Repentance(ActionId.Repentance3);

    private static EnemyAction Repentance(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            Damage(MagicallyVulnerable),
            ApplyStatus(StatusId.MagicVulnerabilityUp, 10f, amplitude: 88),
            ApplyStatus(StatusId.VulnerabilityUp, 3f, amplitude: 88),
        ],
        Timing = new() { ImpactDelay = 0.15f },
    };
    
    public static readonly EnemyAction IncineratingHeat = new(ActionId.IncineratingHeat)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [Damage(split: Distribution.Stack(8))],
        Timing = new() { ImpactDelay = 1.10f },
    };

    // -- Fate Calibrations -- damage delays and animation locks are UNVERIFIED throughout.

    // Severity lands on its holder alone and kills one still vulnerable from another verdict.
    private const float VerdictVulnerability = 2f;

    public static readonly EnemyAction PlaintOfObloquy = new(ActionId.PlaintOfObloquy)
    {
        Effects = [On(OnlyCastTarget, Damage()), On(ExceptCastTarget, Damage(Lethal)), ApplyStatus(StatusId.VulnerabilityUp, VerdictVulnerability)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction PlaintOfSolidarity = new(ActionId.PlaintOfSolidarity)
    {
        Effects = [Damage(split: Distribution.Stack(3)), ApplyStatus(StatusId.VulnerabilityUp, VerdictVulnerability)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction PlaintOfSeverity = new(ActionId.PlaintOfSeverity)
    {
        Effects = [Damage(VulnerableTo(StatusId.VulnerabilityUp))],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction OrdainedMotionDisobeyed = Execution(ActionId.OrdainedMotionDisobeyed) with
    {
        DeathExplanation = "standing still",
    };

    public static readonly EnemyAction OrdainedStillnessDisobeyed = Execution(ActionId.OrdainedStillnessDisobeyed) with
    {
        DeathExplanation = "moving or acting",
    };

    public static readonly EnemyAction DivineRetributionLight = Execution(ActionId.DivineRetributionLight) with
    {
        DeathExplanation = "reached the light beacon",
    };

    public static readonly EnemyAction DivineRetributionDark = Execution(ActionId.DivineRetributionDark) with
    {
        DeathExplanation = "too far from the dark beacon",
    };

    public static readonly EnemyAction LightBeaconLost = Execution(ActionId.DivineRetributionLight) with
    {
        DeathExplanation = "the light beacon died",
    };

    public static readonly EnemyAction DarkBeaconLost = Execution(ActionId.DivineRetributionDark) with
    {
        DeathExplanation = "the dark beacon died",
    };

    private static EnemyAction Execution(uint actionId) => new(actionId)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction SacramentAlpha = new(ActionId.SacramentAlpha)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction JJump = new(ActionId.JJump)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [On(OnlyCastTarget, Damage(VulnerableTo(StatusId.VulnerabilityUp))), On(ExceptCastTarget, Damage(Lethal)), ApplyStatus(StatusId.VulnerabilityUp, VerdictVulnerability)],
        Timing = new() { ImpactDelay = 0.98f },
    };

    public static readonly EnemyAction IndividualReprobation = new(ActionId.IndividualReprobation)
    {
        Effects = [On(OnlyCastTarget, Damage()), On(ExceptCastTarget, Damage(Lethal))],
        Timing = new() { ImpactDelay = 0.6f },
    };

    // Standing in both stacks is what the vulnerability punishes.
    public static readonly EnemyAction CollectiveReprobation = new(ActionId.CollectiveReprobation)
    {
        Effects =
        [
            Damage(VulnerableTo(StatusId.VulnerabilityUp), split: Distribution.Stack(4)),
            ApplyStatus(StatusId.VulnerabilityUp, VerdictVulnerability),
        ],
        Timing = new() { ImpactDelay = 0.6f },
    };

    // Three live through it, fewer only with everything the party has to mitigate it.
    public static readonly EnemyAction FinalWordCollectiveReprobation = CollectiveReprobation with
    {
        Effects =
        [
            Damage(VulnerableTo(StatusId.VulnerabilityUp), split: Distribution.Stack(3)),
            ApplyStatus(StatusId.VulnerabilityUp, VerdictVulnerability),
        ],
    };

    public static readonly EnemyAction RadiantSacrament = new(ActionId.RadiantSacrament)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = 8f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
    };
}
