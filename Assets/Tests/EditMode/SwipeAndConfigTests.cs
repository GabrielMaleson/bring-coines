using NUnit.Framework;
using UnityEngine;

namespace DragonStrike.Tests
{
    public class SwipeClassifyTests
    {
        [Test]
        public void Short_drag_is_not_a_swipe()
        {
            Assert.AreEqual(SwipeDirection.None, SwipeInput.Classify(new Vector2(5f, 3f), 50f));
        }

        [TestCase(100f, 10f, SwipeDirection.Right)]
        [TestCase(-100f, 30f, SwipeDirection.Left)]
        [TestCase(10f, 100f, SwipeDirection.Up)]
        [TestCase(-30f, -100f, SwipeDirection.Down)]
        public void Dominant_axis_decides_direction(float x, float y, SwipeDirection expected)
        {
            Assert.AreEqual(expected, SwipeInput.Classify(new Vector2(x, y), 50f));
        }
    }

    public class GameConfigTests
    {
        GameConfig config;

        [SetUp] public void SetUp() => config = ScriptableObject.CreateInstance<GameConfig>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Speed_grows_and_caps()
        {
            Assert.AreEqual(config.startSpeed, config.SpeedAt(0f), 1e-4f);
            Assert.Greater(config.SpeedAt(30f), config.SpeedAt(0f));
            Assert.AreEqual(config.maxSpeed, config.SpeedAt(100000f), 1e-4f);
        }

        [Test]
        public void Spawn_interval_shrinks_and_floors()
        {
            Assert.Less(config.SpawnIntervalAt(30f), config.SpawnIntervalAt(0f));
            Assert.AreEqual(config.minSpawnInterval, config.SpawnIntervalAt(100000f), 1e-4f);
        }

        [Test]
        public void Blue_chance_ramps_between_bounds()
        {
            Assert.AreEqual(config.startBlueChance, config.BlueChanceAt(0f), 1e-4f);
            Assert.AreEqual(config.maxBlueChance, config.BlueChanceAt(config.blueChanceRampTime * 2f), 1e-4f);
        }

        [Test]
        public void Default_gap_keeps_one_enemy_in_reach()
        {
            Assert.Greater(config.minEnemyGap, config.attackReach);
        }

        [Test]
        public void Fastest_spacing_leaves_time_for_a_full_parry()
        {
            // At top speed and shortest interval (with jitter), the next enemy must arrive after
            // a parry plus its recovery has finished.
            float shortestInterval = config.minSpawnInterval * (1f - config.spawnIntervalJitter);
            float gapSeconds = Mathf.Max(shortestInterval, config.minEnemyGap / config.maxSpeed);
            Assert.GreaterOrEqual(gapSeconds, config.parryDuration + config.parryRecovery - 1e-4f);
        }
    }

    public class TimeFormatTests
    {
        [TestCase(0f, "00:00.0")]
        [TestCase(59.96f, "00:59.9")]
        [TestCase(61.25f, "01:01.2")]
        public void Formats_minutes_seconds_tenths(float seconds, string expected)
        {
            Assert.AreEqual(expected, UIController.FormatTime(seconds));
        }
    }
}
