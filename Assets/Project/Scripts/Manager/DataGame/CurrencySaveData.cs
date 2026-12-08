using System;
using System.Collections.Generic;

[Serializable]
public class CurrencySaveData
{
    public int gold = 500;
    public int gem = 100;
    public int stamina = 30;
    public int maxStamina = 30;
    public int gachaTickets = 0;
    public long lastStaminaRegenUnix = 0;
    public int highestClearedLevel = 0;
    public List<int> clearedLevels = new List<int>();

    public bool IsLevelCleared(int levelNumber)
    {
        if (levelNumber <= 0) return false;
        if (clearedLevels != null && clearedLevels.Contains(levelNumber)) return true;
        return levelNumber <= highestClearedLevel;
    }

    public bool MarkLevelCleared(int levelNumber)
    {
        if (levelNumber <= 0) return false;

        bool wasFirstClear = !IsLevelCleared(levelNumber);
        if (clearedLevels == null)
        {
            clearedLevels = new List<int>();
        }
        if (!clearedLevels.Contains(levelNumber))
        {
            clearedLevels.Add(levelNumber);
        }
        if (levelNumber > highestClearedLevel)
        {
            highestClearedLevel = levelNumber;
        }
        return wasFirstClear;
    }
}
