using UnityEngine;

namespace DragonStrike
{
    public enum EnemyState
    {
        Inactive,
        Advancing,
        /// <summary>Red only: holds in front of a raised guard, waiting for it to drop.</summary>
        Waiting,
        Striking,
        Dying,
    }

    /// <summary>
    /// A kingdom soldier running at the dragon. Red = attack it, Blue = parry it.
    /// Shapes differ too (diamond vs. circle) so colour-blind players can tell them apart.
    /// Pooled and ticked by EnemySpawner.
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        public static readonly Color RedColor = new Color(0.9f, 0.25f, 0.25f);
        public static readonly Color BlueColor = new Color(0.25f, 0.5f, 0.95f);

        const float DieDuration = 0.18f;

        GameConfig config;
        GameManager game;
        SpriteRenderer body;
        SpriteRenderer reachMarker;

        float stateTimer;
        float punishTimer;
        Vector3 baseScale = Vector3.one;

        public EnemyType Type { get; private set; }
        public EnemyState State { get; private set; } = EnemyState.Inactive;
        public bool IsAlive => State == EnemyState.Advancing || State == EnemyState.Waiting;
        public bool IsActive => State != EnemyState.Inactive;

        public void Init(GameConfig cfg, GameManager gm)
        {
            config = cfg;
            game = gm;
            body = SpriteFactory.CreateRenderer("Body", transform, SpriteFactory.Square, Color.white, 5);
            reachMarker = SpriteFactory.CreateRenderer("InReach", transform, SpriteFactory.Circle, new Color(1f, 1f, 1f, 0.25f), 4);
            reachMarker.transform.localScale = Vector3.one * 1.4f;
            gameObject.SetActive(false);
        }

        public void Spawn(EnemyType type, Vector3 position)
        {
            Type = type;
            transform.position = position;

            if (type == EnemyType.Red)
            {
                body.sprite = SpriteFactory.Square;
                body.color = RedColor;
                body.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                baseScale = Vector3.one * 0.75f;
            }
            else
            {
                body.sprite = SpriteFactory.Circle;
                body.color = BlueColor;
                body.transform.localRotation = Quaternion.identity;
                baseScale = Vector3.one * 0.95f;
            }

            body.transform.localScale = baseScale;
            reachMarker.enabled = false;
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
                {
                    var p = transform.position;
                    p.y -= speed * dt;
                    float strikeY = dragon.Y + config.strikeDistance;
                    if (p.y <= strikeY)
                    {
                        p.y = strikeY;
                        transform.position = p;
                        TryStrike(dragon);
                    }
                    else
                    {
                        transform.position = p;
                    }
                    break;
                }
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
                    stateTimer -= dt;
                    float t = 1f - Mathf.Clamp01(stateTimer / DieDuration);
                    body.transform.localScale = baseScale * (1f + t * 0.6f);
                    var c = body.color;
                    c.a = 1f - t;
                    body.color = c;
                    if (stateTimer <= 0f) Deactivate();
                    break;
            }

            if (reachMarker.enabled != (IsAlive && DistanceTo(dragon.Y) <= config.attackReach))
                reachMarker.enabled = !reachMarker.enabled;
        }

        void TryStrike(DragonController dragon)
        {
            switch (CombatRules.ResolveStrike(Type, dragon.IsParrying, dragon.IsInvulnerable))
            {
                case StrikeOutcome.EnemyDefeated:
                    Defeat(countsAsKill: true);
                    break;
                case StrikeOutcome.EnemyRepelled:
                    Defeat(countsAsKill: false);
                    break;
                case StrikeOutcome.EnemyWaits:
                    State = EnemyState.Waiting;
                    punishTimer = 0f;
                    break;
                case StrikeOutcome.PlayerHit:
                    PlayStrike();
                    game.OnDragonHit(this);
                    break;
            }
        }

        /// <summary>
        /// Freeze-frame pose for the hit that ends the run: the game stops ticking on defeat,
        /// so this is applied instantly and not animated.
        /// </summary>
        public void PlayStrike()
        {
            State = EnemyState.Striking;
            reachMarker.enabled = false;
            body.transform.localScale = baseScale * 1.25f;
            var p = transform.position;
            p.y -= 0.35f; // lunge toward the dragon
            transform.position = p;
        }

        public void Defeat(bool countsAsKill)
        {
            if (!IsAlive) return;
            State = EnemyState.Dying;
            stateTimer = DieDuration;
            reachMarker.enabled = false;
            if (countsAsKill) game.RegisterEnemyDefeated(this);
        }

        public void Deactivate()
        {
            State = EnemyState.Inactive;
            gameObject.SetActive(false);
        }
    }
}
