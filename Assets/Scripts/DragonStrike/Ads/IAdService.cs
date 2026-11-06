using System;

namespace DragonStrike
{
    public enum AdResult
    {
        /// <summary>The player watched the whole ad; grant the reward.</summary>
        Completed,
        /// <summary>The player closed it early; no reward.</summary>
        Skipped,
        /// <summary>No fill, no network, SDK error and so on.</summary>
        Failed,
    }

    /// <summary>
    /// Rewarded-ad abstraction. The game only knows this interface, so moving from the mock
    /// to a real network (Unity LevelPlay, AdMob, ...) means adding one class and changing
    /// <see cref="AdServices.Create"/>.
    /// </summary>
    public interface IAdService
    {
        bool IsRewardedReady { get; }

        /// <summary>Shows a rewarded ad. <paramref name="onFinished"/> is always invoked exactly once.</summary>
        void ShowRewarded(string placement, Action<AdResult> onFinished);
    }

    public static class AdPlacements
    {
        /// <summary>Variação A: "Mais uma chance". Revives once per run.</summary>
        public const string Revive = "revive";
    }
}
