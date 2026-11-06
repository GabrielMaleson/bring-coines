using System.Collections.Generic;
using UnityEngine;

namespace DragonStrike
{
    /// <summary>
    /// Spawns, pools and ticks enemies on the single lane. The spawn interval shrinks and the
    /// blue share grows over time, as set in GameConfig.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        GameConfig config;
        GameManager game;

        readonly List<Enemy> pool = new List<Enemy>();
        float spawnTimer;
        Enemy lastSpawned;
        EnemyType lastType;
        int streak;

        public IReadOnlyList<Enemy> Enemies => pool;

        public void Init(GameConfig cfg, GameManager gm)
        {
            config = cfg;
            game = gm;
            for (int i = 0; i < 8; i++) CreateEnemy();
        }

        Enemy CreateEnemy()
        {
            var go = new GameObject($"Enemy_{pool.Count}");
            go.transform.SetParent(transform, false);
            var enemy = go.AddComponent<Enemy>();
            enemy.Init(config, game);
            pool.Add(enemy);
            return enemy;
        }

        public void ResetForRun()
        {
            ClearAll();
            streak = 0;
            lastSpawned = null;
            spawnTimer = config.spawnGraceTime;
        }

        /// <summary>Removes every enemy and gives the player a short breather (used on revive).</summary>
        public void ClearAll(float graceTime = -1f)
        {
            foreach (var e in pool) e.Deactivate();
            lastSpawned = null;
            if (graceTime >= 0f) spawnTimer = graceTime;
        }

        public void Tick(float dt, float elapsed, float speed, DragonController dragon)
        {
            spawnTimer -= dt;
            if (spawnTimer <= 0f && HasRoomToSpawn())
            {
                SpawnNext(elapsed);
                float interval = config.SpawnIntervalAt(elapsed);
                spawnTimer = interval * (1f + Random.Range(-config.spawnIntervalJitter, config.spawnIntervalJitter));
            }

            // Tick a snapshot by index: an enemy can end the run mid-loop, which is fine.
            for (int i = 0; i < pool.Count; i++)
            {
                var e = pool[i];
                if (e.IsActive) e.Tick(dt, speed, dragon);
            }
        }

        bool HasRoomToSpawn()
        {
            if (lastSpawned == null || !lastSpawned.IsActive) return true;
            return config.spawnY - lastSpawned.transform.position.y >= config.minEnemyGap;
        }

        void SpawnNext(float elapsed)
        {
            var type = Random.value < config.BlueChanceAt(elapsed) ? EnemyType.Blue : EnemyType.Red;

            if (streak >= config.maxSameTypeStreak && type == lastType)
                type = type == EnemyType.Red ? EnemyType.Blue : EnemyType.Red;

            streak = type == lastType ? streak + 1 : 1;
            lastType = type;

            var enemy = GetFromPool();
            enemy.Spawn(type, new Vector3(0f, config.spawnY, 0f));
            lastSpawned = enemy;
        }

        Enemy GetFromPool()
        {
            foreach (var e in pool)
                if (!e.IsActive) return e;
            return CreateEnemy();
        }

        /// <summary>The nearest live enemy within reach in front of the dragon, or null.</summary>
        public Enemy GetClosestInReach(float dragonY, float reach)
        {
            Enemy best = null;
            float bestDistance = float.MaxValue;
            foreach (var e in pool)
            {
                if (!e.IsAlive) continue;
                float d = e.DistanceTo(dragonY);
                if (d <= reach && d < bestDistance)
                {
                    best = e;
                    bestDistance = d;
                }
            }
            return best;
        }
    }
}
