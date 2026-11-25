using UnityEngine;

namespace DragonStrike
{
    [CreateAssetMenu(menuName = "Dragon Strike/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("General")]
        public int targetFrameRate = 60;

        [Header("Dragon")]
        [Tooltip("Max distance in front of the dragon at which an attack hits.")]
        public float attackReach = 1.8f;
        [Tooltip("Distance in front of the dragon at which enemies strike.")]
        public float strikeDistance = 0.8f;
        public float attackDuration = 0.15f;
        public float attackRecovery = 0.1f;
        public float parryDuration = 0.4f;
        public float parryRecovery = 0.15f;
        public float inputBufferTime = 0.15f;
        [Tooltip("Delay before a waiting red enemy strikes once the guard drops.")]
        public float redPunishDelay = 0f;

        [Header("Speed")]
        public float startSpeed = 4f;
        public float speedAcceleration = 0.05f;
        public float maxSpeed = 12f;

        [Header("Spawning")]
        public float startSpawnInterval = 1.5f;
        public float spawnIntervalDecay = 0.008f;
        public float minSpawnInterval = 0.7f;
        [Range(0f, 0.5f)] public float spawnIntervalJitter = 0.15f;
        [Tooltip("Keep above attackReach so only one enemy is ever in reach.")]
        public float minEnemyGap = 2.6f;
        [Range(0f, 1f)] public float startBlueChance = 0.35f;
        [Range(0f, 1f)] public float maxBlueChance = 0.5f;
        public float blueChanceRampTime = 120f;
        public int maxSameTypeStreak = 3;
        public float spawnGraceTime = 0.8f;

        [Header("Revive")]
        public int maxRevivesPerRun = 1;
        public float reviveInvulnerability = 2f;
        [Range(0.1f, 1f)] public float reviveSlowMultiplier = 0.5f;
        public float reviveSlowRecoverTime = 3f;

        [Header("Swipe")]
        [Tooltip("Minimum swipe length as a fraction of the screen's short side.")]
        [Range(0.01f, 0.3f)] public float minSwipeFraction = 0.06f;
        public float maxSwipeTime = 0.6f;

        [Header("Hit Feedback")]
        public float shakeDuration = 0.3f;
        public float shakeStrength = 0.25f;

        public float SpeedAt(float elapsed) =>
            Mathf.Min(maxSpeed, startSpeed + speedAcceleration * Mathf.Max(0f, elapsed));

        public float SpawnIntervalAt(float elapsed) =>
            Mathf.Max(minSpawnInterval, startSpawnInterval - spawnIntervalDecay * Mathf.Max(0f, elapsed));

        public float BlueChanceAt(float elapsed)
        {
            float t = blueChanceRampTime <= 0f ? 1f : Mathf.Clamp01(elapsed / blueChanceRampTime);
            return Mathf.Lerp(startBlueChance, maxBlueChance, t);
        }
    }
}
