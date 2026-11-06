using System.Collections.Generic;
using UnityEngine;

namespace DragonStrike
{
    /// <summary>
    /// A top-down road with scrolling edge markers and roadside bushes, so the run speed shows.
    /// Placeholder art; swap the sprites for real tiles later.
    /// </summary>
    public class ScrollingBackground : MonoBehaviour
    {
        const float RoadWidth = 3.2f;

        readonly List<Transform> scrollers = new List<Transform>();
        float span;
        float bottomY;

        public void Init(GameConfig config)
        {
            float height = config.cameraOrthoSize * 2f;
            span = height + 4f;
            bottomY = -config.cameraOrthoSize - 2f;

            var road = SpriteFactory.CreateRenderer("Road", transform, SpriteFactory.Square, new Color(0.55f, 0.45f, 0.33f), -20);
            road.transform.localScale = new Vector3(RoadWidth, span, 1f);

            var markerColor = new Color(0.42f, 0.34f, 0.25f);
            const float markerSpacing = 1.5f;
            int markers = Mathf.CeilToInt(span / markerSpacing);
            for (int i = 0; i < markers; i++)
            {
                float y = bottomY + i * markerSpacing;
                foreach (float x in new[] { -RoadWidth * 0.5f + 0.15f, RoadWidth * 0.5f - 0.15f })
                {
                    var m = SpriteFactory.CreateRenderer("Marker", transform, SpriteFactory.Square, markerColor, -19);
                    m.transform.localPosition = new Vector3(x, y, 0f);
                    m.transform.localScale = new Vector3(0.12f, 0.6f, 1f);
                    scrollers.Add(m.transform);
                }
            }

            var bushColor = new Color(0.12f, 0.45f, 0.18f);
            var rng = new System.Random(1234);
            for (int i = 0; i < 18; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (RoadWidth * 0.5f + 0.6f + (float)rng.NextDouble() * 2.2f);
                float y = bottomY + (float)rng.NextDouble() * span;
                var b = SpriteFactory.CreateRenderer("Bush", transform, SpriteFactory.Circle, bushColor, -18);
                b.transform.localPosition = new Vector3(x, y, 0f);
                b.transform.localScale = Vector3.one * (0.5f + (float)rng.NextDouble() * 0.7f);
                scrollers.Add(b.transform);
            }
        }

        public void Tick(float dt, float speed)
        {
            float dy = speed * dt;
            foreach (var t in scrollers)
            {
                var p = t.localPosition;
                p.y -= dy;
                if (p.y < bottomY) p.y += span;
                t.localPosition = p;
            }
        }
    }
}
