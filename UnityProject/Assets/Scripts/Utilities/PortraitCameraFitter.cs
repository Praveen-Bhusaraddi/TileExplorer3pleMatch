using UnityEngine;

namespace TileExplorer.Utilities
{
    /// <summary>
    /// Dynamically adjusts vertical FOV so a target horizontal world width stays framed across
    /// varying mobile portrait aspect ratios (e.g., 9:16, 9:19.5, 9:21, and 3:4 tablets).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class PortraitCameraFitter : MonoBehaviour
    {
        [SerializeField, Min(1f)]
        private float targetWorldWidth = 6.4f;

        [SerializeField, Min(1f)]
        private float referenceDistance = 10.5f;

        [SerializeField, Range(25f, 80f)]
        private float minVerticalFov = 38f;

        [SerializeField, Range(25f, 85f)]
        private float maxVerticalFov = 72f;

        private Camera targetCamera;
        private int lastWidth;
        private int lastHeight;

        private void Awake()
        {
            targetCamera = GetComponent<Camera>();
            ApplyIfChanged();
        }

        private void Update()
        {
            ApplyIfChanged();
        }

        private void OnValidate()
        {
            maxVerticalFov = Mathf.Max(minVerticalFov, maxVerticalFov);
            if (targetCamera == null)
            {
                targetCamera = GetComponent<Camera>();
            }

            ApplyFov();
        }

        private void ApplyIfChanged()
        {
            int width = Screen.width;
            int height = Screen.height;
            if (width <= 0 || height <= 0 || (width == lastWidth && height == lastHeight))
            {
                return;
            }

            lastWidth = width;
            lastHeight = height;
            ApplyFov();
        }

        public void ApplyFov()
        {
            if (targetCamera == null || targetCamera.orthographic)
            {
                return;
            }

            float aspect = targetCamera.targetTexture != null && targetCamera.targetTexture.height > 0
                ? targetCamera.targetTexture.width / (float)targetCamera.targetTexture.height
                : (Screen.height > 0 ? Screen.width / (float)Screen.height : (9f / 16f));
            if (aspect <= 0.01f)
            {
                return;
            }

            float halfHorizontalTangent = (targetWorldWidth * 0.5f) / Mathf.Max(0.1f, referenceDistance);
            float halfVerticalTangent = halfHorizontalTangent / aspect;
            float computedFov = 2f * Mathf.Atan(halfVerticalTangent) * Mathf.Rad2Deg;
            targetCamera.fieldOfView = Mathf.Clamp(computedFov, minVerticalFov, maxVerticalFov);
        }
    }
}
