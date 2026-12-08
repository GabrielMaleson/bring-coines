using UnityEngine;

namespace ParryDragon
{
    public class RoadScroller : MonoBehaviour
    {
        [Tooltip("Vertical distance between two dash rows.")]
        [SerializeField, Min(0.01f)] float rowSpacing = 0.9f;

        Vector3 basePosition;
        float offset;

        public void Init() => basePosition = transform.localPosition;

        public void Tick(float dt, float scroll)
        {
            offset = Mathf.Repeat(offset + scroll * dt, rowSpacing);
            transform.localPosition = basePosition + Vector3.down * offset;
        }
    }
}
