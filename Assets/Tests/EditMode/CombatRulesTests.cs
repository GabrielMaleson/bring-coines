using NUnit.Framework;

namespace DragonStrike.Tests
{
    public class CombatRulesTests
    {
        [TestCase(Gesture.SwipeUp, PlayerAction.WeakAttack)]
        [TestCase(Gesture.SwipeDown, PlayerAction.WeakAttack)]
        [TestCase(Gesture.SwipeLeft, PlayerAction.StrongAttack)]
        [TestCase(Gesture.SwipeRight, PlayerAction.StrongAttack)]
        [TestCase(Gesture.Tap, PlayerAction.Parry)]
        [TestCase(Gesture.None, PlayerAction.None)]
        public void Gestures_map_to_actions(Gesture gesture, PlayerAction expected)
        {
            Assert.AreEqual(expected, CombatRules.ActionForGesture(gesture));
        }

        [Test]
        public void Unguarded_strike_hits()
        {
            Assert.AreEqual(StrikeOutcome.PlayerHit, CombatRules.ResolveStrike(false, false, false, false));
        }

        [Test]
        public void Invulnerability_repels()
        {
            Assert.AreEqual(StrikeOutcome.Repelled, CombatRules.ResolveStrike(false, true, false, false));
        }

        [Test]
        public void Parry_stuns_by_default()
        {
            Assert.AreEqual(StrikeOutcome.ParryStun, CombatRules.ResolveStrike(true, false, false, false));
        }

        [Test]
        public void Parry_can_push_back()
        {
            Assert.AreEqual(StrikeOutcome.ParryPushBack, CombatRules.ResolveStrike(true, false, false, true));
        }

        [Test]
        public void Parry_defeat_takes_priority()
        {
            Assert.AreEqual(StrikeOutcome.ParryDefeat, CombatRules.ResolveStrike(true, true, true, true));
        }

        [TestCase(2, false, 2, 2)]
        [TestCase(2, true, 2, 4)]
        [TestCase(1, true, 0, 1)]
        public void Stunned_targets_take_multiplied_damage(int baseDamage, bool stunned, int multiplier, int expected)
        {
            Assert.AreEqual(expected, CombatRules.Damage(baseDamage, stunned, multiplier));
        }
    }
}
