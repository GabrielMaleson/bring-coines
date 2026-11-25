using UnityEngine;

namespace DragonStrike
{
    [CreateAssetMenu(menuName = "Dragon Strike/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("General")]
        public int targetFrameRate = 60;

        [Header("Weak Attack (vertical swipe)")]
        [Min(1)] public int weakDamage = 2;
        [Tooltip("Hits the closest enemy within this distance.")]
        public float weakReach = 1.6f;
        public float weakDuration = 0.1f;
        public float weakRecovery = 0.08f;

        [Header("Strong Attack (horizontal swipe)")]
        [Min(1)] public int strongDamage = 1;
        [Tooltip("Hits every enemy within this distance.")]
        public float strongReach = 3f;
        public float strongDuration = 0.2f;
        public float strongRecovery = 0.2f;

        [Header("Parry (tap)")]
        public float parryDuration = 0.3f;
        public float parryRecovery = 0.2f;
        [Range(2f, 3f)] public float stunDuration = 2.5f;
        [Min(1)] public int stunnedDamageMultiplier = 2;

        [Header("Input")]
        public float inputBufferTime = 0.15f;
        [Tooltip("Minimum swipe length as a fraction of the screen's short side.")]
        [Range(0.01f, 0.3f)] public float minSwipeFraction = 0.06f;
        public float maxSwipeTime = 0.6f;
        public float maxTapTime = 0.25f;

        [Header("Lane")]
        [Tooltip("Distance in front of the dragon at which enemies stop and strike.")]
        public float strikeDistance = 0.8f;
        [Tooltip("Gap kept between queued enemies.")]
        public float enemySpacing = 0.9f;
        [Tooltip("The newest enemy must be this far from the spawn point before another spawns.")]
        public float minSpawnGap = 1.2f;
        public float spawnGraceTime = 0.8f;

        [Header("Score")]
        public int pointsPerTier = 100;
        public int pointsPerSecond = 10;
        public int pointsPerItem = 50;
        public int comboStepBonus = 25;
        [Tooltip("Max seconds between defeats to keep a combo going.")]
        public float comboWindow = 2f;

        [Header("Revive")]
        public int maxRevivesPerRun = 1;
        public float reviveInvulnerability = 2f;
        [Range(0.1f, 1f)] public float reviveSlowMultiplier = 0.5f;
        public float reviveSlowRecoverTime = 3f;

        [Header("Hit Feedback")]
        public float shakeDuration = 0.3f;
        public float shakeStrength = 0.25f;

        public int KillPoints(int tier) => Mathf.Max(1, tier) * pointsPerTier;
        public int ComboBonus(int combo) => Mathf.Max(0, combo - 1) * comboStepBonus;
        public int TimePoints(float seconds) => Mathf.FloorToInt(Mathf.Max(0f, seconds) * pointsPerSecond);
    }
}
