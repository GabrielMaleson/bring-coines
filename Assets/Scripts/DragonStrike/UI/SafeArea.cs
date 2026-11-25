using UnityEngine;

namespace DragonStrike
{
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        RectTransform rectTransform;
        Rect lastArea;
        Vector2Int lastScreen;

        void Awake()
        {
            rectTransform = (RectTransform)transform;
            Apply();
        }

        void Update()
        {
            if (Screen.safeArea != lastArea || lastScreen.x != Screen.width || lastScreen.y != Screen.height)
                Apply();
        }

        void Apply()
        {
            lastArea = Screen.safeArea;
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;

            var size = new Vector2(Screen.width, Screen.height);
            rectTransform.anchorMin = lastArea.min / size;
            rectTransform.anchorMax = lastArea.max / size;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }
    }
}
