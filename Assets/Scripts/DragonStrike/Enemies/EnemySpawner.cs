using System.Collections.Generic;
using UnityEngine;

namespace DragonStrike
{
    public class EnemySpawner : MonoBehaviour
    {
        [SerializeField] Enemy redPrefab;
        [SerializeField] Enemy bluePrefab;
        [SerializeField, Min(0)] int prewarmPerType = 4;

        readonly List<Enemy> redPool = new List<Enemy>();
        readonly List<Enemy> bluePool = new List<Enemy>();
        readonly List<Enemy> all = new List<Enemy>();

        GameManager game;
        GameConfig config;
        float spawnTimer;
        Enemy lastSpawned;
        EnemyType lastType;
        int streak;

        public void Init(GameManager game, GameConfig config)
        {
            this.game = game;
            this.config = config;
            for (int i = 0; i < prewarmPerType; i++)
            {
                Create(redPrefab, redPool);
                Create(bluePrefab, bluePool);
            }
        }

        public void ResetForRun()
        {
            ClearAll(config.spawnGraceTime);
            streak = 0;
        }

        public void ClearAll(float graceTime)
        {
            foreach (var enemy in all) enemy.Deactivate();
            lastSpawned = null;
            spawnTimer = graceTime;
        }

        public void Tick(float dt, float elapsed, float speed, DragonController dragon)
        {
            spawnTimer -= dt;
            if (spawnTimer <= 0f && HasRoomToSpawn())
            {
                SpawnNext(elapsed);
                float jitter = Random.Range(-config.spawnIntervalJitter, config.spawnIntervalJitter);
                spawnTimer = config.SpawnIntervalAt(elapsed) * (1f + jitter);
            }

            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].IsActive) all[i].Tick(dt, speed, dragon);
            }
        }

        public Enemy GetClosestInReach(float dragonY, float reach)
        {
            Enemy best = null;
            float bestDistance = float.MaxValue;
            foreach (var enemy in all)
            {
                if (!enemy.IsAlive) continue;
                float distance = enemy.DistanceTo(dragonY);
                if (distance <= reach && distance < bestDistance)
                {
                    best = enemy;
                    bestDistance = distance;
                }
            }
            return best;
        }

        bool HasRoomToSpawn()
        {
            if (lastSpawned == null || !lastSpawned.IsActive) return true;
            return transform.position.y - lastSpawned.transform.position.y >= config.minEnemyGap;
        }

        void SpawnNext(float elapsed)
        {
            var type = Random.value < config.BlueChanceAt(elapsed) ? EnemyType.Blue : EnemyType.Red;
            if (streak >= config.maxSameTypeStreak && type == lastType)
                type = type == EnemyType.Red ? EnemyType.Blue : EnemyType.Red;

            streak = type == lastType ? streak + 1 : 1;
            lastType = type;

            var enemy = type == EnemyType.Red ? Get(redPrefab, redPool) : Get(bluePrefab, bluePool);
            enemy.Spawn(transform.position);
            lastSpawned = enemy;
        }

        Enemy Get(Enemy prefab, List<Enemy> pool)
        {
            foreach (var enemy in pool)
                if (!enemy.IsActive) return enemy;
            return Create(prefab, pool);
        }

        Enemy Create(Enemy prefab, List<Enemy> pool)
        {
            var enemy = Instantiate(prefab, transform);
            enemy.Init(game, config);
            pool.Add(enemy);
            all.Add(enemy);
            return enemy;
        }
    }
}
