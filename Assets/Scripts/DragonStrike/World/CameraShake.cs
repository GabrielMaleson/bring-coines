using UnityEngine;

namespace DragonStrike
{
    /// <summary>Small screen shake on hit. Uses unscaled time so it also plays while time is frozen.</summary>
    public class CameraShake : MonoBehaviour
    {
        Vector3 basePosition;
        float timer;
        float duration;
        float magnitude;

        void Awake() => basePosition = transform.localPosition;

        public void Shake(float seconds, float strength)
        {
            duration = timer = seconds;
            magnitude = strength;
        }

        void LateUpdate()
        {
            if (timer <= 0f) return;
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f)
            {
                transform.localPosition = basePosition;
                return;
            }
            float falloff = timer / duration;
            Vector2 offset = Random.insideUnitCircle * magnitude * falloff;
            transform.localPosition = basePosition + new Vector3(offset.x, offset.y, 0f);
        }
    }
}
