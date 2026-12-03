using System;
using UnityEngine;

/// <summary>
/// Tính toán gói phần thưởng khi hoàn thành một Level theo công thức chuẩn GDD
/// (có hỗ trợ override trực tiếp trên LevelDataSO nếu từng màn có bảng thưởng riêng).
/// </summary>
public static class LevelRewardCalculator
{
    public const int DefaultStageStaminaCost = 5;

    public static float GetDifficultyMultiplier(StepDifficulty difficulty)
    {
        return difficulty switch
        {
            StepDifficulty.Easy => 1.0f,
            StepDifficulty.Normal => 1.25f,
            StepDifficulty.Hard => 1.5f,
            StepDifficulty.VeryHard => 1.8f,
            _ => 1.0f
        };
    }

    /// <summary>
    /// Xác định độ khó đại diện của Level (ưu tiên Boss Wave cuối hoặc độ khó cao nhất trong Combat Waves).
    /// </summary>
    public static StepDifficulty ResolveLevelDifficulty(LevelDataSO levelSO)
    {
        if (levelSO == null || levelSO.GetData() == null)
        {
            return StepDifficulty.Easy;
        }

        var steps = levelSO.GetData().GetListStepData();
        if (steps == null || steps.Count == 0)
        {
            return StepDifficulty.Easy;
        }

        StepDifficulty highestCombatDiff = StepDifficulty.Easy;
        bool foundCombat = false;

        for (int i = 0; i < steps.Count; i++)
        {
            StepData s = steps[i];
            if (s == null || s.GetWaveType() == WaveType.Discovery) continue;

            foundCombat = true;
            if ((int)s.GetStepDifficulty() > (int)highestCombatDiff)
            {
                highestCombatDiff = s.GetStepDifficulty();
            }
        }

        if (!foundCombat)
        {
            return steps[steps.Count - 1].GetStepDifficulty();
        }

        return highestCombatDiff;
    }

    /// <summary>
    /// Tính phần thưởng 3 loại tiền tệ (Gold, Gem, Stamina) khi chiến thắng một Level.
    /// </summary>
    public static LevelRewardBundle Calculate(int levelNumber, LevelDataSO levelSO, bool isFirstClear)
    {
        int normalizedLevel = Mathf.Max(1, levelNumber);
        StepDifficulty difficulty = ResolveLevelDifficulty(levelSO);

        // Nếu LevelDataSO có cấu hình thưởng riêng trong Inspector thì ưu tiên dùng trực tiếp
        if (levelSO != null && levelSO.GetData() != null)
        {
            LevelRewardOverride custom = levelSO.GetData().GetRewardOverride();
            if (custom.HasAnyOverride(isFirstClear))
            {
                return new LevelRewardBundle
                {
                    levelNumber = normalizedLevel,
                    difficulty = difficulty,
                    isFirstClear = isFirstClear,
                    gold = Mathf.Max(0, isFirstClear ? custom.firstClearGold : custom.repeatGold),
                    gem = Mathf.Max(0, isFirstClear ? custom.firstClearGem : custom.repeatGem),
                    stamina = Mathf.Max(0, isFirstClear ? custom.firstClearStamina : custom.repeatStamina)
                };
            }
        }

        float diffMul = GetDifficultyMultiplier(difficulty);

        // 1. Vàng (Gold): Repeat làm nền, First Clear nhận 1.5x
        int repeatGold = Mathf.RoundToInt((500f + (normalizedLevel - 1) * 150f) * diffMul);
        int gold = isFirstClear ? Mathf.RoundToInt(repeatGold * 1.5f) : repeatGold;

        // 2. Ngọc / Kim cương (Gem): Thưởng cao khi qua lần đầu, giảm nhẹ khi farm lại
        int gem = isFirstClear
            ? Mathf.RoundToInt((50f + (normalizedLevel - 1) * 10f) * diffMul)
            : Mathf.Max(5, Mathf.RoundToInt((10f + (normalizedLevel - 1) * 2f) * diffMul));

        // 3. Đá Năng Lượng (Energy Stone): Thưởng cho nâng cấp kỹ năng Đá & quy đổi Shop
        // (Không còn cơ chế trừ thể lực khi xuất phát, slot 3 WinPopup dùng để thưởng Đá Năng Lượng)
        int stamina = isFirstClear
            ? Mathf.Max(DefaultStageStaminaCost, Mathf.RoundToInt((DefaultStageStaminaCost + (normalizedLevel - 1) * 2f) * (normalizedLevel == 1 ? 1f : diffMul)))
            : Mathf.Max(1, Mathf.RoundToInt((1f + (normalizedLevel - 1) * 0.5f) * diffMul));

        return new LevelRewardBundle
        {
            levelNumber = normalizedLevel,
            difficulty = difficulty,
            isFirstClear = isFirstClear,
            gold = gold,
            gem = gem,
            stamina = stamina
        };
    }
}
