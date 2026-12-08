using System.Globalization;
using UnityEngine;

namespace ParryDragon
{
    public enum RunState
    {
        Menu,
        Playing,
        Paused,
        Won,
        Captured,
    }

    public class RunnerGame : MonoBehaviour
    {
        const float MaxDeltaTime = 0.05f;
        const float GoalHintTime = 4f;

        [SerializeField] RunnerConfig config;
        [SerializeField] RunnerPlayer player;
        [SerializeField] LaneSpawner spawner;
        [SerializeField] RoadScroller road;
        [SerializeField] RunnerFeedback feedback;
        [SerializeField] RunnerUI ui;

        RunnerInput input;
        string goalHint;
        float endTimer;
        bool hasParried;
        bool hasChangedLane;

        public RunState State { get; private set; }
        public float Speed { get; private set; }
        public float MaxSpeed { get; private set; }
        public float ElapsedTime { get; private set; }
        public string Hint { get; private set; } = "";

        public float MinSpeed => config.MinSpeedAt(ElapsedTime);
        public float Danger => State == RunState.Won ? 0f : Mathf.Clamp01(1f - (Speed - MinSpeed) / config.dangerMargin);

        float Scroll => config.ScrollSpeed(Speed, ElapsedTime);

        void Awake()
        {
            Application.targetFrameRate = config.targetFrameRate;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            goalHint = string.Format(CultureInfo.InvariantCulture,
                "Chegue a {0:0.##}x sem cair abaixo do mínimo!", config.winSpeed);

            input = new RunnerInput(config, ui.IsBlockingPointer);
            input.LaneChanged += OnLaneChanged;
            input.HoldStarted += OnHoldStarted;
            input.HoldEnded += OnHoldEnded;
            input.PausePressed += OnPausePressed;
            input.ConfirmPressed += OnConfirmPressed;

            player.Init(config);
            spawner.Init(this, config, player);
            road.Init();
            feedback.Init(config);
            ui.Init(this, config);

            SetState(RunState.Menu);
        }

        void OnDestroy() => Time.timeScale = 1f;

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, MaxDeltaTime);

            if (State == RunState.Playing) input.PollGameplay();
            else input.PollMenus();

            if (State == RunState.Playing) TickRun(dt);
            else if (endTimer > 0f) TickEnd(dt);

            feedback.Tick(dt);
        }

        void TickRun(float dt)
        {
            float scroll = Scroll;
            ElapsedTime += dt;
            Speed += config.passiveGain * dt;
            player.Tick(dt);
            if (player.IsDefending) Speed -= config.DefenseDrain(player.HoldTime) * dt;

            road.Tick(dt, scroll);
            spawner.Tick(dt, scroll);
            MaxSpeed = Mathf.Max(MaxSpeed, Speed);

            if (Speed >= config.winSpeed)
            {
                EndRun(RunState.Won);
            }
            else if (Speed < MinSpeed)
            {
                EndRun(RunState.Captured);
            }
            else
            {
                Hint = PickHint();
                ui.RefreshHud();
            }
        }

        void TickEnd(float dt)
        {
            endTimer -= dt;
            if (endTimer <= 0f) ui.ShowEndPanel();
        }

        string PickHint()
        {
            if (!hasParried && spawner.FindAhead(LaneEntityType.Enemy, Scroll) != null) return "TOQUE para dar parry!";
            if (!hasChangedLane && spawner.FindAhead(LaneEntityType.Obstacle, Scroll) != null) return "DESLIZE para desviar!";
            if (ElapsedTime < GoalHintTime) return goalHint;
            return Danger > 0f ? "Perigo! Ganhe velocidade com parry" : "";
        }

        public void StartRun()
        {
            Time.timeScale = 1f;
            Speed = config.startSpeed;
            MaxSpeed = Speed;
            ElapsedTime = 0f;
            endTimer = 0f;
            hasParried = false;
            hasChangedLane = false;
            Hint = goalHint;

            input.Cancel();
            player.ResetForRun();
            spawner.ResetForRun();
            feedback.ResetForRun();
            SetState(RunState.Playing);
        }

        public void Pause()
        {
            if (State != RunState.Playing) return;
            input.Cancel();
            player.StopDefending();
            Time.timeScale = 0f;
            SetState(RunState.Paused);
        }

        public void Resume()
        {
            if (State != RunState.Paused) return;
            Time.timeScale = 1f;
            SetState(RunState.Playing);
        }

        public void OnContact(LaneEntity entity)
        {
            if (player.IsInvulnerable) return;

            bool isEnemy = entity.Type == LaneEntityType.Enemy;
            if (isEnemy && player.IsDefending) return;

            float loss = isEnemy ? config.enemyLossPercent : config.obstacleLossPercent;
            Speed *= 1f - loss / 100f;
            entity.Resolve(false);
            player.OnHit();
            feedback.PlayHit(isEnemy ? "Inimigo" : "Obstáculo", loss, player.transform.position);
        }

        void EndRun(RunState result)
        {
            input.Cancel();
            Hint = "";
            endTimer = Mathf.Max(0.01f, config.endPanelDelay);

            if (result == RunState.Won)
            {
                player.SetWon();
                feedback.PlayWin(player.transform.position);
            }
            else
            {
                player.SetCaptured();
                feedback.PlayCapture();
            }
            SetState(result);
        }

        void OnLaneChanged(int direction)
        {
            if (State != RunState.Playing || !player.ChangeLane(direction)) return;
            hasChangedLane = true;
            feedback.PlayLaneChange();
        }

        void OnHoldStarted()
        {
            if (State == RunState.Playing) player.StartDefending();
        }

        void OnHoldEnded(bool isTap)
        {
            if (State != RunState.Playing) return;
            player.StopDefending();
            if (isTap) TryParry();
        }

        void TryParry()
        {
            var target = spawner.FindAhead(LaneEntityType.Enemy, Scroll);
            if (target == null) return;

            hasParried = true;
            Speed += config.parryGain;
            target.Resolve(true);
            player.OnParry();
            feedback.PlayParry(player.transform.position);
        }

        void OnPausePressed()
        {
            if (State == RunState.Playing) Pause();
            else if (State == RunState.Paused) Resume();
        }

        void OnConfirmPressed()
        {
            if (State == RunState.Paused) Resume();
            else if (endTimer <= 0f) StartRun();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Pause();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && !Application.isEditor) Pause();
        }

        void SetState(RunState state)
        {
            State = state;
            ui.ShowState(state);
        }
    }
}
