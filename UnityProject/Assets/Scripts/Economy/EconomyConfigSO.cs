using TileExplorer.Boosters;
using UnityEngine;

namespace TileExplorer.Economy
{
    /// <summary>
    /// Configurable client display values for economy prices and rewards matching Section 9 defaults.
    /// Authoritative mutations remain enforced server-side in Supabase Edge Functions.
    /// </summary>
    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "TileExplorer/Economy/Economy Config")]
    public sealed class EconomyConfigSO : ScriptableObject
    {
        [Header("Rewards")]
        [SerializeField, Min(0)] private int levelCompleteBaseCoins = 30;
        [SerializeField, Min(0)] private int threeStarBonusCoins = 20;
        [SerializeField, Min(0)] private int dailyLoginCoins = 50;
        [SerializeField, Min(0)] private int firstDailyVictoryCoins = 25;

        [Header("Booster Prices")]
        [SerializeField, Min(1)] private int hintCost = 50;
        [SerializeField, Min(1)] private int undoCost = 75;
        [SerializeField, Min(1)] private int shuffleCost = 100;
        [SerializeField, Min(1)] private int hammerCost = 125;

        public int LevelCompleteBaseCoins => levelCompleteBaseCoins;
        public int ThreeStarBonusCoins => threeStarBonusCoins;
        public int DailyLoginCoins => dailyLoginCoins;
        public int FirstDailyVictoryCoins => firstDailyVictoryCoins;

        public int GetBoosterCost(BoosterType boosterType)
        {
            return boosterType switch
            {
                BoosterType.Hint => hintCost,
                BoosterType.Undo => undoCost,
                BoosterType.Shuffle => shuffleCost,
                BoosterType.Hammer => hammerCost,
                _ => 50
            };
        }
    }
}
