using AnoMech.Core.UserActions;

namespace AnoMech.Tests;

public sealed class PlayerComboTests
{
    // Pairs the game's own action texts name and the sheet's single prerequisite leaves out.
    [TestCase(78u, 75u, 16479u, TestName = "Vorpal Thrust after Raiden Thrust")]
    [TestCase(36954u, 75u, 16479u, TestName = "Lance Barrage after Raiden Thrust")]
    [TestCase(87u, 75u, 16479u, TestName = "Disembowel after Raiden Thrust")]
    [TestCase(36955u, 75u, 16479u, TestName = "Spiral Blow after Raiden Thrust")]
    [TestCase(7397u, 86u, 25770u, TestName = "Sonic Thrust after Draconian Fury")]
    [TestCase(36952u, 3554u, 3554u, TestName = "Drakesbane after Fang and Claw")]
    [TestCase(36952u, 3554u, 3556u, TestName = "Drakesbane after Wheeling Thrust")]
    [TestCase(16530u, 7525u, 7526u, TestName = "Scorch after Verholy")]
    [TestCase(7528u, 7504u, 7504u, TestName = "Enchanted Zwerchhau after Enchanted Riposte's marker")]
    public void ALegalPreviousStepContinuesTheCombo(uint action, uint prerequisite, uint previous)
        => Assert.That(PlayerCombo.Follows(action, prerequisite, previous), Is.True);

    [TestCase(36952u, 3554u, 25771u)]
    [TestCase(36955u, 75u, 25770u)]
    [TestCase(3554u, 84u, 3556u)]
    public void AnyOtherStepDoesNot(uint action, uint prerequisite, uint previous)
        => Assert.That(PlayerCombo.Follows(action, prerequisite, previous), Is.False);
}
