using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DragonStrike.Tests
{
    /// <summary>
    /// Plays a real run with the auto-built scene. Any error logged along the way fails the test.
    /// </summary>
    public class GameFlowSmokeTests
    {
        GameManager game;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            game = Object.FindAnyObjectByType<GameManager>();
            if (game == null)
            {
                game = new GameObject("DragonStrike").AddComponent<GameManager>();
                game.SetConfig(GameConfig.LoadOrDefault());
            }
            yield return null; // let Start build the scene
            if (game.State != GameState.Menu) game.QuitToMenu();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (game != null) Object.Destroy(game.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Idle_dragon_is_captured_then_revives_once_via_ad()
        {
            Assert.AreEqual(GameState.Menu, game.State);

            game.StartRun();
            Assert.AreEqual(GameState.Playing, game.State);

            // With no input, the first enemy (red or blue) lands a hit.
            float timeout = 10f;
            while (game.State == GameState.Playing && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(GameState.Defeated, game.State, "Idle dragon should be captured");
            Assert.Greater(game.ElapsedTime, 0f);
            Assert.IsTrue(game.CanRevive);

            game.RequestRevive();
            yield return new WaitForSecondsRealtime(2.5f); // mock ad lasts 1.5s
            Assert.AreEqual(GameState.Playing, game.State, "Completed ad should revive");
            Assert.IsFalse(game.CanRevive, "Only one revive per run");

            game.Pause();
            Assert.AreEqual(GameState.Paused, game.State);
            Assert.AreEqual(0f, Time.timeScale);
            game.Resume();
            Assert.AreEqual(1f, Time.timeScale);

            game.QuitToMenu();
            Assert.AreEqual(GameState.Menu, game.State);
        }
    }
}
