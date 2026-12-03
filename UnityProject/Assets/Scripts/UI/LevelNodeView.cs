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
        private static readonly Color UnlockedBg = new Color(0.20f, 0.56f, 0.90f, 1f);
        private static readonly Color CurrentBg = new Color(0.18f, 0.78f, 0.44f, 1f);
        private static readonly Color CompletedBg = new Color(0.16f, 0.42f, 0.72f, 1f);
        private static readonly Color LockedBg = new Color(0.24f, 0.34f, 0.48f, 0.90f);

        [SerializeField] private Button button;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private TMP_Text numberLabel;
        [SerializeField] private TMP_Text starsLabel;

        [Header("Milestone 6 Optional Icons")]
        [SerializeField] private Image lockIconImage;
        [SerializeField] private Image[] starIcons;
        [SerializeField] private Sprite goldStarSprite;
        [SerializeField] private Sprite dimStarSprite;
        [SerializeField] private GameObject hardBadgeRoot;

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
                starsLabel.gameObject.SetActive(starIcons == null || starIcons.Length == 0 || isUnlocked);
                if (!isUnlocked)
                {
                    starsLabel.text = "LOCKED";
                    starsLabel.color = new Color(0.68f, 0.76f, 0.86f, 0.9f);
                }
                else if (starsEarned > 0)
                {
                    int clamped = Mathf.Clamp(starsEarned, 1, 3);
                    starsLabel.text = starIcons != null && starIcons.Length > 0 ? string.Empty : $"{clamped}/3 STARS";
                    starsLabel.color = new Color(0.98f, 0.80f, 0.22f, 1f);
                }
                else
                {
                    starsLabel.text = isCurrent ? "NEXT" : "PLAY";
                    starsLabel.color = new Color(0.92f, 0.98f, 1f, 0.98f);
                }
            }

            if (lockIconImage != null)
            {
                lockIconImage.gameObject.SetActive(!isUnlocked);
            }

            if (hardBadgeRoot != null)
            {
                hardBadgeRoot.SetActive(isUnlocked && CuratedLevelPackBuilder.IsHardLevel(levelNumber));
            }

            if (starIcons != null && starIcons.Length > 0)
            {
                bool showStarsRow = isUnlocked && starsEarned > 0;
                int earned = Mathf.Clamp(starsEarned, 0, starIcons.Length);
                for (int i = 0; i < starIcons.Length; i++)
                {
                    Image starImg = starIcons[i];
                    if (starImg == null) continue;
                    starImg.gameObject.SetActive(showStarsRow);
                    if (showStarsRow)
                    {
                        starImg.sprite = i < earned && goldStarSprite != null
                            ? goldStarSprite
                            : (dimStarSprite != null ? dimStarSprite : starImg.sprite);
                        starImg.color = i < earned ? Color.white : new Color(0.55f, 0.62f, 0.74f, 0.7f);
                    }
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
