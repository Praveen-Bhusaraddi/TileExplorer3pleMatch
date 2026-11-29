using UnityEngine;
using UnityEngine.UI;

namespace TileExplorer.Gameplay
{
    /// <summary>
    /// Switches the scenic chapter vista behind the 3D tile board based on the active level chapter.
    /// </summary>
    public sealed class GameplayBackdropController : MonoBehaviour
    {
        [SerializeField] private Image backdropImage;
        [SerializeField] private Sprite[] chapterBackdrops;

        /// <summary>
        /// Applies the illustrated destination vista matching the level's chapter (Beginner, Explorer, Adventurer).
        /// </summary>
        public void ApplyChapterForLevel(int levelNumber)
        {
            if (backdropImage == null || chapterBackdrops == null || chapterBackdrops.Length == 0)
            {
                return;
            }

            int index = levelNumber <= 10 ? 0 : (levelNumber <= 20 ? 1 : 2);
            index = Mathf.Clamp(index, 0, chapterBackdrops.Length - 1);
            if (chapterBackdrops[index] != null)
            {
                backdropImage.sprite = chapterBackdrops[index];
            }
        }
    }
}
