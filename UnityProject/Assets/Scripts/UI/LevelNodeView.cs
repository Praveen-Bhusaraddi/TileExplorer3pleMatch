using System;
using TileExplorer.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TileExplorer.UI
{
    /// <summary>
    /// Individual level node button displayed inside LevelMap.
    /// </summary>
    public sealed class LevelNodeView : MonoBehaviour
    {
        private static readonly Color UnlockedBg = new Color(0.18f, 0.45f, 0.72f, 1f);
        private static readonly Color CurrentBg = new Color(0.20f, 0.68f, 0.46f, 1f);
        private static readonly Color CompletedBg = new Color(0.16f, 0.34f, 0.56f, 1f);
        private static readonly Color LockedBg = new Color(0.16f, 0.20f, 0.27f, 0.85f);

        [SerializeField] private Button button;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private TMP_Text numberLabel;
        [SerializeField] private TMP_Text starsLabel;

        private int assignedLevelNumber;
        private Action<int> clickedCallback;

        private void Awake()
        {
            if (button != null)
            {
                button.onClick.AddListener(HandleClicked);
            }
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
            }
        }

        public void Bind(int levelNumber, bool isUnlocked, bool isCurrent, int starsEarned, Action<int> onClicked)
        {
            assignedLevelNumber = levelNumber;
            clickedCallback = onClicked;

            if (numberLabel != null)
            {
                numberLabel.text = levelNumber.ToString();
                numberLabel.color = isUnlocked ? Color.white : new Color(0.55f, 0.62f, 0.70f, 0.9f);
            }

            if (starsLabel != null)
            {
                if (!isUnlocked)
                {
                    starsLabel.text = "LOCKED";
                    starsLabel.color = new Color(0.50f, 0.56f, 0.64f, 0.85f);
                }
                else if (starsEarned > 0)
                {
                    int clamped = Mathf.Clamp(starsEarned, 1, 3);
                    starsLabel.text = $"{clamped}/3 STARS";
                    starsLabel.color = new Color(0.98f, 0.80f, 0.22f, 1f);
                }
                else
                {
                    starsLabel.text = isCurrent ? "NEXT" : "PLAY";
                    starsLabel.color = new Color(0.86f, 0.95f, 1f, 0.95f);
                }
            }

            if (backgroundImage != null)
            {
                if (!isUnlocked)
                {
                    backgroundImage.color = LockedBg;
                }
                else if (isCurrent)
                {
                    backgroundImage.color = CurrentBg;
                }
                else if (starsEarned > 0)
                {
                    backgroundImage.color = CompletedBg;
                }
                else
                {
                    backgroundImage.color = UnlockedBg;
                }
            }

            if (button != null)
            {
                button.interactable = isUnlocked;
            }
        }

        private void HandleClicked()
        {
            clickedCallback?.Invoke(assignedLevelNumber);
        }
    }
}
