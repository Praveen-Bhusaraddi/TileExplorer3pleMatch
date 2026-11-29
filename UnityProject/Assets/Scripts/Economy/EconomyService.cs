using System;
using TileExplorer.Boosters;
using TileExplorer.Persistence;

namespace TileExplorer.Economy
{
    public interface IEconomyService
    {
        int Coins { get; }
        bool CanAfford(int amount);
        int GetBoosterPrice(BoosterType boosterType);
        bool TrySpendForBooster(BoosterType boosterType, out string idempotencyKey);
        bool TryBuyBoosterRefill(BoosterType boosterType, out string idempotencyKey);
    }

    /// <summary>
    /// Coordinates local coin balance validation and queued idempotent spend operations.
    /// </summary>
    public sealed class EconomyService : IEconomyService
    {
        private readonly ILocalSaveService saveService;
        private readonly EconomyConfigSO config;

        public int Coins => saveService.Coins;

        public EconomyService(ILocalSaveService localSave, EconomyConfigSO economyConfig = null)
        {
            saveService = localSave ?? throw new ArgumentNullException(nameof(localSave));
            config = economyConfig;
        }

        public bool CanAfford(int amount)
        {
            return amount > 0 && saveService.Coins >= amount;
        }

        public int GetBoosterPrice(BoosterType boosterType)
        {
            if (config != null)
            {
                return config.GetBoosterCost(boosterType);
            }

            return boosterType switch
            {
                BoosterType.Hint => 50,
                BoosterType.Undo => 75,
                BoosterType.Shuffle => 100,
                BoosterType.Hammer => 125,
                _ => 50
            };
        }

        public bool TrySpendForBooster(BoosterType boosterType, out string idempotencyKey)
        {
            int price = GetBoosterPrice(boosterType);
            return saveService.TrySpendCoinsLocally(price, $"booster_{boosterType.ToString().ToLowerInvariant()}", out idempotencyKey);
        }

        public bool TryBuyBoosterRefill(BoosterType boosterType, out string idempotencyKey)
        {
            if (!TrySpendForBooster(boosterType, out idempotencyKey))
            {
                return false;
            }

            switch (boosterType)
            {
                case BoosterType.Hint: saveService.ApplyInventoryDelta(0, 1, 0, 0, 0); break;
                case BoosterType.Undo: saveService.ApplyInventoryDelta(0, 0, 1, 0, 0); break;
                case BoosterType.Shuffle: saveService.ApplyInventoryDelta(0, 0, 0, 1, 0); break;
                case BoosterType.Hammer: saveService.ApplyInventoryDelta(0, 0, 0, 0, 1); break;
            }

            return true;
        }
    }
}
