using UnityEngine;

namespace DragonStrike
{
    /// <summary>Chooses the ad implementation. Swap the mock for a real SDK adapter here.</summary>
    public static class AdServices
    {
        public static IAdService Create(GameObject host)
        {
            // TODO: when an ad network is integrated, return its adapter here, e.g.
            //   #if !UNITY_EDITOR
            //   return host.AddComponent<LevelPlayAdService>();
            //   #endif
            return host.AddComponent<MockAdService>();
        }
    }
}
