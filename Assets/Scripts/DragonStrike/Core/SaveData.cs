using UnityEngine;

namespace DragonStrike
{
    /// <summary>Persistent player data. PlayerPrefs is enough for a best time.</summary>
    public static class SaveData
    {
        const string BestTimeKey = "dragonstrike.best_time";

        public static float BestTime => PlayerPrefs.GetFloat(BestTimeKey, 0f);

        /// <summary>Stores the time if it beats the record. Returns true on a new record.</summary>
        public static bool SubmitTime(float seconds)
        {
            if (seconds <= BestTime) return false;
            PlayerPrefs.SetFloat(BestTimeKey, seconds);
            PlayerPrefs.Save();
            return true;
        }
    }
}
