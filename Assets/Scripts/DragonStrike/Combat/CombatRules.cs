namespace DragonStrike
{
    public enum EnemyType
    {
        Red,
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
        EnemyDefeated,
        PlayerHit,
        NoEffect,
    }

    public enum StrikeOutcome
    {
        EnemyDefeated,
        EnemyRepelled,
        EnemyWaits,
        PlayerHit,
    }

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
