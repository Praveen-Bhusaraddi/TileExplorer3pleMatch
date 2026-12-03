using System;
using TMPro;
using UnityEngine;

namespace TileExplorer.Tiles
{
    /// <summary>
    /// Pooled 3D tile view supporting accessibility tinting, smooth board-to-tray flight,
    /// hint pulsing, hammer targeting feedback, and triple-match pop clear animation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TileView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private static readonly Color AccessibleBodyTint = Color.white;
        private static readonly Color AccessibleFaceTint = new Color(0.995f, 0.992f, 0.985f, 1f);
        private static readonly Color CoveredBodyTint = new Color(0.50f, 0.54f, 0.62f, 1f);
        private static readonly Color CoveredIconTint = new Color(0.54f, 0.58f, 0.66f, 0.90f);

        [Header("Scene Components")]
        [SerializeField]
        private Transform visualRoot;

        [SerializeField]
        private MeshRenderer bodyRenderer;

        [SerializeField]
        private MeshRenderer accentRenderer;

        [SerializeField]
        private SpriteRenderer iconRenderer;

        [SerializeField]
        private Renderer dropShadowRenderer;

        [SerializeField]
        private BoxCollider tapCollider;

        private MaterialPropertyBlock bodyBlock;
        private MaterialPropertyBlock accentBlock;

        private Color baseAccentColor = Color.white;
        private bool isAccessible = true;
        private bool isInTray;
        private bool isHinted;
        private bool isHammerCandidate;
        private bool colorFriendlyEnabled;
        private float pulseClock;
        private TextMeshPro colorBlindBadge;

        private static readonly string[] ColorFriendlyCodes =
        {
            "A", "B", "C", "D", "E", "F", "G", "H", "I",
            "J", "K", "L", "M", "N", "O", "P", "Q", "R"
        };

        private enum AnimationMode
        {
            None = 0,
            Move = 1,
            MatchPop = 2,
            ShuffleBob = 3
        }

        private AnimationMode activeAnimation = AnimationMode.None;
        private float animElapsed;
        private float animDuration;
        private float animArcHeight;
        private Vector3 animStartPos;
        private Vector3 animTargetPos;
        private Vector3 animStartScale;
        private Vector3 animTargetScale;
        private Quaternion animStartRot;
        private Quaternion animTargetRot;
        private Action onAnimComplete;

        public int InstanceId { get; private set; } = -1;
        public int TypeId { get; private set; } = -1;
        public bool IsAnimating => activeAnimation != AnimationMode.None;

        private void Awake()
        {
            if (visualRoot == null)
            {
                visualRoot = transform;
            }
        }

        private void Update()
        {
            if (activeAnimation != AnimationMode.None)
            {
                UpdateActiveAnimation();
            }

            UpdatePulseVisual();
        }

        public void Bind(int instanceId, TileDefinitionSO definition)
        {
            InstanceId = instanceId;
            ApplyDefinition(definition);
            isHinted = false;
            isHammerCandidate = false;
            isInTray = false;
            activeAnimation = AnimationMode.None;
            onAnimComplete = null;
            if (visualRoot != null)
            {
                visualRoot.localPosition = Vector3.zero;
                visualRoot.localScale = Vector3.one;
                visualRoot.localRotation = Quaternion.identity;
            }
            transform.localScale = Vector3.one;
        }

        public void ApplyDefinition(TileDefinitionSO definition)
        {
            if (definition != null)
            {
                TypeId = definition.TileId;
                baseAccentColor = definition.AccentColor;
                if (iconRenderer != null)
                {
                    iconRenderer.sprite = definition.IconSprite;
                }
            }
            else
            {
                TypeId = 0;
                baseAccentColor = new Color(0.24f, 0.68f, 0.85f, 1f);
            }

            RefreshAppearance();
        }

        public void SetBoardState(bool accessible)
        {
            isInTray = false;
            isAccessible = accessible;
            if (tapCollider != null)
            {
                tapCollider.enabled = accessible;
            }

            if (!accessible)
            {
                isHinted = false;
                isHammerCandidate = false;
            }

            RefreshAppearance();
        }

        public void SetInTrayState()
        {
            isInTray = true;
            isAccessible = true;
            isHinted = false;
            isHammerCandidate = false;
            if (tapCollider != null)
            {
                tapCollider.enabled = false;
            }

            RefreshAppearance();
        }

        public void SetHintHighlight(bool hinted)
        {
            isHinted = hinted;
            if (!hinted && !isHammerCandidate && visualRoot != null)
            {
                visualRoot.localScale = Vector3.one;
                visualRoot.localPosition = Vector3.zero;
            }
        }

        public void SetColorFriendlyMode(bool enabled)
        {
            colorFriendlyEnabled = enabled;
            RefreshColorBlindBadge();
            RefreshAppearance();
        }

        public void SetHammerCandidate(bool active)
        {
            isHammerCandidate = active && !isInTray && isAccessible;
            if (!isHammerCandidate && !isHinted && visualRoot != null)
            {
                visualRoot.localScale = Vector3.one;
                visualRoot.localPosition = Vector3.zero;
            }
        }

        public void AnimateMoveTo(
            Vector3 worldPosition,
            Quaternion worldRotation,
            Vector3 worldScale,
            float duration,
            float arcHeight,
            Action onComplete = null)
        {
            if (duration <= 0.001f)
            {
                activeAnimation = AnimationMode.None;
                transform.position = worldPosition;
                transform.rotation = worldRotation;
                transform.localScale = worldScale;
                onComplete?.Invoke();
                return;
            }

            activeAnimation = AnimationMode.Move;
            animElapsed = 0f;
            animDuration = Mathf.Max(0.02f, duration);
            animArcHeight = arcHeight;
            animStartPos = transform.position;
            animTargetPos = worldPosition;
            animStartRot = transform.rotation;
            animTargetRot = worldRotation;
            animStartScale = transform.localScale;
            animTargetScale = worldScale;
            onAnimComplete = onComplete;
        }

        public void PlayShuffleAnimation(float duration = 0.28f, Action onComplete = null)
        {
            activeAnimation = AnimationMode.ShuffleBob;
            animElapsed = 0f;
            animDuration = Mathf.Max(0.05f, duration);
            animStartScale = transform.localScale;
            onAnimComplete = onComplete;
        }

        public void PlayMatchPop(float duration = 0.22f, Action onComplete = null)
        {
            isHinted = false;
            isHammerCandidate = false;
            activeAnimation = AnimationMode.MatchPop;
            animElapsed = 0f;
            animDuration = Mathf.Max(0.05f, duration);
            animStartScale = transform.localScale;
            onAnimComplete = onComplete;
        }

        public void ResetForPool()
        {
            activeAnimation = AnimationMode.None;
            onAnimComplete = null;
            isHinted = false;
            isHammerCandidate = false;
            isInTray = false;
            isAccessible = true;
            InstanceId = -1;
            TypeId = -1;
            if (colorBlindBadge != null)
            {
                colorBlindBadge.gameObject.SetActive(false);
            }
            if (visualRoot != null)
            {
                visualRoot.localPosition = Vector3.zero;
                visualRoot.localScale = Vector3.one;
                visualRoot.localRotation = Quaternion.identity;
            }
            transform.localScale = Vector3.one;
            transform.rotation = Quaternion.identity;
        }

        private void UpdateActiveAnimation()
        {
            animElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(animElapsed / animDuration);

            switch (activeAnimation)
            {
                case AnimationMode.Move:
                {
                    float eased = 1f - Mathf.Pow(1f - t, 3f);
                    Vector3 pos = Vector3.Lerp(animStartPos, animTargetPos, eased);
                    pos.y += Mathf.Sin(t * Mathf.PI) * animArcHeight;
                    transform.position = pos;
                    transform.rotation = Quaternion.Slerp(animStartRot, animTargetRot, eased);
                    transform.localScale = Vector3.Lerp(animStartScale, animTargetScale, eased);
                    break;
                }
                case AnimationMode.MatchPop:
                {
                    float pop = t < 0.35f
                        ? Mathf.Lerp(1f, 1.24f, t / 0.35f)
                        : Mathf.Lerp(1.24f, 0f, (t - 0.35f) / 0.65f);
                    transform.localScale = animStartScale * pop;
                    break;
                }
                case AnimationMode.ShuffleBob:
                {
                    if (visualRoot != null)
                    {
                        float arch = Mathf.Sin(t * Mathf.PI);
                        visualRoot.localPosition = Vector3.up * (arch * 0.22f);
                        visualRoot.localRotation = Quaternion.Euler(0f, t * 360f, 0f);
                    }
                    break;
                }
            }

            if (t < 1f)
            {
                return;
            }

            AnimationMode completed = activeAnimation;
            activeAnimation = AnimationMode.None;

            if (completed == AnimationMode.Move)
            {
                transform.position = animTargetPos;
                transform.rotation = animTargetRot;
                transform.localScale = animTargetScale;
            }
            else if (completed == AnimationMode.ShuffleBob && visualRoot != null)
            {
                visualRoot.localPosition = Vector3.zero;
                visualRoot.localRotation = Quaternion.identity;
            }

            Action callback = onAnimComplete;
            onAnimComplete = null;
            callback?.Invoke();
        }

        private void UpdatePulseVisual()
        {
            if ((!isHinted && !isHammerCandidate) || visualRoot == null || activeAnimation != AnimationMode.None)
            {
                return;
            }

            pulseClock += Time.deltaTime * 5.2f;
            float wave = (Mathf.Sin(pulseClock) + 1f) * 0.5f;
            float scaleBoost = isHinted ? Mathf.Lerp(1f, 1.12f, wave) : Mathf.Lerp(1f, 1.07f, wave);
            float heightBoost = isHinted ? Mathf.Lerp(0f, 0.14f, wave) : Mathf.Lerp(0f, 0.06f, wave);

            visualRoot.localScale = Vector3.one * scaleBoost;
            visualRoot.localPosition = Vector3.up * heightBoost;
        }

        private void RefreshAppearance()
        {
            bool bright = isInTray || isAccessible;
            Color bodyTint = bright ? AccessibleBodyTint : CoveredBodyTint;
            Color accentTint = bright
                ? Color.Lerp(AccessibleFaceTint, baseAccentColor, 0.08f)
                : Color.Lerp(CoveredBodyTint, baseAccentColor, 0.14f);

            if (bodyRenderer != null)
            {
                bodyBlock ??= new MaterialPropertyBlock();
                bodyRenderer.GetPropertyBlock(bodyBlock);
                bodyBlock.SetColor(BaseColorId, bodyTint);
                bodyRenderer.SetPropertyBlock(bodyBlock);
            }

            if (accentRenderer != null)
            {
                accentBlock ??= new MaterialPropertyBlock();
                accentRenderer.GetPropertyBlock(accentBlock);
                accentBlock.SetColor(BaseColorId, accentTint);
                accentRenderer.SetPropertyBlock(accentBlock);
            }

            if (iconRenderer != null)
            {
                iconRenderer.color = bright ? Color.white : CoveredIconTint;
            }

            if (dropShadowRenderer != null)
            {
                dropShadowRenderer.enabled = !isInTray;
            }

            RefreshColorBlindBadge();
        }

        private void RefreshColorBlindBadge()
        {
            if (!colorFriendlyEnabled)
            {
                if (colorBlindBadge != null)
                {
                    colorBlindBadge.gameObject.SetActive(false);
                }
                return;
            }

            if (colorBlindBadge == null)
            {
                Transform host = visualRoot != null ? visualRoot : transform;
                var badgeGo = new GameObject("ColorFriendlyCode");
                badgeGo.transform.SetParent(host, false);
                badgeGo.transform.localPosition = new Vector3(-0.33f, 0.165f, 0.34f);
                badgeGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                badgeGo.transform.localScale = Vector3.one;

                colorBlindBadge = badgeGo.AddComponent<TextMeshPro>();
                colorBlindBadge.alignment = TextAlignmentOptions.TopLeft;
                colorBlindBadge.fontSize = 2.1f;
                colorBlindBadge.fontStyle = FontStyles.Bold;
                colorBlindBadge.rectTransform.sizeDelta = new Vector2(0.45f, 0.30f);
                colorBlindBadge.sortingOrder = 10;
            }

            int idx = Mathf.Clamp(TypeId, 0, ColorFriendlyCodes.Length - 1);
            colorBlindBadge.text = ColorFriendlyCodes[idx];
            bool bright = isInTray || isAccessible;
            colorBlindBadge.color = bright ? new Color(0.08f, 0.14f, 0.28f, 0.95f) : new Color(0.24f, 0.28f, 0.36f, 0.72f);
            colorBlindBadge.gameObject.SetActive(true);
        }
    }
}
