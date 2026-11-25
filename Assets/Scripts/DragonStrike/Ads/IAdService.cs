using System;

namespace DragonStrike
{
    public enum AdResult
    {
        Completed,
        Skipped,
        Failed,
    }

    public interface IAdService
    {
        bool IsRewardedReady { get; }
        void ShowRewarded(string placement, Action<AdResult> onFinished);
    }
}
