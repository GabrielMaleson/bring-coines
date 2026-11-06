namespace DragonStrike
{
    public enum EnemyType
    {
        /// <summary>Must be attacked. Punishes a raised guard.</summary>
        Red,
        /// <summary>Must be parried. Can't be pushed back by an attack.</summary>
        Blue,
    }

    public enum PlayerAction
    {
        None,
        Attack,
        Parry,
    }

    public enum AttackOutcome
    {
        /// <summary>The attack killed the enemy.</summary>
        EnemyDefeated,
        /// <summary>The enemy shrugged off the attack and countered.</summary>
        PlayerHit,
        /// <summary>The attack bounced off, but the dragon is invulnerable.</summary>
        NoEffect,
    }

    public enum StrikeOutcome
    {
        /// <summary>A parry blocked the strike and defeated the enemy (counts toward stats).</summary>
        EnemyDefeated,
        /// <summary>The dragon is invulnerable (after a revive); the enemy is knocked away.</summary>
        EnemyRepelled,
        /// <summary>A red enemy facing a raised guard holds position until it drops.</summary>
        EnemyWaits,
        /// <summary>The strike connected; the dragon is captured.</summary>
        PlayerHit,
    }

    /// <summary>
    /// Pure combat resolution for Variação A, kept free of Unity types so it can be unit-tested.
    ///  - Attack (horizontal swipe): defeats Red; Blue counters and hits.
    ///  - Parry  (vertical swipe):   blocks and defeats Blue; Red waits for the guard to drop, then hits.
    /// </summary>
    public static class CombatRules
    {
        public static PlayerAction ActionForSwipe(SwipeDirection direction) => direction switch
        {
            SwipeDirection.Left or SwipeDirection.Right => PlayerAction.Attack,
            SwipeDirection.Up or SwipeDirection.Down => PlayerAction.Parry,
            _ => PlayerAction.None,
        };

        public static AttackOutcome ResolveAttack(EnemyType target, bool dragonInvulnerable)
        {
            if (target == EnemyType.Red) return AttackOutcome.EnemyDefeated;
            return dragonInvulnerable ? AttackOutcome.NoEffect : AttackOutcome.PlayerHit;
        }

        public static StrikeOutcome ResolveStrike(EnemyType attacker, bool dragonParrying, bool dragonInvulnerable)
        {
            if (dragonInvulnerable) return StrikeOutcome.EnemyRepelled;
            if (dragonParrying)
                return attacker == EnemyType.Blue ? StrikeOutcome.EnemyDefeated : StrikeOutcome.EnemyWaits;
            return StrikeOutcome.PlayerHit;
        }
    }
}
