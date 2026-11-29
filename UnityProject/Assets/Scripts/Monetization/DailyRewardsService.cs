using System;
using System.Collections.Generic;
using TileExplorer.Persistence;

namespace TileExplorer.Monetization
{
    public readonly struct DailyRewardDefinition
    {
        public int Day { get; }
        public int Coins { get; }
        public int Hints { get; }
        public int Shuffles { get; }
        public int Hammers { get; }
        public string Label { get; }

        public DailyRewardDefinition(int day, int coins, int hints, int shuffles, int hammers, string label)
        {
            Day = day;
            Coins = coins;
            Hints = hints;
            Shuffles = shuffles;
            Hammers = hammers;
            Label = label;
        }
    }

    public readonly struct DailyRewardClaimResult
    {
        public bool Claimed { get; }
        public bool AlreadyClaimedToday { get; }
        public DailyRewardDefinition Reward { get; }
        public string IdempotencyKey { get; }
        public string Message { get; }

        public DailyRewardClaimResult(
            bool claimed,
            bool alreadyClaimedToday,
            DailyRewardDefinition reward,
            string idempotencyKey,
            string message)
        {
            Claimed = claimed;
            AlreadyClaimedToday = alreadyClaimedToday;
            Reward = reward;
            IdempotencyKey = idempotencyKey ?? string.Empty;
            Message = message ?? string.Empty;
        }
    }

    public interface IDailyRewardsService
    {
        IReadOnlyList<DailyRewardDefinition> Schedule { get; }
        int NextRewardDay { get; }
        bool CanClaimToday(DateTime utcNow);
        DailyRewardClaimResult ClaimToday(DateTime? utcNowOverride = null);
    }

    /// <summary>
    /// 7-day daily reward calendar matching Section 9 specification and synchronized
    /// server-side via claim-daily-reward Edge Function.
    /// </summary>
    public sealed class DailyRewardsService : IDailyRewardsService
    {
        private static readonly DailyRewardDefinition[] DefaultSchedule =
        {
            new DailyRewardDefinition(1, 50, 0, 0, 0, "50 Coins"),
            new DailyRewardDefinition(2, 0, 1, 0, 0, "1 Hint"),
            new DailyRewardDefinition(3, 75, 0, 0, 0, "75 Coins"),
            new DailyRewardDefinition(4, 0, 0, 1, 0, "1 Shuffle"),
            new DailyRewardDefinition(5, 100, 0, 0, 0, "100 Coins"),
            new DailyRewardDefinition(6, 0, 0, 0, 1, "1 Hammer"),
            new DailyRewardDefinition(7, 250, 0, 0, 0, "250 Coins Chest")
        };

        private readonly ILocalSaveService saveService;

        public IReadOnlyList<DailyRewardDefinition> Schedule => DefaultSchedule;
        public int NextRewardDay => saveService.GetNextDailyRewardDay();

        public DailyRewardsService(ILocalSaveService localSaveService)
        {
            saveService = localSaveService ?? throw new ArgumentNullException(nameof(localSaveService));
        }

        public bool CanClaimToday(DateTime utcNow)
        {
            return saveService.CanClaimDailyReward(utcNow);
        }

        public DailyRewardClaimResult ClaimToday(DateTime? utcNowOverride = null)
        {
            DateTime now = utcNowOverride ?? DateTime.UtcNow;
            if (!saveService.CanClaimDailyReward(now))
            {
                int currentDay = Math.Clamp(saveService.DailyRewardStreakDay, 1, 7);
                return new DailyRewardClaimResult(
                    false,
                    true,
                    DefaultSchedule[currentDay - 1],
                    string.Empty,
                    "Today's daily reward has already been claimed. Come back tomorrow (UTC)!");
            }

            int day = saveService.GetNextDailyRewardDay();
            DailyRewardDefinition reward = DefaultSchedule[Math.Clamp(day, 1, 7) - 1];

            bool claimed = saveService.TryClaimDailyRewardOffline(
                now,
                reward.Coins,
                reward.Hints,
                reward.Shuffles,
                reward.Hammers,
                out int claimedDay,
                out string idempotencyKey);

            if (!claimed)
            {
                return new DailyRewardClaimResult(
                    false,
                    true,
                    reward,
                    string.Empty,
                    "Daily reward already claimed today.");
            }

            DailyRewardDefinition actualReward = DefaultSchedule[Math.Clamp(claimedDay, 1, 7) - 1];
            return new DailyRewardClaimResult(
                true,
                false,
                actualReward,
                idempotencyKey,
                $"Claimed Day {claimedDay}: {actualReward.Label}!");
        }
    }
}
