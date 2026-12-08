using UnityEngine;

namespace ParryDragon
{
    public enum LaneEntityType
    {
        Enemy,
        Obstacle,
    }

    public class LaneEntity : MonoBehaviour
    {
        const float ExitDuration = 0.3f;

        [SerializeField] LaneEntityType type;
        [SerializeField] SpriteRenderer body;
        [Tooltip("Enemies only. Leave empty on obstacles.")]
        [SerializeField] SpriteRenderer parryZone;
        [SerializeField] Color zoneColor = new Color32(0xe5, 0x38, 0x3b, 0x38);
        [SerializeField] Color zoneLiveColor = new Color32(0xff, 0xd1, 0x66, 0x61);
        [SerializeField] float knockbackSpeed = 12f;

        Color bodyColor;
        float exitTimer;
        bool knockedBack;

        public LaneEntityType Type => type;
        public int Lane { get; private set; }
        public bool IsResolved { get; private set; }
        public bool IsActive => gameObject.activeSelf;
        public float Y => transform.position.y;

        public void Init() => bodyColor = body.color;

        public void Spawn(int lane, Vector3 position)
        {
            Lane = lane;
            IsResolved = false;
            transform.position = position;
            body.color = bodyColor;
            gameObject.SetActive(true);
        }

        public void Deactivate() => gameObject.SetActive(false);

        public void Resolve(bool knockback)
        {
            IsResolved = true;
            knockedBack = knockback;
            exitTimer = ExitDuration;
            if (parryZone != null) parryZone.gameObject.SetActive(false);
        }

        public void Tick(float dt, float scroll)
        {
            float velocity = IsResolved && knockedBack ? knockbackSpeed : -scroll;
            transform.position += Vector3.up * (velocity * dt);

            if (!IsResolved) return;

            exitTimer -= dt;
            var color = bodyColor;
            color.a *= Mathf.Clamp01(exitTimer / ExitDuration);
            body.color = color;
            if (exitTimer <= 0f) Deactivate();
        }

        public void RefreshZone(float length, float size, bool visible, bool live)
        {
            if (parryZone == null) return;
            parryZone.gameObject.SetActive(visible);
            if (!visible) return;

            parryZone.transform.localPosition = new Vector3(0f, -(size + length) * 0.5f, 0f);
            parryZone.transform.localScale = new Vector3(size, length, 1f);
            parryZone.color = live ? zoneLiveColor : zoneColor;
        }
    }
}
