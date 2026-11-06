using System;
using System.Collections;
using UnityEngine;

namespace DragonStrike
{
    /// <summary>
    /// Stand-in for a real ad SDK: waits a moment (in unscaled time) and reports the configured
    /// result. Lets the revive flow be built and tested before any ad network is set up.
    /// </summary>
    public class MockAdService : MonoBehaviour, IAdService
    {
        [Tooltip("How long the fake ad 'plays'.")]
        public float fakeAdDuration = 1.5f;

        [Tooltip("Result to report; set Failed or Skipped to test those paths.")]
        public AdResult simulatedResult = AdResult.Completed;

        bool showing;

        public bool IsRewardedReady => !showing;

        public void ShowRewarded(string placement, Action<AdResult> onFinished)
        {
            if (showing)
            {
                onFinished?.Invoke(AdResult.Failed);
                return;
            }
            StartCoroutine(FakeAd(placement, onFinished));
        }

        IEnumerator FakeAd(string placement, Action<AdResult> onFinished)
        {
            showing = true;
            Debug.Log($"[MockAdService] Showing rewarded ad '{placement}'...");
            yield return new WaitForSecondsRealtime(fakeAdDuration);
            showing = false;
            Debug.Log($"[MockAdService] Ad '{placement}' finished: {simulatedResult}");
            onFinished?.Invoke(simulatedResult);
        }
    }
}
