using UnityEngine;

namespace DragonStrike
{
    public enum PlayerAction
    {
        None,
        WeakAttack,
        StrongAttack,
        Parry,
    }

    public enum StrikeOutcome
    {
        PlayerHit,
        Repelled,
        ParryDefeat,
        ParryPushBack,
        ParryStun,
    }

    public static class CombatRules
    {
        public static PlayerAction ActionForGesture(Gesture gesture) => gesture switch
        {
            Gesture.SwipeUp or Gesture.SwipeDown => PlayerAction.WeakAttack,
            Gesture.SwipeLeft or Gesture.SwipeRight => PlayerAction.StrongAttack,
            Gesture.Tap => PlayerAction.Parry,
            _ => PlayerAction.None,
        };

        public static StrikeOutcome ResolveStrike(bool dragonParrying, bool dragonInvulnerable, bool parryDefeats, bool parryPushesBack)
        {
            if (dragonParrying)
            {
                if (parryDefeats) return StrikeOutcome.ParryDefeat;
                return parryPushesBack ? StrikeOutcome.ParryPushBack : StrikeOutcome.ParryStun;
            }
            return dragonInvulnerable ? StrikeOutcome.Repelled : StrikeOutcome.PlayerHit;
        }

        public static int Damage(int baseDamage, bool targetStunned, int stunnedMultiplier) =>
            targetStunned ? baseDamage * Mathf.Max(1, stunnedMultiplier) : baseDamage;
    }
}
