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
        int GetBoosterCount(BoosterType boosterType);
        bool TrySpendForBooster(BoosterType boosterType, out string idempotencyKey);
        bool TryBuyBoosterRefill(BoosterType boosterType, out string idempotencyKey);
        bool TryConsumeOrBuyBooster(BoosterType boosterType, out bool spentCoins, out int coinCost);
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

        public int GetBoosterCount(BoosterType boosterType)
        {
            return boosterType switch
            {
                BoosterType.Hint => saveService.Hints,
                BoosterType.Undo => saveService.Undos,
                BoosterType.Shuffle => saveService.Shuffles,
                BoosterType.Hammer => saveService.Hammers,
                _ => 0
            };
        }

        public bool TryConsumeOrBuyBooster(BoosterType boosterType, out bool spentCoins, out int coinCost)
        {
            spentCoins = false;
            coinCost = 0;

            bool consumedInventory = boosterType switch
            {
                BoosterType.Hint => saveService.TryConsumeHint(),
                BoosterType.Undo => saveService.TryConsumeUndo(),
                BoosterType.Shuffle => saveService.TryConsumeShuffle(),
                BoosterType.Hammer => saveService.TryConsumeHammer(),
                _ => false
            };

            if (consumedInventory)
            {
                return true;
            }

            int price = GetBoosterPrice(boosterType);
            if (!saveService.TrySpendCoinsLocally(price, $"booster_use_{boosterType.ToString().ToLowerInvariant()}", out _))
            {
                return false;
            }

            spentCoins = true;
            coinCost = price;
            return true;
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
