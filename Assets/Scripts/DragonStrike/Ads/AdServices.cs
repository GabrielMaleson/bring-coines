using UnityEngine;

namespace DragonStrike
{
    /// <summary>Picks the ad implementation for the current platform.</summary>
    public static class AdServices
    {
        public static IAdService Create(GameObject host, GameConfig config)
        {
#if DRAGON_UNITY_ADS && !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            if (!config.useMockAds && config.HasAdsGameIds)
            {
                var service = host.AddComponent<UnityAdsService>();
                service.Init(config);
                return service;
            }
#endif
            // Editor, desktop, missing game IDs or package not installed: simulated ads.
            return host.AddComponent<MockAdService>();
        }
    }
}
