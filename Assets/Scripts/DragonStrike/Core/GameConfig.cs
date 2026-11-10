using UnityEngine;

namespace DragonStrike
{
    /// <summary>
    /// Every tuning value for Variação A in one place.
    /// Create an asset via Assets > Create > Dragon Strike > Game Config and put it at
    /// Assets/Resources/GameConfig.asset to override the defaults below.
    /// </summary>
    [CreateAssetMenu(menuName = "Dragon Strike/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        public const string ResourcesPath = "GameConfig";

        [Header("General")]
        public string gameTitle = "Dragon Strike";
        [Tooltip("Builds the whole game at runtime in any scene that has no GameManager.")]
        public bool autoBootstrap = true;
        public int targetFrameRate = 60;

        [Header("Camera")]
        public float cameraOrthoSize = 6f;
        public Color backgroundColor = new Color(0.16f, 0.32f, 0.2f);

        [Header("Dragon")]
        public float dragonY = -3.5f;
        [Tooltip("Enemies closer than this (world units, in front of the dragon) can be hit by an attack.")]
        public float attackReach = 1.8f;
        [Tooltip("Enemies strike when they get this close to the dragon.")]
        public float strikeDistance = 0.8f;
        public float attackDuration = 0.15f;
        public float attackRecovery = 0.1f;
        [Tooltip("How long the parry window (invulnerability vs. blue enemies) lasts.")]
        public float parryDuration = 0.4f;
        public float parryRecovery = 0.15f;
        [Tooltip("A swipe made during an action is queued for this long.")]
        public float inputBufferTime = 0.15f;
        [Tooltip("Delay before a waiting red enemy strikes once the guard drops. 0 = instant punish.")]
        public float redPunishDelay = 0f;

        [Header("Difficulty — run speed (world units / s)")]
        public float startSpeed = 4f;
        public float speedAcceleration = 0.05f;
        public float maxSpeed = 12f;

        [Header("Difficulty — spawning")]
        public float spawnY = 7.5f;
        public float startSpawnInterval = 1.5f;
        public float spawnIntervalDecay = 0.008f;
        public float minSpawnInterval = 0.7f;
        [Range(0f, 0.5f)] public float spawnIntervalJitter = 0.15f;
        [Tooltip("Minimum vertical gap between two enemies. Keep above attackReach so only one enemy is ever in reach.")]
        public float minEnemyGap = 2.6f;
        [Range(0f, 1f)] public float startBlueChance = 0.35f;
        [Range(0f, 1f)] public float maxBlueChance = 0.5f;
        public float blueChanceRampTime = 120f;
        [Tooltip("Never spawn more than this many enemies of the same colour in a row.")]
        public int maxSameTypeStreak = 3;
        [Tooltip("Quiet time after a run starts or after a revive.")]
        public float spawnGraceTime = 0.8f;

        [Header("Revive (rewarded ad)")]
        public int maxRevivesPerRun = 1;
        public float reviveInvulnerability = 2f;
        [Range(0.1f, 1f)] public float reviveSlowMultiplier = 0.5f;
        public float reviveSlowRecoverTime = 3f;

        [Header("Ads (Unity Ads — IDs from the Unity Dashboard > Monetization)")]
        [Tooltip("Force the simulated ad even on device builds.")]
        public bool useMockAds = false;
        public bool adsTestMode = true;
        public string androidGameId = "";
        public string iosGameId = "";
        public string androidRewardedPlacement = "Rewarded_Android";
        public string iosRewardedPlacement = "Rewarded_iOS";

        public bool HasAdsGameIds =>
#if UNITY_IOS
            !string.IsNullOrEmpty(iosGameId);
#else
            !string.IsNullOrEmpty(androidGameId);
#endif

        [Header("Swipe")]
        [Tooltip("Minimum swipe length as a fraction of the screen's short side.")]
        [Range(0.01f, 0.3f)] public float minSwipeFraction = 0.06f;
        [Tooltip("Gestures held longer than this without becoming a swipe are ignored.")]
        public float maxSwipeTime = 0.6f;

        public float SpeedAt(float elapsed) =>
            Mathf.Min(maxSpeed, startSpeed + speedAcceleration * Mathf.Max(0f, elapsed));

        public float SpawnIntervalAt(float elapsed) =>
            Mathf.Max(minSpawnInterval, startSpawnInterval - spawnIntervalDecay * Mathf.Max(0f, elapsed));

        public float BlueChanceAt(float elapsed)
        {
            float t = blueChanceRampTime <= 0f ? 1f : Mathf.Clamp01(elapsed / blueChanceRampTime);
            return Mathf.Lerp(startBlueChance, maxBlueChance, t);
        }

        public static GameConfig LoadOrDefault()
        {
            var config = Resources.Load<GameConfig>(ResourcesPath);
            return config != null ? config : CreateInstance<GameConfig>();
        }
    }
}
