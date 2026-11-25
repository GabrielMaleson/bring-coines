using UnityEngine;

namespace DragonStrike
{
    public enum DragonState
    {
        Idle,
        Attacking,
        Parrying,
        Recovering,
        Defeated,
    }

    public class DragonController : MonoBehaviour
    {
        const float FlickerRate = 12f;
        const float FlickerAlpha = 0.35f;

        [SerializeField] SpriteRenderer body;
        [SerializeField] GameObject attackVisual;
        [SerializeField] GameObject parryVisual;
        [SerializeField] Color defeatedColor = new Color(0.45f, 0.45f, 0.45f);

        GameManager game;
        GameConfig config;
        EnemySpawner spawner;
        Color baseColor;

        float stateTimer;
        float invulnerableTimer;
        PlayerAction bufferedAction;
        float bufferTimer;

        public DragonState State { get; private set; }
        public bool IsParrying => State == DragonState.Parrying;
        public bool IsInvulnerable => invulnerableTimer > 0f;
        public float Y => transform.position.y;

        public void Init(GameManager game, GameConfig config, EnemySpawner spawner)
        {
            this.game = game;
            this.config = config;
            this.spawner = spawner;
            baseColor = body.color;
            ResetForRun();
        }

        public void ResetForRun()
        {
            State = DragonState.Idle;
            stateTimer = 0f;
            invulnerableTimer = 0f;
            bufferedAction = PlayerAction.None;
            bufferTimer = 0f;
            RefreshVisuals();
        }

        public void RequestAction(PlayerAction action)
        {
            if (action == PlayerAction.None || State == DragonState.Defeated) return;

            if (State == DragonState.Idle)
            {
                Perform(action);
            }
            else
            {
                bufferedAction = action;
                bufferTimer = config.inputBufferTime;
            }
        }

        public void Tick(float dt)
        {
            if (State == DragonState.Defeated) return;

            if (invulnerableTimer > 0f) invulnerableTimer -= dt;
            if (bufferTimer > 0f)
            {
                bufferTimer -= dt;
                if (bufferTimer <= 0f) bufferedAction = PlayerAction.None;
            }

            if (State != DragonState.Idle)
            {
                stateTimer -= dt;
                if (stateTimer <= 0f) AdvanceState();
            }

            if (State == DragonState.Idle && bufferedAction != PlayerAction.None)
            {
                var action = bufferedAction;
                bufferedAction = PlayerAction.None;
                Perform(action);
            }

            RefreshVisuals();
        }

        public void SetDefeated()
        {
            State = DragonState.Defeated;
            bufferedAction = PlayerAction.None;
            RefreshVisuals();
        }

        public void Revive(float invulnerability)
        {
            ResetForRun();
            invulnerableTimer = invulnerability;
        }

        void AdvanceState()
        {
            switch (State)
            {
                case DragonState.Attacking:
                    SetState(DragonState.Recovering, config.attackRecovery);
                    break;
                case DragonState.Parrying:
                    SetState(DragonState.Recovering, config.parryRecovery);
                    break;
                case DragonState.Recovering:
                    SetState(DragonState.Idle, 0f);
                    break;
            }
        }

        void SetState(DragonState state, float duration)
        {
            State = state;
            stateTimer = duration;
            if (state != DragonState.Idle && duration <= 0f) AdvanceState();
        }

        void Perform(PlayerAction action)
        {
            if (action == PlayerAction.Parry)
            {
                SetState(DragonState.Parrying, config.parryDuration);
                return;
            }

            SetState(DragonState.Attacking, config.attackDuration);

            var target = spawner.GetClosestInReach(Y, config.attackReach);
            if (target == null) return;

            switch (CombatRules.ResolveAttack(target.Type, IsInvulnerable))
            {
                case AttackOutcome.EnemyDefeated:
                    target.Defeat(true);
                    break;
                case AttackOutcome.PlayerHit:
                    target.PlayStrike();
                    game.OnDragonHit();
                    break;
            }
        }

        void RefreshVisuals()
        {
            SetActive(attackVisual, State == DragonState.Attacking);
            SetActive(parryVisual, State == DragonState.Parrying);

            var color = State == DragonState.Defeated ? defeatedColor : baseColor;
            if (IsInvulnerable && Mathf.FloorToInt(Time.time * FlickerRate) % 2 == 0) color.a *= FlickerAlpha;
            body.color = color;
        }

        static void SetActive(GameObject target, bool active)
        {
            if (target.activeSelf != active) target.SetActive(active);
        }
    }
}
