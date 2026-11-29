using TMPro;
using UnityEngine;

namespace TileExplorer.Tiles
{
    /// <summary>
    /// Lightweight 3D tile presentation controller for Milestone 1 visual and touch validation.
    /// Uses MaterialPropertyBlock to avoid per-instance material duplication.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TileVisualPrototype : MonoBehaviour
    {
        private static readonly int BaseColorPropertyId = Shader.PropertyToID("_BaseColor");

        [Header("Visual References")]
        [SerializeField]
        private Transform visualRoot;

        [SerializeField]
        private MeshRenderer accentRenderer;

        [SerializeField]
        private TMP_Text faceLabel;

        [Header("Appearance")]
        [SerializeField]
        private string tileCode = "A";

        [SerializeField]
        private Color accentColor = new Color(0.95f, 0.45f, 0.35f, 1f);

        [Header("Tap Feedback")]
        [SerializeField, Min(0.05f)]
        private float bounceDuration = 0.24f;

        [SerializeField, Min(0f)]
        private float bounceHeight = 0.16f;

        [SerializeField, Min(1f)]
        private float bouncePeakScale = 1.09f;

        private MaterialPropertyBlock propertyBlock;
        private Vector3 restLocalPosition;
        private Vector3 restLocalScale = Vector3.one;
        private float bounceTimer = -1f;

        public string TileCode => tileCode;
        public Color AccentColor => accentColor;
        public int TapCount { get; private set; }

        private void Awake()
        {
            CacheRestTransform();
            ApplyVisualProperties();
        }

        private void OnValidate()
        {
            ApplyVisualProperties();
        }

        private void Update()
        {
            if (bounceTimer < 0f || visualRoot == null)
            {
                return;
            }

            bounceTimer += Time.deltaTime;
            float normalized = Mathf.Clamp01(bounceTimer / bounceDuration);
            float arch = Mathf.Sin(normalized * Mathf.PI);

            visualRoot.localPosition = restLocalPosition + Vector3.up * (arch * bounceHeight);
            float scale = Mathf.Lerp(1f, bouncePeakScale, arch);
            visualRoot.localScale = restLocalScale * scale;

            if (normalized >= 1f)
            {
                visualRoot.localPosition = restLocalPosition;
                visualRoot.localScale = restLocalScale;
                bounceTimer = -1f;
            }
        }

        public void Configure(string code, Color color)
        {
            tileCode = string.IsNullOrEmpty(code) ? "?" : code;
            accentColor = color;
            ApplyVisualProperties();
        }

        public void TriggerTapFeedback()
        {
            CacheRestTransform();
            TapCount++;
            bounceTimer = 0f;
        }

        private void CacheRestTransform()
        {
            if (visualRoot == null)
            {
                visualRoot = transform;
            }

            if (bounceTimer < 0f)
            {
                restLocalPosition = visualRoot.localPosition;
                restLocalScale = visualRoot.localScale;
            }
        }

        private void ApplyVisualProperties()
        {
            if (faceLabel != null)
            {
                faceLabel.text = tileCode;
            }

            if (accentRenderer == null)
            {
                return;
            }

            propertyBlock ??= new MaterialPropertyBlock();
            accentRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(BaseColorPropertyId, accentColor);
            accentRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
