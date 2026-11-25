using System;
using UnityEngine;

namespace DragonStrike
{
    public enum GameState
    {
        Menu,
        Playing,
        Paused,
        Defeated,
    }

    public class GameManager : MonoBehaviour
    {
        const string BestTimeKey = "dragonstrike.best_time";
        const string RevivePlacement = "revive";

        [SerializeField] GameConfig config;
        [SerializeField] DragonController dragon;
        [SerializeField] EnemySpawner spawner;
        [SerializeField] ScrollingBackground background;
        [SerializeField] UIController ui;
        [SerializeField] Transform cameraTransform;
        [SerializeField] MonoBehaviour adService;

        SwipeInput input;
        IAdService ads;
        Vector3 cameraBasePosition;
        float shakeTimer;
        float slowTimer;
        bool adPending;

        public event Action<GameState> StateChanged;

        public GameState State { get; private set; }
        public float ElapsedTime { get; private set; }
        public int EnemiesDefeated { get; private set; }
        public int RevivesUsed { get; private set; }
        public bool IsNewRecord { get; private set; }
        public float CurrentSpeed { get; private set; }
        public bool CanRevive => RevivesUsed < config.maxRevivesPerRun;
        public static float BestTime => PlayerPrefs.GetFloat(BestTimeKey, 0f);

        void OnValidate()
        {
            if (adService != null && adService is not IAdService)
            {
                Debug.LogWarning($"{adService.GetType().Name} does not implement IAdService.", this);
                adService = null;
            }
        }

        void Awake()
        {
            Application.targetFrameRate = config.targetFrameRate;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            ads = adService as IAdService;
            cameraBasePosition = cameraTransform.localPosition;

            input = new SwipeInput(config);
            input.Swiped += OnSwipe;
            input.PausePressed += OnPausePressed;

            spawner.Init(this, config);
            dragon.Init(this, config, spawner);
            ui.Init(this);

            SetState(GameState.Menu);
        }

        void Update()
        {
            input.Poll();
            UpdateShake();

            if (State != GameState.Playing) return;

            float dt = Time.deltaTime;
            ElapsedTime += dt;

            float slow = 1f;
            if (slowTimer > 0f)
            {
                slowTimer -= dt;
                slow = Mathf.Lerp(config.reviveSlowMultiplier, 1f, 1f - Mathf.Clamp01(slowTimer / config.reviveSlowRecoverTime));
            }
            CurrentSpeed = config.SpeedAt(ElapsedTime) * slow;

            dragon.Tick(dt);
            if (State != GameState.Playing) return;
            spawner.Tick(dt, ElapsedTime, CurrentSpeed, dragon);
            background.Tick(CurrentSpeed * dt);
            ui.RefreshHud();
        }

        void UpdateShake()
        {
            if (shakeTimer <= 0f) return;
            shakeTimer -= Time.unscaledDeltaTime;
            Vector2 offset = shakeTimer > 0f
                ? UnityEngine.Random.insideUnitCircle * (config.shakeStrength * shakeTimer / config.shakeDuration)
                : Vector2.zero;
            cameraTransform.localPosition = cameraBasePosition + (Vector3)offset;
        }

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

        public void QuitToMenu()
        {
            if (adPending) return;
            Time.timeScale = 1f;
            spawner.ResetForRun();
            dragon.ResetForRun();
            SetState(GameState.Menu);
        }

        public void OnDragonHit()
        {
            if (State != GameState.Playing) return;

            dragon.SetDefeated();
            shakeTimer = config.shakeDuration;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
            if (ElapsedTime > BestTime)
            {
                PlayerPrefs.SetFloat(BestTimeKey, ElapsedTime);
                PlayerPrefs.Save();
                IsNewRecord = true;
            }
            SetState(GameState.Defeated);
        }

        public void RegisterEnemyDefeated() => EnemiesDefeated++;

        public void RequestRevive()
        {
            if (State != GameState.Defeated || !CanRevive || adPending) return;

            if (ads == null || !ads.IsRewardedReady)
            {
                ui.RefreshDefeat(false, UIController.AdUnavailableMessage);
                return;
            }

            adPending = true;
            ui.RefreshDefeat(true, "");
            ads.ShowRewarded(RevivePlacement, OnReviveAdFinished);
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
                    ui.RefreshDefeat(false, UIController.AdSkippedMessage);
                    break;
                default:
                    ui.RefreshDefeat(false, UIController.AdUnavailableMessage);
                    break;
            }
        }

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
