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
        LevelComplete,
    }

    public class GameManager : MonoBehaviour
    {
        const string UnlockedLevelKey = "dragonstrike.unlocked_level";
        const string BestScoreKeyPrefix = "dragonstrike.best_score.";
        const string RevivePlacement = "revive";

        [SerializeField] GameConfig config;
        [SerializeField] LevelData[] levels;
        [SerializeField] DragonController dragon;
        [SerializeField] EnemySpawner spawner;
        [SerializeField] UIController ui;
        [SerializeField] Transform cameraTransform;
        [SerializeField] MonoBehaviour adService;

        GestureInput input;
        IAdService ads;
        Vector3 cameraBasePosition;
        float shakeTimer;
        float slowTimer;
        float comboTimer;
        int bonusPoints;
        bool adPending;

        public event Action<GameState> StateChanged;

        public GameState State { get; private set; }
        public int LevelIndex { get; private set; }
        public float ElapsedTime { get; private set; }
        public int EnemiesDefeated { get; private set; }
        public int ItemsCollected { get; private set; }
        public int Combo { get; private set; }
        public int MaxCombo { get; private set; }
        public int RevivesUsed { get; private set; }
        public bool IsNewRecord { get; private set; }

        public LevelData CurrentLevel => levels[LevelIndex];
        public LevelData UnlockedLevel => levels[UnlockedLevelIndex];
        public bool HasNextLevel => LevelIndex + 1 < levels.Length;
        public bool CanRevive => RevivesUsed < config.maxRevivesPerRun;
        public int Score => bonusPoints + config.TimePoints(ElapsedTime);
        public int BestScore => BestScoreFor(CurrentLevel);

        int UnlockedLevelIndex => Mathf.Clamp(PlayerPrefs.GetInt(UnlockedLevelKey, 0), 0, levels.Length - 1);

        public int BestScoreFor(LevelData level) => PlayerPrefs.GetInt(BestScoreKeyPrefix + level.name, 0);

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
            if (levels == null || levels.Length == 0)
            {
                Debug.LogError("GameManager needs at least one LevelData.", this);
                enabled = false;
                return;
            }

            Application.targetFrameRate = config.targetFrameRate;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            ads = adService as IAdService;
            cameraBasePosition = cameraTransform.localPosition;

            input = new GestureInput(config, ui.IsBlockingPointer);
            input.Performed += OnGesture;
            input.PausePressed += OnPausePressed;

            spawner.Init(this, config);
            dragon.Init(config, spawner);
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

            if (comboTimer > 0f)
            {
                comboTimer -= dt;
                if (comboTimer <= 0f) Combo = 0;
            }

            float slow = 1f;
            if (slowTimer > 0f)
            {
                slowTimer -= dt;
                slow = Mathf.Lerp(config.reviveSlowMultiplier, 1f, 1f - Mathf.Clamp01(slowTimer / config.reviveSlowRecoverTime));
            }

            dragon.Tick(dt);
            if (State != GameState.Playing) return;
            spawner.Tick(dt, ElapsedTime, CurrentLevel.SpeedAt(ElapsedTime) * slow, dragon);
            if (State != GameState.Playing) return;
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

        void OnGesture(Gesture gesture)
        {
            if (State != GameState.Playing) return;
            dragon.RequestAction(CombatRules.ActionForGesture(gesture));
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

        public void Play() => StartLevel(UnlockedLevelIndex);

        public void Retry() => StartLevel(LevelIndex);

        public void NextLevel()
        {
            if (HasNextLevel) StartLevel(LevelIndex + 1);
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
            spawner.ResetLane(0f);
            dragon.ResetForRun();
            SetState(GameState.Menu);
        }

        public void OnEnemyDefeated(Enemy enemy)
        {
            if (State != GameState.Playing) return;

            EnemiesDefeated++;
            Combo = comboTimer > 0f ? Combo + 1 : 1;
            comboTimer = config.comboWindow;
            MaxCombo = Mathf.Max(MaxCombo, Combo);
            bonusPoints += config.KillPoints(enemy.Tier) + config.ComboBonus(Combo);

            if (spawner.IsFinalEnemy(enemy)) CompleteLevel();
        }

        public void RegisterItemCollected()
        {
            if (State != GameState.Playing) return;
            ItemsCollected++;
            bonusPoints += config.pointsPerItem;
        }

        public void OnDragonHit()
        {
            if (State != GameState.Playing) return;

            dragon.SetDefeated();
            shakeTimer = config.shakeDuration;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
            SubmitScore();
            PlayerPrefs.Save();
            SetState(GameState.Defeated);
        }

        public void CompleteLevel()
        {
            if (State != GameState.Playing) return;

            SubmitScore();
            if (HasNextLevel && PlayerPrefs.GetInt(UnlockedLevelKey, 0) < LevelIndex + 1)
                PlayerPrefs.SetInt(UnlockedLevelKey, LevelIndex + 1);
            PlayerPrefs.Save();

            spawner.ResetLane(0f);
            dragon.ResetForRun();
            SetState(GameState.LevelComplete);
        }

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
            Combo = 0;
            comboTimer = 0f;
            spawner.ResetLane(config.spawnGraceTime);
            dragon.Revive(config.reviveInvulnerability);
            slowTimer = config.reviveSlowRecoverTime;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        void StartLevel(int index)
        {
            if (adPending) return;

            LevelIndex = index;
            Time.timeScale = 1f;
            ElapsedTime = 0f;
            EnemiesDefeated = 0;
            ItemsCollected = 0;
            Combo = 0;
            MaxCombo = 0;
            RevivesUsed = 0;
            IsNewRecord = false;
            bonusPoints = 0;
            comboTimer = 0f;
            slowTimer = 0f;

            spawner.StartLevel(CurrentLevel);
            dragon.ResetForRun();
            SetState(GameState.Playing);
        }

        void SubmitScore()
        {
            int score = Score;
            if (score <= BestScore) return;
            PlayerPrefs.SetInt(BestScoreKeyPrefix + CurrentLevel.name, score);
            IsNewRecord = true;
        }

        void SetState(GameState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
