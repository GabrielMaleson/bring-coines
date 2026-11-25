using System;
using System.Collections;
using UnityEngine;

namespace DragonStrike
{
    public class MockAdService : MonoBehaviour, IAdService
    {
        [SerializeField] float fakeAdDuration = 1.5f;
        [SerializeField] AdResult simulatedResult = AdResult.Completed;

        bool showing;

        public bool IsRewardedReady => !showing && isActiveAndEnabled;

        public void ShowRewarded(string placement, Action<AdResult> onFinished)
        {
            if (!IsRewardedReady)
            {
                onFinished?.Invoke(AdResult.Failed);
                return;
            }
            StartCoroutine(FakeAd(placement, onFinished));
        }

        IEnumerator FakeAd(string placement, Action<AdResult> onFinished)
        {
            showing = true;
            Debug.Log($"[MockAdService] Showing '{placement}'");
            yield return new WaitForSecondsRealtime(fakeAdDuration);
            showing = false;
            Debug.Log($"[MockAdService] '{placement}' finished: {simulatedResult}");
            onFinished?.Invoke(simulatedResult);
        }
    }
}
