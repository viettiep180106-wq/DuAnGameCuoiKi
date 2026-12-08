using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Điều phối quá trình preload dữ liệu trong PrepareScene:
/// chạy LoadAllLevelDataFromResource bàn giao mảng level cho GameDataManager,
/// preload dữ liệu còn lại, cập nhật Loading UI và chuyển vào HomeScene.
/// </summary>
public class PrepareSceneController : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private GameDataManager gameDataManager;
    [SerializeField] private LoadAllLevelDataFromResource levelLoader;

    [Header("Loading UI")]
    [SerializeField] private Image progressFillImage;
    [SerializeField] private TMP_Text progressPercentText;
    [SerializeField] private TMP_Text statusLabelText;

    [Header("Timing")]
    [SerializeField] private float minimumLoadingSeconds = 0.4f;
    [SerializeField] private float returnHomeLoadingSeconds = 1.0f;
    [SerializeField] private float enterMainLoadingSeconds = 0.85f;

    private void Start()
    {
        StartCoroutine(RunPrepareSequence());
    }

    private IEnumerator RunPrepareSequence()
    {
        float startedAt = Time.unscaledTime;

        // Luôn ưu tiên lấy singleton DontDestroyOnLoad đang sống (tránh ref tới bản sao đã bị Destroy khi quay lại PrepareScene)
        gameDataManager = GameDataManager.Instance;
        if (gameDataManager == null)
        {
            gameDataManager = FindFirstObjectByType<GameDataManager>(FindObjectsInactive.Include);
        }

        if (levelLoader == null)
        {
            levelLoader = FindFirstObjectByType<LoadAllLevelDataFromResource>(FindObjectsInactive.Include);
        }

        PrepareTransitionMode transitionMode = gameDataManager != null
            ? gameDataManager.ConsumePrepareTransitionMode()
            : PrepareTransitionMode.InitialBoot;

        if (transitionMode == PrepareTransitionMode.ReturnToHome && gameDataManager != null && gameDataManager.IsPreloaded)
        {
            yield return RunReturnToHomeSequence(startedAt);
            yield break;
        }

        if (transitionMode == PrepareTransitionMode.EnterMainScene && gameDataManager != null && gameDataManager.IsPreloaded)
        {
            yield return RunEnterMainSequence(startedAt);
            yield break;
        }

        SetProgressUI(0f, "Đang nạp dữ liệu màn chơi...");

        // Bước 1 (0% -> 40%): Load toàn bộ LevelDataSO và chuyển mảng cho GameDataManager.
        if (levelLoader != null)
        {
            yield return levelLoader.LoadAllAndTransferAsync(gameDataManager, p =>
            {
                SetProgressUI(Mathf.Lerp(0f, 0.4f, p), "Đang nạp dữ liệu màn chơi...");
            });
        }
        else if (gameDataManager != null && !gameDataManager.HasLevelData)
        {
            gameDataManager.SetLevelDataArray(LoadAllLevelDataFromResource.LoadAllLevelsSync());
            SetProgressUI(0.4f, "Đang nạp dữ liệu màn chơi...");
        }

        // Bước 2 (40% -> 95%): Preload EnemyDataSO, Prefab & Warmup VFX/Shader vào GameDataManager.
        if (gameDataManager != null)
        {
            yield return gameDataManager.PreloadRemainingDataAsync((p, status) =>
            {
                SetProgressUI(Mathf.Lerp(0.4f, 0.95f, p), status);
            });
        }

        // Đảm bảo khởi tạo CurrencyManager và MonetizationManager sẵn sàng trước khi vào HomeScene
        _ = CurrencyManager.Instance;
        _ = MonetizationManager.Instance;

        // Bảo đảm thanh tiến trình hiển thị mượt nếu máy load quá nhanh.
        string enteringStatus = transitionMode == PrepareTransitionMode.EnterMainScene
            ? "Đang tiến vào chiến trường..."
            : "Đang vào sảnh chính...";
        while (Time.unscaledTime - startedAt < minimumLoadingSeconds)
        {
            float elapsedRatio = Mathf.Clamp01((Time.unscaledTime - startedAt) / Mathf.Max(0.01f, minimumLoadingSeconds));
            SetProgressUI(Mathf.Lerp(0.95f, 1f, elapsedRatio), enteringStatus);
            yield return null;
        }

        SetProgressUI(1f, "Hoàn tất!");

        if (gameDataManager != null)
        {
            if (transitionMode == PrepareTransitionMode.EnterMainScene)
            {
                gameDataManager.LoadMainSceneDirect();
            }
            else
            {
                gameDataManager.LoadHomeSceneDirect();
            }
        }
    }

    private IEnumerator RunEnterMainSequence(float startedAt)
    {
        float duration = Mathf.Max(0.45f, enterMainLoadingSeconds);
        int levelNum = gameDataManager != null && gameDataManager.levelCurrent > 0
            ? gameDataManager.levelCurrent
            : 1;

        SetProgressUI(0f, $"Đang chuẩn bị dữ liệu Ải {levelNum}...");

        while (true)
        {
            float elapsed = Time.unscaledTime - startedAt;
            float t = Mathf.Clamp01(elapsed / duration);
            float easedProgress = 1f - Mathf.Pow(1f - t, 3f);

            string status;
            if (t < 0.4f)
            {
                status = $"Đang chuẩn bị dữ liệu Ải {levelNum}...";
            }
            else if (t < 0.8f)
            {
                status = "Đang khởi tạo bàn cờ và đội hình...";
            }
            else
            {
                status = "Đang tiến vào chiến trường...";
            }

            SetProgressUI(easedProgress, status);

            if (t >= 1f)
            {
                break;
            }

            yield return null;
        }

        SetProgressUI(1f, "Hoàn tất!");
        yield return new WaitForSecondsRealtime(0.06f);

        if (gameDataManager != null)
        {
            gameDataManager.LoadMainSceneDirect();
        }
    }

    private IEnumerator RunReturnToHomeSequence(float startedAt)
    {
        float duration = Mathf.Max(0.5f, returnHomeLoadingSeconds);
        AsyncOperation cleanupOp = null;
        bool startedUnload = false;

        SetProgressUI(0f, "Đang lưu tiến trình và phần thưởng...");

        while (true)
        {
            float elapsed = Time.unscaledTime - startedAt;
            float t = Mathf.Clamp01(elapsed / duration);

            if (!startedUnload && t >= 0.35f)
            {
                startedUnload = true;
                cleanupOp = Resources.UnloadUnusedAssets();
            }

            // Smooth curve (EaseOutCubic) tạo cảm giác tiến trình mượt từ 0 -> 100%
            float easedProgress = 1f - Mathf.Pow(1f - t, 3f);
            string status;
            if (t < 0.35f)
            {
                status = "Đang lưu tiến trình và phần thưởng...";
            }
            else if (t < 0.75f)
            {
                status = "Đang dọn dẹp chiến trường...";
            }
            else
            {
                status = "Đang trở về Sảnh Chính...";
            }

            SetProgressUI(easedProgress, status);

            bool cleanupDone = cleanupOp == null || cleanupOp.isDone;
            if (t >= 1f && cleanupDone)
            {
                break;
            }

            yield return null;
        }

        SetProgressUI(1f, "Hoàn tất!");
        yield return new WaitForSecondsRealtime(0.08f);

        if (gameDataManager != null)
        {
            gameDataManager.LoadHomeSceneDirect();
        }
    }

    private void SetProgressUI(float normalizedProgress, string statusMessage)
    {
        float clamped = Mathf.Clamp01(normalizedProgress);
        if (progressFillImage != null)
        {
            progressFillImage.fillAmount = clamped;
        }
        if (progressPercentText != null)
        {
            progressPercentText.text = $"{Mathf.RoundToInt(clamped * 100f)}%";
        }
        if (statusLabelText != null && !string.IsNullOrEmpty(statusMessage))
        {
            statusLabelText.text = statusMessage;
        }
    }
}
