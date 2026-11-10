using System;
using UnityEngine;

namespace DragonStrike
{
    /// <summary>
    /// Owns the run for Variação A (single lane, swipe to attack or parry, one revive per run
    /// from a rewarded ad). Builds the scene at runtime, holds the state machine
    /// (Menu → Playing ⇄ Paused → Defeated) and ticks the systems in a fixed order:
    /// dragon, then enemies, then background.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        [SerializeField] GameConfig config;

        SwipeInput input;
        DragonController dragon;
        EnemySpawner spawner;
        ScrollingBackground background;
        UIController ui;
        CameraShake cameraShake;
        IAdService ads;

        float slowTimer;
        bool adPending;
        bool built;

        public event Action<GameState> StateChanged;

        public GameState State { get; private set; } = GameState.Menu;
        public GameConfig Config => config;
        public float ElapsedTime { get; private set; }
        public int EnemiesDefeated { get; private set; }
        public int RevivesUsed { get; private set; }
        public bool IsNewRecord { get; private set; }
        public float CurrentSpeed { get; private set; }
        public bool CanRevive => RevivesUsed < config.maxRevivesPerRun;

        /// <summary>Used by Bootstrap before Start; assign in the Inspector when placing manually.</summary>
        public void SetConfig(GameConfig cfg) => config = cfg;

        void Start()
        {
            // Start (not Awake) so SetConfig from Bootstrap lands before we build.
            if (config == null) config = GameConfig.LoadOrDefault();
            Build();
            SetState(GameState.Menu);
        }

        void Build()
        {
            if (built) return;
            built = true;

            Application.targetFrameRate = config.targetFrameRate;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            SetupCamera();

            input = gameObject.AddComponent<SwipeInput>();
            input.Configure(config);
            input.Swiped += OnSwipe;
            input.PausePressed += OnPausePressed;

            background = new GameObject("Background").AddComponent<ScrollingBackground>();
            background.transform.SetParent(transform, false);
            background.Init(config);

            spawner = new GameObject("Enemies").AddComponent<EnemySpawner>();
            spawner.transform.SetParent(transform, false);
            spawner.Init(config, this);

            dragon = new GameObject("Dragon").AddComponent<DragonController>();
            dragon.transform.SetParent(transform, false);
            dragon.Init(config, this, spawner);

            ads = AdServices.Create(gameObject, config);

            ui = new GameObject("UI").AddComponent<UIController>();
            ui.transform.SetParent(transform, false);
            ui.Init(this, config);
        }

        void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = config.cameraOrthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = config.backgroundColor;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;

            cameraShake = cam.GetComponent<CameraShake>();
            if (cameraShake == null) cameraShake = cam.gameObject.AddComponent<CameraShake>();
        }

        void Update()
        {
            if (State != GameState.Playing) return;

            float dt = Time.deltaTime;
            ElapsedTime += dt;

            float slow = 1f;
            if (slowTimer > 0f)
            {
                slowTimer -= dt;
                float recovered = 1f - Mathf.Clamp01(slowTimer / config.reviveSlowRecoverTime);
                slow = Mathf.Lerp(config.reviveSlowMultiplier, 1f, recovered);
            }
            CurrentSpeed = config.SpeedAt(ElapsedTime) * slow;

            // Fixed order: the dragon resolves its action before enemies resolve their strikes.
            dragon.Tick(dt);
            if (State != GameState.Playing) return;
            spawner.Tick(dt, ElapsedTime, CurrentSpeed, dragon);
            background.Tick(dt, CurrentSpeed);
        }

        // ---------- Input ----------

        void OnSwipe(SwipeDirection direction)
        {
            if (State != GameState.Playing) return;
            dragon.RequestAction(CombatRules.ActionForSwipe(direction));
        }

        void OnPausePressed()
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && State == GameState.Playing) Pause();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && State == GameState.Playing && !Application.isEditor) Pause();
        }

        // ---------- Flow (also called by UI buttons) ----------

        public void StartRun()
        {
            if (adPending) return;
            Time.timeScale = 1f;
            ElapsedTime = 0f;
            EnemiesDefeated = 0;
            RevivesUsed = 0;
            IsNewRecord = false;
            slowTimer = 0f;
            CurrentSpeed = config.SpeedAt(0f);
            spawner.ResetForRun();
            dragon.ResetForRun();
            SetState(GameState.Playing);
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        /// <summary>"Desistir": leave the run and go back to the menu.</summary>
        public void QuitToMenu()
        {
            if (adPending) return;
            Time.timeScale = 1f;
            spawner.ResetForRun();
            dragon.ResetForRun();
            SetState(GameState.Menu);
        }

        // ---------- Combat callbacks ----------

        public void OnDragonHit(Enemy by)
        {
            if (State != GameState.Playing) return;

            dragon.SetDefeated();
            cameraShake.Shake(0.3f, 0.25f);
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
            if (SaveData.SubmitTime(ElapsedTime)) IsNewRecord = true;
            SetState(GameState.Defeated);
        }

        public void RegisterEnemyDefeated(Enemy enemy)
        {
            EnemiesDefeated++;
        }

        // ---------- Revive via rewarded ad ----------

        public void RequestRevive()
        {
            if (State != GameState.Defeated || !CanRevive || adPending) return;

            if (!ads.IsRewardedReady)
            {
                ui.RefreshDefeat(false, "Anúncio indisponível. Tente novamente.");
                return;
            }

            adPending = true;
            ui.RefreshDefeat(true, "");
            ads.ShowRewarded(AdPlacements.Revive, OnReviveAdFinished);
        }

        void OnReviveAdFinished(AdResult result)
        {
            adPending = false;
            if (State != GameState.Defeated) return;

            switch (result)
            {
                case AdResult.Completed:
                    Revive();
                    break;
                case AdResult.Skipped:
                    ui.RefreshDefeat(false, "Assista até o fim para reviver.");
                    break;
                default:
                    ui.RefreshDefeat(false, "Anúncio indisponível. Tente novamente.");
                    break;
            }
        }

        /// <summary>
        /// "Mais uma chance": clears the lane, grants invulnerability and slows the game for a
        /// moment, then speeds back up.
        /// </summary>
        void Revive()
        {
            RevivesUsed++;
            spawner.ClearAll(config.spawnGraceTime);
            dragon.Revive(config.reviveInvulnerability);
            slowTimer = config.reviveSlowRecoverTime;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        void SetState(GameState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
