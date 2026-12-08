using UnityEngine;

namespace ParryDragon
{
    public class RunnerPlayer : MonoBehaviour
    {
        const float BlinkInterval = 0.08f;
        const float FlashDuration = 0.25f;

        [SerializeField] SpriteRenderer body;
        [SerializeField] GameObject shield;
        [SerializeField] SpriteRenderer parryFlash;
        [SerializeField] Color normalColor = new Color32(0x4c, 0xc9, 0xf0, 0xff);
        [SerializeField] Color defendingColor = new Color32(0x4a, 0xde, 0x80, 0xff);
        [SerializeField] Color capturedColor = new Color32(0x6b, 0x72, 0x80, 0xff);
        [SerializeField] float flashMaxScale = 1.6f;

        RunnerConfig config;
        Vector3 bodyScale;
        Color flashColor;
        float invulnerableTimer;
        float flashTimer;

        public int Lane { get; private set; }
        public bool IsDefending { get; private set; }
        public float HoldTime { get; private set; }
        public bool IsInvulnerable => invulnerableTimer > 0f;
        public float Y => transform.position.y;

        public void Init(RunnerConfig config)
        {
            this.config = config;
            bodyScale = body.transform.localScale;
            flashColor = parryFlash.color;
            ResetForRun();
        }

        public void ResetForRun()
        {
            Lane = RunnerConfig.LaneCount / 2;
            IsDefending = false;
            HoldTime = 0f;
            invulnerableTimer = 0f;
            flashTimer = 0f;
            SetX(config.LaneX(Lane));
            RefreshVisuals();
        }

        public bool ChangeLane(int direction)
        {
            int target = Mathf.Clamp(Lane + direction, 0, RunnerConfig.LaneCount - 1);
            if (target == Lane) return false;
            Lane = target;
            return true;
        }

        public void StartDefending()
        {
            IsDefending = true;
            HoldTime = 0f;
        }

        public void StopDefending() => IsDefending = false;

        public void OnParry() => flashTimer = FlashDuration;

        public void OnHit() => invulnerableTimer = config.invulnerability;

        public void SetWon()
        {
            ClearEffects();
            RefreshVisuals();
        }

        public void SetCaptured()
        {
            ClearEffects();
            RefreshVisuals();
            body.color = capturedColor;
        }

        public void Tick(float dt)
        {
            if (IsDefending) HoldTime += dt;
            invulnerableTimer = Mathf.Max(0f, invulnerableTimer - dt);
            flashTimer = Mathf.Max(0f, flashTimer - dt);

            SetX(Mathf.MoveTowards(transform.position.x, config.LaneX(Lane), config.laneSlideSpeed * dt));
            RefreshVisuals();
        }

        void ClearEffects()
        {
            IsDefending = false;
            invulnerableTimer = 0f;
            flashTimer = 0f;
        }

        void SetX(float x)
        {
            var position = transform.position;
            position.x = x;
            transform.position = position;
        }

        void RefreshVisuals()
        {
            bool blink = IsInvulnerable && Mathf.FloorToInt(invulnerableTimer / BlinkInterval) % 2 == 0;
            var color = IsDefending ? defendingColor : normalColor;
            color.a = blink ? 0.25f : 1f;
            body.color = color;

            float flash = flashTimer / FlashDuration;
            body.transform.localScale = bodyScale * (1f + 0.3f * flash);
            shield.SetActive(IsDefending);

            parryFlash.gameObject.SetActive(flashTimer > 0f);
            parryFlash.transform.localScale = Vector3.one * Mathf.Lerp(flashMaxScale, config.entitySize, flash);
            parryFlash.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashColor.a * flash);
        }
    }
}
