#if DRAGON_UNITY_ADS
using System;
using UnityEngine;
using UnityEngine.Advertisements;

namespace DragonStrike
{
    /// <summary>
    /// Rewarded ads through the Unity Ads package (com.unity.ads, "Advertisement Legacy").
    /// Compiled only when that package is installed (DRAGON_UNITY_ADS comes from the asmdef's
    /// versionDefines). Keeps one rewarded ad preloaded so "Mais uma chance" shows instantly.
    /// </summary>
    public class UnityAdsService : MonoBehaviour, IAdService,
        IUnityAdsInitializationListener, IUnityAdsLoadListener, IUnityAdsShowListener
    {
        string rewardedPlacementId;
        bool loaded;
        bool loading;
        Action<AdResult> pending;

        public bool IsRewardedReady => loaded && pending == null;

        public void Init(GameConfig config)
        {
#if UNITY_IOS
            string gameId = config.iosGameId;
            rewardedPlacementId = config.iosRewardedPlacement;
#else
            string gameId = config.androidGameId;
            rewardedPlacementId = config.androidRewardedPlacement;
#endif
            if (!Advertisement.isInitialized && Advertisement.isSupported)
                Advertisement.Initialize(gameId, config.adsTestMode, this);
            else if (Advertisement.isInitialized)
                LoadRewarded();
        }

        void LoadRewarded()
        {
            if (loaded || loading) return;
            loading = true;
            Advertisement.Load(rewardedPlacementId, this);
        }

        public void ShowRewarded(string placement, Action<AdResult> onFinished)
        {
            // The game's placement name ("revive") maps to the single rewarded ad unit configured
            // in GameConfig. Add a mapping here if more rewarded placements are created.
            if (!IsRewardedReady)
            {
                LoadRewarded();
                onFinished?.Invoke(AdResult.Failed);
                return;
            }
            pending = onFinished;
            loaded = false;
            Advertisement.Show(rewardedPlacementId, this);
        }

        void Finish(AdResult result)
        {
            var callback = pending;
            pending = null;
            callback?.Invoke(result);
            LoadRewarded(); // preload the next one
        }

        // ---- IUnityAdsInitializationListener ----
        public void OnInitializationComplete() => LoadRewarded();

        public void OnInitializationFailed(UnityAdsInitializationError error, string message) =>
            Debug.LogWarning($"[UnityAds] Init failed: {error} {message}");

        // ---- IUnityAdsLoadListener ----
        public void OnUnityAdsAdLoaded(string placementId)
        {
            loading = false;
            if (placementId == rewardedPlacementId) loaded = true;
        }

        public void OnUnityAdsFailedToLoad(string placementId, UnityAdsLoadError error, string message)
        {
            loading = false;
            Debug.LogWarning($"[UnityAds] Load failed for {placementId}: {error} {message}");
        }

        // ---- IUnityAdsShowListener ----
        public void OnUnityAdsShowFailure(string placementId, UnityAdsShowError error, string message)
        {
            Debug.LogWarning($"[UnityAds] Show failed for {placementId}: {error} {message}");
            Finish(AdResult.Failed);
        }

        public void OnUnityAdsShowStart(string placementId) { }
        public void OnUnityAdsShowClick(string placementId) { }

        public void OnUnityAdsShowComplete(string placementId, UnityAdsShowCompletionState state) =>
            Finish(state == UnityAdsShowCompletionState.COMPLETED ? AdResult.Completed : AdResult.Skipped);
    }
}
#endif
