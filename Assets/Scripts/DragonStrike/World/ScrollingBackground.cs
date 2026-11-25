using UnityEngine;

namespace DragonStrike
{
    public class ScrollingBackground : MonoBehaviour
    {
        [Tooltip("Local Y below which a child wraps back up.")]
        [SerializeField] float wrapBelowY = -8f;
        [Tooltip("Distance a child jumps up when it wraps.")]
        [SerializeField, Min(0.01f)] float wrapDistance = 16f;

        Transform[] items;

        void Awake()
        {
            items = new Transform[transform.childCount];
            for (int i = 0; i < items.Length; i++) items[i] = transform.GetChild(i);
        }

        public void Tick(float distance)
        {
            foreach (var item in items)
            {
                var position = item.localPosition;
                position.y -= distance;
                if (position.y < wrapBelowY) position.y += wrapDistance;
                item.localPosition = position;
            }
        }
    }
}
