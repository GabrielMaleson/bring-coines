using System.Collections.Generic;
using UnityEngine;

namespace ParryDragon
{
    public class LaneSpawner : MonoBehaviour
    {
        [SerializeField] LaneEntity enemyPrefab;
        [SerializeField] LaneEntity obstaclePrefab;

        readonly List<LaneEntity> entities = new List<LaneEntity>();

        RunnerGame game;
        RunnerConfig config;
        RunnerPlayer player;
        float nextRow;

        public void Init(RunnerGame game, RunnerConfig config, RunnerPlayer player)
        {
            this.game = game;
            this.config = config;
            this.player = player;
        }

        public void ResetForRun()
        {
            foreach (var entity in entities) entity.Deactivate();
            nextRow = config.firstRowDistance;
        }

        public void Tick(float dt, float scroll)
        {
            foreach (var entity in entities)
            {
                if (!entity.IsActive) continue;

                float previousY = entity.Y;
                entity.Tick(dt, scroll);
                if (!entity.IsResolved && TouchesPlayer(entity, previousY)) game.OnContact(entity);
                if (entity.Y < player.Y - config.despawnDistance) entity.Deactivate();
            }

            nextRow -= scroll * dt;
            if (nextRow <= 0f)
            {
                SpawnRow();
                nextRow = Random.Range(config.minRowGap, config.maxRowGap);
            }

            RefreshZones(scroll);
        }

        public LaneEntity FindAhead(LaneEntityType type, float scroll)
        {
            LaneEntity closest = null;
            foreach (var entity in entities)
            {
                if (entity.Type != type || !IsInRange(entity, scroll)) continue;
                if (closest == null || entity.Y < closest.Y) closest = entity;
            }
            return closest;
        }

        bool IsInRange(LaneEntity entity, float scroll) =>
            entity.IsActive && !entity.IsResolved && entity.Lane == player.Lane && entity.Y >= player.Y &&
            entity.Y - player.Y - config.entitySize <= scroll * config.parryWindow;

        bool TouchesPlayer(LaneEntity entity, float previousY) =>
            entity.Lane == player.Lane &&
            entity.Y < player.Y + config.entitySize &&
            previousY > player.Y - config.entitySize;

        void RefreshZones(float scroll)
        {
            float length = scroll * config.parryWindow;
            foreach (var entity in entities)
            {
                if (!entity.IsActive || entity.IsResolved) continue;
                entity.RefreshZone(length, config.entitySize, entity.Y >= player.Y, IsInRange(entity, scroll));
            }
        }

        void SpawnRow()
        {
            int picked = Random.Range(0, RunnerConfig.LaneCount);
            bool leavePickedFree = Random.value < config.twoEntityChance;
            for (int lane = 0; lane < RunnerConfig.LaneCount; lane++)
            {
                if ((lane == picked) != leavePickedFree) Spawn(lane);
            }
        }

        void Spawn(int lane)
        {
            var prefab = Random.value < config.enemyChance ? enemyPrefab : obstaclePrefab;
            var position = new Vector3(config.LaneX(lane), transform.position.y, 0f);
            GetPooled(prefab).Spawn(lane, position);
        }

        LaneEntity GetPooled(LaneEntity prefab)
        {
            foreach (var entity in entities)
            {
                if (!entity.IsActive && entity.Type == prefab.Type) return entity;
            }

            var created = Instantiate(prefab, transform);
            created.Init();
            entities.Add(created);
            return created;
        }
    }
}
