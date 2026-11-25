using System;
using UnityEngine;

namespace DragonStrike
{
    [CreateAssetMenu(menuName = "Dragon Strike/Level", fileName = "Level")]
    public class LevelData : ScriptableObject
    {
        [Serializable]
        public struct SpawnEntry
        {
            public Enemy prefab;
            [Min(0f)] public float weight;
            [Tooltip("Seconds into the level before this enemy can appear.")]
            [Min(0f)] public float fromTime;
        }

        public string worldName = "Mundo 1";
        public string levelName = "Nível 1";

        [Header("Length")]
        [Tooltip("Seconds of waves before the final enemy appears.")]
        [Min(1f)] public float duration = 180f;

        [Header("Speed (world units / s)")]
        public float startSpeed = 3f;
        public float endSpeed = 5f;

        [Header("Waves")]
        [Min(1)] public int startWaveSize = 3;
        [Min(1)] public int endWaveSize = 6;
        public float startSpawnInterval = 1.4f;
        public float endSpawnInterval = 0.8f;
        [Range(0f, 0.5f)] public float spawnIntervalJitter = 0.15f;
        public float wavePause = 2.5f;

        [Header("Enemies")]
        public SpawnEntry[] enemies = Array.Empty<SpawnEntry>();
        public Enemy finalEnemy;

        public float Progress(float elapsed) => Mathf.Clamp01(elapsed / duration);
        public float SpeedAt(float elapsed) => Mathf.Lerp(startSpeed, endSpeed, Progress(elapsed));
        public float SpawnIntervalAt(float elapsed) => Mathf.Lerp(startSpawnInterval, endSpawnInterval, Progress(elapsed));
        public int WaveSizeAt(float elapsed) => Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(startWaveSize, endWaveSize, Progress(elapsed))));

        public Enemy PickEnemy(float elapsed, float roll01)
        {
            float total = 0f;
            foreach (var entry in enemies)
                if (IsEligible(entry, elapsed)) total += entry.weight;
            if (total <= 0f) return null;

            float remaining = Mathf.Clamp01(roll01) * total;
            Enemy last = null;
            foreach (var entry in enemies)
            {
                if (!IsEligible(entry, elapsed)) continue;
                last = entry.prefab;
                remaining -= entry.weight;
                if (remaining < 0f) return entry.prefab;
            }
            return last;
        }

        static bool IsEligible(SpawnEntry entry, float elapsed) =>
            entry.prefab != null && entry.weight > 0f && entry.fromTime <= elapsed;
    }
}
