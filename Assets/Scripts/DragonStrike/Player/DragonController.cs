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

    /// <summary>
    /// The baby dragon. It stays in a single lane (Variação A), so it never moves;
    /// it only attacks (claws/tail) or parries (wings). Ticked by GameManager.
    /// </summary>
    public class DragonController : MonoBehaviour
    {
        static readonly Color BodyColor = new Color(0.35f, 0.85f, 0.4f);
        static readonly Color DefeatedColor = new Color(0.45f, 0.45f, 0.45f);

        GameConfig config;
        GameManager game;
        EnemySpawner spawner;

        SpriteRenderer body;
        SpriteRenderer slash;
        SpriteRenderer shield;

        float stateTimer;
        float invulnerableTimer;
        PlayerAction bufferedAction;
        float bufferTimer;

        public DragonState State { get; private set; }
        public bool IsParrying => State == DragonState.Parrying;
        public bool IsInvulnerable => invulnerableTimer > 0f;
        public float Y => transform.position.y;

        public void Init(GameConfig cfg, GameManager gm, EnemySpawner enemySpawner)
        {
            config = cfg;
            game = gm;
            spawner = enemySpawner;

            transform.position = new Vector3(0f, config.dragonY, 0f);

            body = SpriteFactory.CreateRenderer("Body", transform, SpriteFactory.Circle, BodyColor, 10);
            body.transform.localScale = Vector3.one * 1.1f;

            var wingL = SpriteFactory.CreateRenderer("WingL", body.transform, SpriteFactory.Circle, BodyColor * 0.8f, 9);
            wingL.transform.localPosition = new Vector3(-0.5f, -0.1f, 0f);
            wingL.transform.localScale = new Vector3(0.5f, 0.7f, 1f);
            var wingR = SpriteFactory.CreateRenderer("WingR", body.transform, SpriteFactory.Circle, BodyColor * 0.8f, 9);
            wingR.transform.localPosition = new Vector3(0.5f, -0.1f, 0f);
            wingR.transform.localScale = new Vector3(0.5f, 0.7f, 1f);

            // Attack visual: a white slash in front of the dragon, covering the attack reach.
            slash = SpriteFactory.CreateRenderer("Slash", transform, SpriteFactory.Square, new Color(1f, 1f, 1f, 0.85f), 12);
            slash.transform.localPosition = new Vector3(0f, config.attackReach * 0.55f, 0f);
            slash.transform.localScale = new Vector3(1.6f, 0.18f, 1f);
            slash.enabled = false;

            // Parry visual: a cyan wing-guard.
            shield = SpriteFactory.CreateRenderer("Shield", transform, SpriteFactory.Square, new Color(0.4f, 0.9f, 1f, 0.9f), 12);
            shield.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            shield.transform.localScale = new Vector3(1.5f, 0.25f, 1f);
            shield.enabled = false;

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
            // A zero-length state finishes immediately so it never eats a frame.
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
            if (target == null) return; // whiffed: the only cost is recovery time

            switch (CombatRules.ResolveAttack(target.Type, IsInvulnerable))
            {
                case AttackOutcome.EnemyDefeated:
                    target.Defeat(countsAsKill: true);
                    break;
                case AttackOutcome.PlayerHit:
                    target.PlayStrike();
                    game.OnDragonHit(target);
                    break;
                case AttackOutcome.NoEffect:
                    break;
            }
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

        void RefreshVisuals()
        {
            if (body == null) return;

            slash.enabled = State == DragonState.Attacking;
            shield.enabled = State == DragonState.Parrying;

            var c = State == DragonState.Defeated ? DefeatedColor : BodyColor;
            // Flicker while invulnerable.
            if (IsInvulnerable && Mathf.FloorToInt(Time.time * 12f) % 2 == 0) c.a = 0.35f;
            body.color = c;
        }
    }
}
