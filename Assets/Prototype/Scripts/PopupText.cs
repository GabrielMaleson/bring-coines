using TMPro;
using UnityEngine;

namespace ParryDragon
{
    public class PopupText : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField, Min(0.01f)] float duration = 0.9f;
        [SerializeField] float riseSpeed = 0.6f;

        float timer;

        public void Show(string text, Color color, Vector3 position)
        {
            label.text = text;
            label.color = color;
            transform.position = position;
            timer = duration;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            timer = 0f;
            gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (timer <= 0f) return;
            timer -= dt;
            transform.position += Vector3.up * (riseSpeed * dt);
            label.alpha = Mathf.Clamp01(timer / duration);
            if (timer <= 0f) Hide();
        }
    }
}
