using UnityEngine;

namespace TileExplorer.Utilities
{
    /// <summary>
    /// Adjusts a RectTransform's normalized anchors to match Screen.safeArea for notches and rounded corners.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Rect lastSafeArea = Rect.zero;
        private Vector2Int lastScreenSize = Vector2Int.zero;
        private ScreenOrientation lastOrientation = ScreenOrientation.AutoRotation;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            ApplySafeAreaIfChanged();
        }

        private void Update()
        {
            ApplySafeAreaIfChanged();
        }

        private void ApplySafeAreaIfChanged()
        {
            int width = Screen.width;
            int height = Screen.height;
            if (width <= 0 || height <= 0)
            {
                return;
            }

            Rect safeArea = Screen.safeArea;
            ScreenOrientation orientation = Screen.orientation;

            if (safeArea == lastSafeArea
                && lastScreenSize.x == width
                && lastScreenSize.y == height
                && lastOrientation == orientation)
            {
                return;
            }

            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(width, height);
            lastOrientation = orientation;

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;

            anchorMin.x /= width;
            anchorMin.y /= height;
            anchorMax.x /= width;
            anchorMax.y /= height;

            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }
    }
}
