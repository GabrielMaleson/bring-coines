using NUnit.Framework;

namespace DragonStrike.Tests
{
    public class CombatRulesTests
    {
        [TestCase(SwipeDirection.Left, PlayerAction.Attack)]
        [TestCase(SwipeDirection.Right, PlayerAction.Attack)]
        [TestCase(SwipeDirection.Up, PlayerAction.Parry)]
        [TestCase(SwipeDirection.Down, PlayerAction.Parry)]
        [TestCase(SwipeDirection.None, PlayerAction.None)]
        public void Horizontal_swipe_attacks_and_vertical_swipe_parries(SwipeDirection dir, PlayerAction expected)
        {
            Assert.AreEqual(expected, CombatRules.ActionForSwipe(dir));
        }

        [Test]
        public void Attack_defeats_red()
        {
            Assert.AreEqual(AttackOutcome.EnemyDefeated, CombatRules.ResolveAttack(EnemyType.Red, false));
        }

        [Test]
        public void Attack_on_blue_gets_countered()
        {
            Assert.AreEqual(AttackOutcome.PlayerHit, CombatRules.ResolveAttack(EnemyType.Blue, false));
        }

        [Test]
        public void Attack_on_blue_while_invulnerable_has_no_effect()
        {
            Assert.AreEqual(AttackOutcome.NoEffect, CombatRules.ResolveAttack(EnemyType.Blue, true));
        }

        [Test]
        public void Parry_defeats_blue()
        {
            Assert.AreEqual(StrikeOutcome.EnemyDefeated, CombatRules.ResolveStrike(EnemyType.Blue, true, false));
        }

        [Test]
        public void Red_waits_for_guard_to_drop()
        {
            Assert.AreEqual(StrikeOutcome.EnemyWaits, CombatRules.ResolveStrike(EnemyType.Red, true, false));
        }

        [TestCase(EnemyType.Red)]
        [TestCase(EnemyType.Blue)]
        public void Unguarded_strike_hits(EnemyType type)
        {
            Assert.AreEqual(StrikeOutcome.PlayerHit, CombatRules.ResolveStrike(type, false, false));
        }

        [TestCase(EnemyType.Red, false)]
        [TestCase(EnemyType.Red, true)]
        [TestCase(EnemyType.Blue, false)]
        public void Invulnerability_repels_every_strike(EnemyType type, bool parrying)
        {
            Assert.AreEqual(StrikeOutcome.EnemyRepelled, CombatRules.ResolveStrike(type, parrying, true));
        }
    }
}
