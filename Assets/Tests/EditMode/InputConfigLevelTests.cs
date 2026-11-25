using NUnit.Framework;
using UnityEngine;

namespace DragonStrike.Tests
{
    public class GestureClassifyTests
    {
        [Test]
        public void Short_drag_is_not_a_swipe()
        {
            Assert.AreEqual(Gesture.None, GestureInput.ClassifySwipe(new Vector2(5f, 3f), 50f));
        }

        [TestCase(100f, 10f, Gesture.SwipeRight)]
        [TestCase(-100f, 30f, Gesture.SwipeLeft)]
        [TestCase(10f, 100f, Gesture.SwipeUp)]
        [TestCase(-30f, -100f, Gesture.SwipeDown)]
        public void Dominant_axis_decides_direction(float x, float y, Gesture expected)
        {
            Assert.AreEqual(expected, GestureInput.ClassifySwipe(new Vector2(x, y), 50f));
        }
    }

    public class GameConfigTests
    {
        GameConfig config;

        [SetUp] public void SetUp() => config = ScriptableObject.CreateInstance<GameConfig>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Kill_points_scale_with_tier()
        {
            Assert.AreEqual(config.pointsPerTier * 3, config.KillPoints(3));
            Assert.AreEqual(config.pointsPerTier, config.KillPoints(0));
        }

        [Test]
        public void First_kill_has_no_combo_bonus()
        {
            Assert.AreEqual(0, config.ComboBonus(1));
            Assert.AreEqual(config.comboStepBonus * 2, config.ComboBonus(3));
        }

        [Test]
        public void Time_points_round_down()
        {
            config.pointsPerSecond = 10;
            Assert.AreEqual(29, config.TimePoints(2.95f));
            Assert.AreEqual(0, config.TimePoints(-1f));
        }

        [Test]
        public void Weak_attack_reaches_a_striking_enemy()
        {
            Assert.GreaterOrEqual(config.weakReach, config.strikeDistance);
        }

        [Test]
        public void Strong_attack_covers_more_than_weak()
        {
            Assert.Greater(config.strongReach, config.weakReach);
        }

        [Test]
        public void Strong_attack_is_slower_than_weak()
        {
            Assert.Greater(config.strongDuration + config.strongRecovery, config.weakDuration + config.weakRecovery);
        }
    }

    public class LevelDataTests
    {
        LevelData level;
        Enemy early;
        Enemy late;

        [SetUp]
        public void SetUp()
        {
            level = ScriptableObject.CreateInstance<LevelData>();
            early = new GameObject("Early").AddComponent<Enemy>();
            late = new GameObject("Late").AddComponent<Enemy>();
            level.enemies = new[]
            {
                new LevelData.SpawnEntry { prefab = early, weight = 1f, fromTime = 0f },
                new LevelData.SpawnEntry { prefab = late, weight = 1f, fromTime = 60f },
            };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(level);
            Object.DestroyImmediate(early.gameObject);
            Object.DestroyImmediate(late.gameObject);
        }

        [Test]
        public void Curves_run_from_start_to_end_over_duration()
        {
            Assert.AreEqual(level.startSpeed, level.SpeedAt(0f), 1e-4f);
            Assert.AreEqual(level.endSpeed, level.SpeedAt(level.duration * 2f), 1e-4f);
            Assert.AreEqual(level.endSpawnInterval, level.SpawnIntervalAt(level.duration), 1e-4f);
            Assert.AreEqual(level.endWaveSize, level.WaveSizeAt(level.duration));
        }

        [Test]
        public void Enemies_unlock_by_time()
        {
            Assert.AreEqual(early, level.PickEnemy(10f, 0.99f));
            Assert.AreEqual(late, level.PickEnemy(70f, 0.99f));
            Assert.AreEqual(early, level.PickEnemy(70f, 0f));
        }

        [Test]
        public void No_eligible_enemy_returns_null()
        {
            level.enemies = new[] { new LevelData.SpawnEntry { prefab = late, weight = 1f, fromTime = 60f } };
            Assert.IsNull(level.PickEnemy(0f, 0.5f));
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
