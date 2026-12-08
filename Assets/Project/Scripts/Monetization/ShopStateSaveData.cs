using System;
using System.Collections.Generic;

[Serializable]
public class ShopStateSaveData
{
    public const int DailyGiftSlotCount = 3;

    public List<string> purchasedNonConsumables = new List<string>();
    public bool hasUnlockedCarrotSword = false;
    public long newbieBundleExpireUnix = 0;
    public List<int> dailyGiftClaimedUtcDays = new List<int> { -1, -1, -1 };

    public void EnsureValidCollections()
    {
        if (purchasedNonConsumables == null)
        {
            purchasedNonConsumables = new List<string>();
        }
        if (dailyGiftClaimedUtcDays == null)
        {
            dailyGiftClaimedUtcDays = new List<int>();
        }
        while (dailyGiftClaimedUtcDays.Count < DailyGiftSlotCount)
        {
            dailyGiftClaimedUtcDays.Add(-1);
        }
    }

    public bool IsNonConsumablePurchased(string productId)
    {
        if (string.IsNullOrEmpty(productId)) return false;
        EnsureValidCollections();
        return purchasedNonConsumables.Contains(productId);
    }

    public bool MarkNonConsumablePurchased(string productId)
    {
        if (string.IsNullOrEmpty(productId)) return false;
        EnsureValidCollections();
        if (purchasedNonConsumables.Contains(productId)) return false;
        purchasedNonConsumables.Add(productId);
        return true;
    }

    public bool CanClaimDailyGift(int slotIndex, int currentUtcDay)
    {
        if (slotIndex < 0 || slotIndex >= DailyGiftSlotCount) return false;
        EnsureValidCollections();
        return dailyGiftClaimedUtcDays[slotIndex] != currentUtcDay;
    }

    public void MarkDailyGiftClaimed(int slotIndex, int currentUtcDay)
    {
        if (slotIndex < 0 || slotIndex >= DailyGiftSlotCount) return;
        EnsureValidCollections();
        dailyGiftClaimedUtcDays[slotIndex] = currentUtcDay;
    }

    public long EnsureNewbieBundleExpireUnix(long nowUnix, int durationSeconds)
    {
        if (newbieBundleExpireUnix <= 0)
        {
            newbieBundleExpireUnix = nowUnix + Math.Max(3600, durationSeconds);
        }
        return newbieBundleExpireUnix;
    }

    public long GetNewbieBundleRemainingSeconds(long nowUnix)
    {
        if (newbieBundleExpireUnix <= 0) return 0;
        return Math.Max(0L, newbieBundleExpireUnix - nowUnix);
    }
}
