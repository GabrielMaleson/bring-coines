using UnityEngine;

namespace DragonStrike
{
    public enum EnemyState
    {
        Inactive,
        Advancing,
        Waiting,
        Striking,
        Dying,
    }

    public class Enemy : MonoBehaviour
    {
        const float DieDuration = 0.18f;
        const float DieScaleGrowth = 0.6f;
        const float StrikeScale = 1.25f;
        const float StrikeLunge = 0.35f;

        [SerializeField] EnemyType type;
        [SerializeField] SpriteRenderer body;
        [SerializeField] GameObject reachIndicator;

        GameManager game;
        GameConfig config;
        Color baseColor;
        Vector3 baseScale;
        float dieTimer;
        float punishTimer;

        public EnemyType Type => type;
        public EnemyState State { get; private set; }
        public bool IsAlive => State == EnemyState.Advancing || State == EnemyState.Waiting;
        public bool IsActive => State != EnemyState.Inactive;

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
            transform.position = position;
            body.color = baseColor;
            body.transform.localScale = baseScale;
            reachIndicator.SetActive(false);
            punishTimer = 0f;
            State = EnemyState.Advancing;
            gameObject.SetActive(true);
        }

        public float DistanceTo(float dragonY) => transform.position.y - dragonY;

        public void Tick(float dt, float speed, DragonController dragon)
        {
            switch (State)
            {
                case EnemyState.Advancing:
                    var position = transform.position;
                    float strikeY = dragon.Y + config.strikeDistance;
                    position.y = Mathf.Max(position.y - speed * dt, strikeY);
                    transform.position = position;
                    if (position.y <= strikeY) TryStrike(dragon);
                    break;

                case EnemyState.Waiting:
                    if (dragon.IsParrying)
                    {
                        punishTimer = 0f;
                    }
                    else
                    {
                        punishTimer += dt;
                        if (punishTimer >= config.redPunishDelay) TryStrike(dragon);
                    }
                    break;

                case EnemyState.Dying:
                    dieTimer -= dt;
                    float t = 1f - Mathf.Clamp01(dieTimer / DieDuration);
                    body.transform.localScale = baseScale * (1f + t * DieScaleGrowth);
                    var color = baseColor;
                    color.a *= 1f - t;
                    body.color = color;
                    if (dieTimer <= 0f) Deactivate();
                    break;
            }

            if (!IsActive) return;
            bool inReach = IsAlive && DistanceTo(dragon.Y) <= config.attackReach;
            if (reachIndicator.activeSelf != inReach) reachIndicator.SetActive(inReach);
        }

        public void PlayStrike()
        {
            State = EnemyState.Striking;
            reachIndicator.SetActive(false);
            body.transform.localScale = baseScale * StrikeScale;
            transform.position += Vector3.down * StrikeLunge;
        }

        public void Defeat(bool countsAsKill)
        {
            if (!IsAlive) return;
            State = EnemyState.Dying;
            dieTimer = DieDuration;
            reachIndicator.SetActive(false);
            if (countsAsKill) game.RegisterEnemyDefeated();
        }

        public void Deactivate()
        {
            State = EnemyState.Inactive;
            gameObject.SetActive(false);
        }

        void TryStrike(DragonController dragon)
        {
            switch (CombatRules.ResolveStrike(type, dragon.IsParrying, dragon.IsInvulnerable))
            {
                case StrikeOutcome.EnemyDefeated:
                    Defeat(true);
                    break;
                case StrikeOutcome.EnemyRepelled:
                    Defeat(false);
                    break;
                case StrikeOutcome.EnemyWaits:
                    State = EnemyState.Waiting;
                    punishTimer = 0f;
                    break;
                case StrikeOutcome.PlayerHit:
                    PlayStrike();
                    game.OnDragonHit();
                    break;
            }
        }
    }
}
