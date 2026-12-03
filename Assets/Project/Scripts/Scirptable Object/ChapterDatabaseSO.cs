using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Định nghĩa dữ liệu một Hồi (Chapter / Vùng đất lớn), chứa tối thiểu 10 Level.
/// Tất cả các Level trong cùng một Hồi dùng chung bối cảnh / background;
/// khi bước sang Hồi mới sẽ chuyển sang background của Hồi mới.
/// </summary>
[Serializable]
public class ChapterDefinition
{
    [Min(1)] public int chapterIndex = 1;
    public string chapterTitle = "Ngoại Ô Tân Thủ";

    [Header("Level Range (Mỗi Hồi tối thiểu 10 Level)")]
    [Min(1)] public int startLevel = 1;
    [Min(1)] public int endLevel = 10;

    [Header("Visuals & Audio")]
    public Sprite homeBackground;
    public Sprite combatBackground;
    public Sprite leftPlaqueIcon;
    public Sprite rightPlaqueIcon;
    public AudioClip homeBgmOverride;
    public AudioClip combatBgmOverride;

    public int LevelCount => Mathf.Max(1, endLevel - startLevel + 1);

    public bool ContainsLevel(int levelNumber)
    {
        return levelNumber >= startLevel && levelNumber <= Mathf.Max(startLevel, endLevel);
    }

    public string GetFormattedHeaderTitle()
    {
        string cleanTitle = string.IsNullOrEmpty(chapterTitle) ? "Vùng Đất Mới" : chapterTitle.Trim();
        return $"Hồi {Mathf.Max(1, chapterIndex)}: {cleanTitle}";
    }
}

public struct ResolvedChapterInfo
{
    public int chapterIndex;
    public string chapterTitle;
    public string formattedTitle;
    public int levelNumber;
    public int stageInChapter;
    public int totalStagesInChapter;
    public Sprite homeBackground;
    public Sprite combatBackground;
    public Sprite leftPlaqueIcon;
    public Sprite rightPlaqueIcon;
    public AudioClip homeBgmOverride;
    public AudioClip combatBgmOverride;
    public bool isFallback;

    public string FormattedStageText => $"Ải {stageInChapter}/{totalStagesInChapter}";
}

[CreateAssetMenu(fileName = "ChapterDatabase", menuName = "ScriptableObjects/ChapterDatabaseSO")]
public class ChapterDatabaseSO : ScriptableObject
{
    [Header("Default Fallback Config (>= 10 levels / hồi)")]
    [Min(10)]
    [SerializeField] private int fallbackLevelsPerChapter = 10;
    [SerializeField] private string fallbackChapterPrefix = "Vùng Đất Bí Ẩn";
    [SerializeField] private Sprite defaultHomeBackground;
    [SerializeField] private Sprite defaultCombatBackground;

    [Header("Configured Chapters")]
    [SerializeField] private List<ChapterDefinition> chapters = new List<ChapterDefinition>();

    public IReadOnlyList<ChapterDefinition> Chapters => chapters;
    public int FallbackLevelsPerChapter => Mathf.Max(10, fallbackLevelsPerChapter);

    private void OnValidate()
    {
        fallbackLevelsPerChapter = Mathf.Max(10, fallbackLevelsPerChapter);
        if (chapters == null) return;

        for (int i = 0; i < chapters.Count; i++)
        {
            ChapterDefinition ch = chapters[i];
            if (ch == null) continue;
            ch.chapterIndex = Mathf.Max(1, ch.chapterIndex);
            ch.startLevel = Mathf.Max(1, ch.startLevel);
            if (ch.endLevel < ch.startLevel + 9)
            {
                ch.endLevel = ch.startLevel + 9;
            }
        }
    }

    public void ConfigureChapters(List<ChapterDefinition> definitions, Sprite fallbackHome = null, Sprite fallbackCombat = null)
    {
        chapters = definitions ?? new List<ChapterDefinition>();
        if (fallbackHome != null) defaultHomeBackground = fallbackHome;
        if (fallbackCombat != null) defaultCombatBackground = fallbackCombat;
        OnValidate();
    }

    public ResolvedChapterInfo ResolveForLevel(int levelNumber)
    {
        int normalizedLevel = Mathf.Max(1, levelNumber);

        ChapterDefinition lastDefined = null;
        if (chapters != null)
        {
            for (int i = 0; i < chapters.Count; i++)
            {
                ChapterDefinition ch = chapters[i];
                if (ch == null) continue;
                lastDefined = ch;
                if (ch.ContainsLevel(normalizedLevel))
                {
                    int total = Mathf.Max(1, ch.endLevel - ch.startLevel + 1);
                    int stageIdx = Mathf.Clamp(normalizedLevel - ch.startLevel + 1, 1, total);
                    return new ResolvedChapterInfo
                    {
                        chapterIndex = ch.chapterIndex,
                        chapterTitle = ch.chapterTitle,
                        formattedTitle = ch.GetFormattedHeaderTitle(),
                        levelNumber = normalizedLevel,
                        stageInChapter = stageIdx,
                        totalStagesInChapter = total,
                        homeBackground = ch.homeBackground != null ? ch.homeBackground : defaultHomeBackground,
                        combatBackground = ch.combatBackground != null ? ch.combatBackground : defaultCombatBackground,
                        leftPlaqueIcon = ch.leftPlaqueIcon,
                        rightPlaqueIcon = ch.rightPlaqueIcon,
                        homeBgmOverride = ch.homeBgmOverride,
                        combatBgmOverride = ch.combatBgmOverride,
                        isFallback = false
                    };
                }
            }
        }

        // Fallback an toàn: chia cụm tối thiểu 10 level mỗi Hồi
        int perChapter = Mathf.Max(10, fallbackLevelsPerChapter);
        int baseOffset = 0;
        int chapterStartNum = 1;
        if (lastDefined != null && normalizedLevel > lastDefined.endLevel)
        {
            baseOffset = normalizedLevel - lastDefined.endLevel - 1;
            int extraChapterOffset = baseOffset / perChapter;
            int chapIdx = lastDefined.chapterIndex + 1 + extraChapterOffset;
            int stageInChap = (baseOffset % perChapter) + 1;
            return BuildFallbackInfo(normalizedLevel, chapIdx, stageInChap, perChapter, lastDefined);
        }

        chapterStartNum = ((normalizedLevel - 1) / perChapter) + 1;
        int stageFallback = ((normalizedLevel - 1) % perChapter) + 1;
        return BuildFallbackInfo(normalizedLevel, chapterStartNum, stageFallback, perChapter, lastDefined);
    }

    private ResolvedChapterInfo BuildFallbackInfo(
        int normalizedLevel,
        int chapterIndex,
        int stageInChapter,
        int perChapter,
        ChapterDefinition nearest)
    {
        string prefix = string.IsNullOrEmpty(fallbackChapterPrefix) ? "Vùng Đất Bí Ẩn" : fallbackChapterPrefix.Trim();
        string title = $"{prefix} {chapterIndex}";
        Sprite homeBg = defaultHomeBackground != null ? defaultHomeBackground : nearest?.homeBackground;
        Sprite combatBg = defaultCombatBackground != null ? defaultCombatBackground : nearest?.combatBackground;

        return new ResolvedChapterInfo
        {
            chapterIndex = chapterIndex,
            chapterTitle = title,
            formattedTitle = $"Hồi {chapterIndex}: {title}",
            levelNumber = normalizedLevel,
            stageInChapter = stageInChapter,
            totalStagesInChapter = perChapter,
            homeBackground = homeBg,
            combatBackground = combatBg,
            leftPlaqueIcon = nearest?.leftPlaqueIcon,
            rightPlaqueIcon = nearest?.rightPlaqueIcon,
            homeBgmOverride = nearest?.homeBgmOverride,
            combatBgmOverride = nearest?.combatBgmOverride,
            isFallback = true
        };
    }
}
