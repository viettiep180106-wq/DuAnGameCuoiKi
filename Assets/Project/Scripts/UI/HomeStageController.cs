using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Điều phối hiển thị Hồi, số Ải, Background động và level xuất phát trên HomeBG.
/// Không tạo UI hay chỉnh anchor/size bằng code; mọi thành phần UI gắn qua Inspector.
/// </summary>
public class HomeStageController : MonoBehaviour
{
    public const string LastSeenChapterKey = "CAPY_LAST_SEEN_CHAPTER";

    [Header("Data & Transition References")]
    [SerializeField] private ChapterDatabaseSO chapterDatabase;
    [SerializeField] private SceneTransitionButton playTransitionButton;

    [Header("Home UI References")]
    [SerializeField] private TMP_Text chapterTitleText;
    [SerializeField] private TMP_Text stageProgressText;
    [SerializeField] private Image primaryBackgroundImage;
    [SerializeField] private Image crossfadeOverlayImage;
    [SerializeField] private Image leftPlaqueIcon;
    [SerializeField] private Image rightPlaqueIcon;
    [SerializeField] private RectTransform titleBannerTransform;

    [Header("Transition Effects")]
    [SerializeField] private float backgroundCrossfadeDuration = 0.55f;

    private Tween _crossfadeTween;
    private Tween _titlePunchTween;
    private int _currentPlayableLevel = 1;
    private ResolvedChapterInfo _currentChapterInfo;

    public int CurrentPlayableLevel => _currentPlayableLevel;
    public ResolvedChapterInfo CurrentChapterInfo => _currentChapterInfo;

    private void Awake()
    {
        AutoResolveReferences();
    }

    private void OnEnable()
    {
        AutoResolveReferences();

        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCurrenciesSynced += RefreshStageDisplay;
        }

        RefreshStageDisplay();
    }

    private void OnDisable()
    {
        if (CurrencyManager.HasInstance)
        {
            CurrencyManager.Instance.OnCurrenciesSynced -= RefreshStageDisplay;
        }
        KillTweens();
    }

    private void OnDestroy()
    {
        KillTweens();
    }

    private void AutoResolveReferences()
    {
        if (chapterDatabase == null && GameDataManager.HasInstance)
        {
            chapterDatabase = GameDataManager.Instance.ChapterDatabase;
        }
        if (chapterDatabase == null)
        {
            chapterDatabase = Resources.Load<ChapterDatabaseSO>("Database/ChapterDatabase");
        }
        if (primaryBackgroundImage == null)
        {
            primaryBackgroundImage = GetComponent<Image>();
        }
        if (crossfadeOverlayImage == null)
        {
            crossfadeOverlayImage = transform.Find("CrossfadeBg")?.GetComponent<Image>();
        }

        Transform storyRoot = transform.Find("TrangChu/TienTrinhCotTruyen");
        if (storyRoot != null)
        {
            if (playTransitionButton == null)
            {
                playTransitionButton = storyRoot.Find("XuatPhat")?.GetComponent<SceneTransitionButton>();
            }
            if (titleBannerTransform == null)
            {
                titleBannerTransform = storyRoot.Find("TieuDe") as RectTransform;
            }
            if (chapterTitleText == null)
            {
                chapterTitleText = storyRoot.Find("TieuDe/TenChuong")?.GetComponent<TMP_Text>();
            }
            if (leftPlaqueIcon == null)
            {
                leftPlaqueIcon = storyRoot.Find("TieuDe/CayTrai")?.GetComponent<Image>();
            }
            if (rightPlaqueIcon == null)
            {
                rightPlaqueIcon = storyRoot.Find("TieuDe/CayPhai")?.GetComponent<Image>();
            }
            if (stageProgressText == null)
            {
                stageProgressText = storyRoot.Find("TrangThaiAi/Ai")?.GetComponent<TMP_Text>();
            }
        }
    }

    /// <summary>
    /// Tự động đứng ở ải cao nhất đang mở (HighestClearedLevel + 1) và đồng bộ UI/Background.
    /// </summary>
    public void RefreshStageDisplay()
    {
        if (!Application.isPlaying) return;

        int highestCleared = CurrencyManager.HasInstance ? CurrencyManager.Instance.HighestClearedLevel : 0;
        int unlockedLevel = Mathf.Max(1, highestCleared + 1);
        ApplyStage(unlockedLevel);
    }

    /// <summary>
    /// Áp dụng thông tin Hồi/Ải theo level mục tiêu (hỗ trợ mở rộng khi cần chọn lại ải cụ thể).
    /// </summary>
    public void ApplyStage(int targetLevel)
    {
        int desiredLevel = Mathf.Max(1, targetLevel);
        int playableLevel = ClampToPlayableLevelAsset(desiredLevel);
        _currentPlayableLevel = playableLevel;

        ResolvedChapterInfo resolved = ResolveChapter(desiredLevel);
        _currentChapterInfo = resolved;

        if (chapterTitleText != null)
        {
            chapterTitleText.text = resolved.formattedTitle;
        }

        if (stageProgressText != null)
        {
            stageProgressText.text = resolved.FormattedStageText;
        }

        if (leftPlaqueIcon != null && resolved.leftPlaqueIcon != null)
        {
            leftPlaqueIcon.sprite = resolved.leftPlaqueIcon;
        }
        if (rightPlaqueIcon != null && resolved.rightPlaqueIcon != null)
        {
            rightPlaqueIcon.sprite = resolved.rightPlaqueIcon;
        }

        if (playTransitionButton != null)
        {
            playTransitionButton.SetLevelNumber(playableLevel);
        }

        ApplyBackgroundVisual(resolved);
    }

    public ResolvedChapterInfo ResolveChapter(int levelNumber)
    {
        if (chapterDatabase != null)
        {
            return chapterDatabase.ResolveForLevel(levelNumber);
        }

        int chapIdx = ((Mathf.Max(1, levelNumber) - 1) / 10) + 1;
        int stageInChap = ((Mathf.Max(1, levelNumber) - 1) % 10) + 1;
        return new ResolvedChapterInfo
        {
            chapterIndex = chapIdx,
            chapterTitle = chapIdx == 1 ? "Ngoại Ô Tân Thủ" : $"Vùng Đất Bí Ẩn {chapIdx}",
            formattedTitle = chapIdx == 1 ? "Hồi 1: Ngoại Ô Tân Thủ" : $"Hồi {chapIdx}: Vùng Đất Bí Ẩn {chapIdx}",
            levelNumber = Mathf.Max(1, levelNumber),
            stageInChapter = stageInChap,
            totalStagesInChapter = 10,
            homeBackground = primaryBackgroundImage != null ? primaryBackgroundImage.sprite : null,
            isFallback = true
        };
    }

    private int ClampToPlayableLevelAsset(int desiredLevel)
    {
        if (!GameDataManager.HasInstance || !GameDataManager.Instance.HasLevelData)
        {
            return desiredLevel;
        }

        var levels = GameDataManager.Instance.LevelDataArray;
        int maxConfigured = 1;
        for (int i = 0; i < levels.Count; i++)
        {
            LevelDataSO so = levels[i];
            if (so != null && so.GetData() != null && so.GetData().GetLevel() > maxConfigured)
            {
                maxConfigured = so.GetData().GetLevel();
            }
        }

        return Mathf.Clamp(desiredLevel, 1, Mathf.Max(1, maxConfigured));
    }

    private void ApplyBackgroundVisual(ResolvedChapterInfo resolved)
    {
        Sprite targetSprite = resolved.homeBackground;
        if (primaryBackgroundImage == null || targetSprite == null) return;

        int lastSeenChapter = PlayerPrefs.GetInt(LastSeenChapterKey, resolved.chapterIndex);
        bool chapterChanged = lastSeenChapter != resolved.chapterIndex && primaryBackgroundImage.sprite != targetSprite;
        PlayerPrefs.SetInt(LastSeenChapterKey, resolved.chapterIndex);

        if (chapterChanged && crossfadeOverlayImage != null && Application.isPlaying)
        {
            KillTweens();
            crossfadeOverlayImage.sprite = primaryBackgroundImage.sprite;
            Color c = crossfadeOverlayImage.color;
            c.a = 1f;
            crossfadeOverlayImage.color = c;
            crossfadeOverlayImage.gameObject.SetActive(true);

            primaryBackgroundImage.sprite = targetSprite;
            _crossfadeTween = crossfadeOverlayImage
                .DOFade(0f, Mathf.Max(0.1f, backgroundCrossfadeDuration))
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    if (crossfadeOverlayImage != null)
                    {
                        crossfadeOverlayImage.gameObject.SetActive(false);
                    }
                });

            if (titleBannerTransform != null)
            {
                titleBannerTransform.localScale = Vector3.one;
                _titlePunchTween = titleBannerTransform.DOPunchScale(Vector3.one * 0.08f, 0.4f, 6, 0.6f);
            }
            return;
        }

        primaryBackgroundImage.sprite = targetSprite;
        if (crossfadeOverlayImage != null)
        {
            crossfadeOverlayImage.gameObject.SetActive(false);
        }
    }

    private void KillTweens()
    {
        _crossfadeTween?.Kill();
        _crossfadeTween = null;
        _titlePunchTween?.Kill();
        _titlePunchTween = null;
        if (titleBannerTransform != null)
        {
            titleBannerTransform.localScale = Vector3.one;
        }
    }
}
