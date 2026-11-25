using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DragonStrike
{
    public class EnemySpawner : MonoBehaviour
    {
        static readonly Comparison<Enemy> ByY = (a, b) => a.Y.CompareTo(b.Y);

        readonly Dictionary<Enemy, List<Enemy>> pools = new Dictionary<Enemy, List<Enemy>>();
        readonly List<Enemy> all = new List<Enemy>();
        readonly List<Enemy> lane = new List<Enemy>();

        GameManager game;
        GameConfig config;
        LevelData level;
        float spawnTimer;
        int waveRemaining;
        bool finalSpawned;
        Enemy finalEnemy;

        public void Init(GameManager game, GameConfig config)
        {
            this.game = game;
            this.config = config;
        }

        public void StartLevel(LevelData level)
        {
            this.level = level;
            waveRemaining = level.WaveSizeAt(0f);
            ResetLane(config.spawnGraceTime);
        }

        public void ResetLane(float graceTime)
        {
            foreach (var enemy in all) enemy.Deactivate();
            spawnTimer = graceTime;
            finalSpawned = false;
            finalEnemy = null;
        }

        public bool IsFinalEnemy(Enemy enemy) => finalEnemy != null && enemy == finalEnemy;

        public void Tick(float dt, float elapsed, float speed, DragonController dragon)
        {
            if (elapsed < level.duration) TickWaves(dt, elapsed);
            else if (!finalSpawned && !AnyAlive()) SpawnFinal();

            TickEnemies(dt, speed, dragon);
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

        public void HitAllInReach(float dragonY, float reach, int damage)
        {
            foreach (var enemy in all)
            {
                if (enemy.IsAlive && enemy.DistanceTo(dragonY) <= reach) enemy.TakeHit(damage);
            }
        }

        void TickWaves(float dt, float elapsed)
        {
            spawnTimer -= dt;
            if (spawnTimer > 0f || !HasRoomToSpawn()) return;

            var prefab = level.PickEnemy(elapsed, Random.value);
            if (prefab != null) Spawn(prefab);

            if (--waveRemaining > 0)
            {
                float jitter = Random.Range(-level.spawnIntervalJitter, level.spawnIntervalJitter);
                spawnTimer = level.SpawnIntervalAt(elapsed) * (1f + jitter);
            }
            else
            {
                waveRemaining = level.WaveSizeAt(elapsed);
                spawnTimer = level.wavePause;
            }
        }

        void SpawnFinal()
        {
            finalSpawned = true;
            if (level.finalEnemy == null)
            {
                game.CompleteLevel();
                return;
            }
            finalEnemy = Spawn(level.finalEnemy);
        }

        void TickEnemies(float dt, float speed, DragonController dragon)
        {
            lane.Clear();
            foreach (var enemy in all)
            {
                if (!enemy.IsActive) continue;
                if (enemy.IsAlive) lane.Add(enemy);
                else enemy.Tick(dt, speed, float.MinValue, dragon);
            }
            lane.Sort(ByY);

            float stopY = dragon.Y + config.strikeDistance;
            for (int i = 0; i < lane.Count; i++)
            {
                var enemy = lane[i];
                enemy.Tick(dt, speed, stopY, dragon);
                bool stillInFront = i + 1 >= lane.Count || enemy.Y <= lane[i + 1].Y;
                if (enemy.IsAlive && stillInFront) stopY = enemy.Y + config.enemySpacing;
            }
        }

        bool AnyAlive()
        {
            foreach (var enemy in all)
                if (enemy.IsAlive) return true;
            return false;
        }

        bool HasRoomToSpawn()
        {
            foreach (var enemy in all)
            {
                if (enemy.IsAlive && transform.position.y - enemy.Y < config.minSpawnGap) return false;
            }
            return true;
        }

        Enemy Spawn(Enemy prefab)
        {
            if (!pools.TryGetValue(prefab, out var pool))
            {
                pool = new List<Enemy>();
                pools.Add(prefab, pool);
            }

            Enemy enemy = null;
            foreach (var pooled in pool)
            {
                if (pooled.IsActive) continue;
                enemy = pooled;
                break;
            }

            if (enemy == null)
            {
                enemy = Instantiate(prefab, transform);
                enemy.Init(game, config);
                pool.Add(enemy);
                all.Add(enemy);
            }

            enemy.Spawn(transform.position);
            return enemy;
        }
    }
}
