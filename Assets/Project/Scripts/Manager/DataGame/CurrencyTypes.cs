using System;

/// <summary>
/// 3 loại tiền tệ meta cốt lõi dùng chung ngoài Sảnh (HomeScene) và màn Thưởng Kết Thúc Màn (WinPopup).
/// Tách biệt hoàn toàn với EnergyCores (tài nguyên chiến đấu tạm thời trong 1 lần chạy MainScene).
/// </summary>
public enum CurrencyType
{
    Gold = 0,        // Vàng - nâng cấp nhân vật, trang phục, đổi vật phẩm
    Gem = 1,         // Ngọc / Kim cương - quay Gacha, mua Pet, mở Skill Stone
    EnergyStone = 2, // Đá Năng Lượng - dùng nâng cấp kỹ năng đá (09_DaKyNang) & quy đổi trong Shop
    Stamina = 2,     // Alias giữ tương thích save & API cũ
    GachaTicket = 3  // Vé Gacha - nhận từ gói nạp / sự kiện, chuẩn bị cho máy quay 04_Gacha
}

[Serializable]
public struct CurrencyRewardItem
{
    public CurrencyType type;
    public int amount;

    public CurrencyRewardItem(CurrencyType currencyType, int rewardAmount)
    {
        type = currencyType;
        amount = rewardAmount;
    }
}

[Serializable]
public struct LevelRewardBundle
{
    public int levelNumber;
    public StepDifficulty difficulty;
    public bool isFirstClear;
    public int gold;
    public int gem;
    public int stamina; // Lưu trữ Đá Năng Lượng (giữ tên trường để tương thích JSON save)

    public int EnergyStone => stamina;

    public bool HasAnyReward => gold > 0 || gem > 0 || stamina > 0;

    public int GetAmount(CurrencyType type)
    {
        return type switch
        {
            CurrencyType.Gold => gold,
            CurrencyType.Gem => gem,
            CurrencyType.EnergyStone => stamina,
            _ => 0
        };
    }

    public CurrencyRewardItem[] ToItems(bool includeZero = false)
    {
        int count = 0;
        if (includeZero || gold > 0) count++;
        if (includeZero || gem > 0) count++;
        if (includeZero || stamina > 0) count++;

        CurrencyRewardItem[] items = new CurrencyRewardItem[count];
        int idx = 0;
        if (includeZero || gold > 0) items[idx++] = new CurrencyRewardItem(CurrencyType.Gold, gold);
        if (includeZero || gem > 0) items[idx++] = new CurrencyRewardItem(CurrencyType.Gem, gem);
        if (includeZero || stamina > 0) items[idx++] = new CurrencyRewardItem(CurrencyType.EnergyStone, stamina);
        return items;
    }
}
