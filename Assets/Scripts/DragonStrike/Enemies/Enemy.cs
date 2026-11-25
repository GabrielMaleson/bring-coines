using UnityEngine;

namespace DragonStrike
{
    public enum EnemyState
    {
        Inactive,
        Advancing,
        WindingUp,
        Stunned,
        Striking,
        Dying,
    }

    public class Enemy : MonoBehaviour
    {
        const float DieDuration = 0.18f;
        const float DieScaleGrowth = 0.6f;
        const float HitPunchDuration = 0.1f;
        const float HitPunchScale = 0.2f;
        const float StrikeScale = 1.25f;
        const float StrikeLunge = 0.35f;

        [Header("Stats")]
        [SerializeField, Min(1)] int tier = 1;
        [SerializeField, Min(1)] int maxHealth = 1;
        [SerializeField, Min(0.1f)] float speedMultiplier = 1f;
        [Tooltip("Telegraph time before the strike lands. Parry must be active when it lands.")]
        [SerializeField, Min(0.05f)] float windupTime = 0.6f;
        [SerializeField, Range(0f, 1f)] float parryDefeatChance;
        [SerializeField, Range(0f, 1f)] float parryPushBackChance;

        [Header("Visuals")]
        [SerializeField] SpriteRenderer body;
        [SerializeField] GameObject windupIndicator;
        [SerializeField] GameObject stunIndicator;

        GameManager game;
        GameConfig config;
        Vector3 laneStart;
        Color baseColor;
        Vector3 baseScale;
        float stateTimer;
        float hitPunchTimer;

        public int Tier => tier;
        public int Health { get; private set; }
        public EnemyState State { get; private set; }
        public bool IsActive => State != EnemyState.Inactive;
        public bool IsAlive => State == EnemyState.Advancing || State == EnemyState.WindingUp || State == EnemyState.Stunned;
        public bool IsStunned => State == EnemyState.Stunned;
        public float Y => transform.position.y;

        public void Init(GameManager game, GameConfig config)
        {
            this.game = game;
            this.config = config;
            baseColor = body.color;
            baseScale = body.transform.localScale;
            Deactivate();
        }

        public void Spawn(Vector3 position)
        {
            laneStart = position;
            transform.position = position;
            Health = maxHealth;
            hitPunchTimer = 0f;
            body.color = baseColor;
            body.transform.localScale = baseScale;
            SetState(EnemyState.Advancing, 0f);
            gameObject.SetActive(true);
        }

        public float DistanceTo(float dragonY) => Y - dragonY;

        public void Tick(float dt, float laneSpeed, float stopY, DragonController dragon)
        {
            if (!IsActive) return;

            switch (State)
            {
                case EnemyState.Advancing:
                    var position = transform.position;
                    position.y = Mathf.Max(position.y - laneSpeed * speedMultiplier * dt, stopY);
                    transform.position = position;
                    if (position.y <= dragon.Y + config.strikeDistance) SetState(EnemyState.WindingUp, windupTime);
                    break;

                case EnemyState.WindingUp:
                    stateTimer -= dt;
                    if (stateTimer <= 0f) Strike(dragon);
                    break;

                case EnemyState.Stunned:
                    stateTimer -= dt;
                    if (stateTimer <= 0f) SetState(EnemyState.WindingUp, windupTime);
                    break;

                case EnemyState.Dying:
                    stateTimer -= dt;
                    float t = 1f - Mathf.Clamp01(stateTimer / DieDuration);
                    body.transform.localScale = baseScale * (1f + t * DieScaleGrowth);
                    var color = baseColor;
                    color.a *= 1f - t;
                    body.color = color;
                    if (stateTimer <= 0f) Deactivate();
                    return;
            }

            if (hitPunchTimer > 0f)
            {
                hitPunchTimer -= dt;
                float punch = Mathf.Clamp01(hitPunchTimer / HitPunchDuration) * HitPunchScale;
                body.transform.localScale = baseScale * (1f - punch);
            }
        }

        public void TakeHit(int damage)
        {
            if (!IsAlive) return;

            Health -= CombatRules.Damage(damage, IsStunned, config.stunnedDamageMultiplier);
            if (Health <= 0)
            {
                Defeat();
                return;
            }
            hitPunchTimer = HitPunchDuration;
        }

        public void PlayStrike()
        {
            SetState(EnemyState.Striking, 0f);
            body.transform.localScale = baseScale * StrikeScale;
            transform.position += Vector3.down * StrikeLunge;
        }

        public void Deactivate()
        {
            SetState(EnemyState.Inactive, 0f);
            gameObject.SetActive(false);
        }

        void Strike(DragonController dragon)
        {
            bool parryDefeats = Random.value < parryDefeatChance;
            bool parryPushesBack = Random.value < parryPushBackChance;

            switch (CombatRules.ResolveStrike(dragon.IsParrying, dragon.IsInvulnerable, parryDefeats, parryPushesBack))
            {
                case StrikeOutcome.PlayerHit:
                    PlayStrike();
                    game.OnDragonHit();
                    break;
                case StrikeOutcome.ParryDefeat:
                    Defeat();
                    break;
                case StrikeOutcome.ParryStun:
                    SetState(EnemyState.Stunned, config.stunDuration);
                    break;
                case StrikeOutcome.ParryPushBack:
                case StrikeOutcome.Repelled:
                    transform.position = laneStart;
                    SetState(EnemyState.Advancing, 0f);
                    break;
            }
        }

        void Defeat()
        {
            body.transform.localScale = baseScale;
            SetState(EnemyState.Dying, DieDuration);
            game.OnEnemyDefeated(this);
        }

        void SetState(EnemyState state, float duration)
        {
            State = state;
            stateTimer = duration;
            windupIndicator.SetActive(state == EnemyState.WindingUp);
            stunIndicator.SetActive(state == EnemyState.Stunned);
        }
    }
}
