using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// Quản lý hiệu ứng viên Lõi Năng Lượng rơi ra khi tiêu diệt quái / nhận buff hồi lõi
/// và tự động bay vòng cung về icon Lõi Năng Lượng trên thanh PlayerStatsBar.
/// </summary>
public class EnergyCoreFlyManager : MonoBehaviour
{
    private static EnergyCoreFlyManager _instance;
    public static EnergyCoreFlyManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<EnergyCoreFlyManager>(FindObjectsInactive.Include);
            }
            return _instance;
        }
    }

    [Header("Configuration")]
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private Sprite energyCoreSprite;
    [SerializeField] private RectTransform containerRect;

    private Camera _mainCamera;
    private readonly Queue<GameObject> _pool = new Queue<GameObject>();
    private readonly List<GameObject> _activeCores = new List<GameObject>(16);
    private int _pendingFlyingEnergy = 0;
    private int _generation = 0;

    public int PendingFlyingEnergy => _pendingFlyingEnergy;
    public int ActiveFlyingObjectCount => _activeCores.Count;

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
            return;
        }

        EnsureReferences();
    }

    private void OnDisable()
    {
        FlushPendingEnergy();
    }

    private void OnDestroy()
    {
        FlushPendingEnergy();
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void EnsureReferences()
    {
        if (_mainCamera == null)
        {
            _mainCamera = Camera.main;
        }

        if (targetCanvas == null)
        {
            targetCanvas = GetComponentInParent<Canvas>();
            if (targetCanvas == null)
            {
                targetCanvas = FindFirstObjectByType<Canvas>();
            }
        }

        if (containerRect == null)
        {
            containerRect = GetComponent<RectTransform>();
            if (containerRect == null && targetCanvas != null)
            {
                containerRect = targetCanvas.GetComponent<RectTransform>();
            }
        }

        if (energyCoreSprite == null && PlayerStatsUI.Instance != null)
        {
            energyCoreSprite = PlayerStatsUI.Instance.EnergyCoreSprite;
        }

        if (energyCoreSprite == null)
        {
#if UNITY_EDITOR
            energyCoreSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Project/Sprite/Events/EnergyCore_Icon.png");
#endif
        }
    }

    /// <summary>
    /// Rơi Lõi Năng Lượng tại vị trí quái chết (World Space) và bay vòng cung về icon trên PlayerStatsBar.
    /// </summary>
    /// <param name="worldPos">Tọa độ chết của quái hoặc vị trí xuất phát (World Space)</param>
    /// <param name="totalEnergy">Tổng số lõi năng lượng nhận được</param>
    public void SpawnFlyingCores(Vector3 worldPos, int totalEnergy)
    {
        SpawnFlyingCores(worldPos, totalEnergy, 0f);
    }

    /// <summary>
    /// Phiên bản có độ trễ khởi phát (dùng khi vừa hiện text thưởng trước rồi mới bay lõi).
    /// </summary>
    public void SpawnFlyingCores(Vector3 worldPos, int totalEnergy, float initialDelay)
    {
        if (totalEnergy <= 0) return;

        EnsureReferences();

        RectTransform canvasRect = ResolveContainerRect();
        if (!Application.isPlaying || !gameObject.activeInHierarchy || targetCanvas == null || canvasRect == null)
        {
            CreditPlayerImmediate(totalEnergy);
            return;
        }

        if (transform.parent == targetCanvas.transform)
        {
            transform.SetAsLastSibling();
        }

        int visualCount = CalculateVisualCoreCount(totalEnergy);
        int baseChunk = totalEnergy / visualCount;
        int remainder = totalEnergy % visualCount;
        int myGeneration = _generation;

        _pendingFlyingEnergy += totalEnergy;
        if (AudioManager.HasInstance) AudioManager.Instance.PlaySfx(AudioId.Energy_Fly);

        for (int i = 0; i < visualCount; i++)
        {
            int chunkAmount = baseChunk + (i == visualCount - 1 ? remainder : 0);
            float delay = Mathf.Max(0f, initialDelay) + (i * 0.06f);
            StartCoroutine(FlyCoreRoutine(worldPos, chunkAmount, delay, myGeneration));
        }
    }

    /// <summary>
    /// Chia số hạt hiển thị vừa đủ đẹp mắt (1..5 hạt) để không gây rác màn hình khi AoE hạ nhiều quái.
    /// </summary>
    public static int CalculateVisualCoreCount(int totalEnergy)
    {
        if (totalEnergy <= 0) return 0;
        return Mathf.Clamp(Mathf.CeilToInt(totalEnergy / 3f), 1, 5);
    }

    /// <summary>
    /// Cộng ngay toàn bộ lượng lõi đang bay dở vào Player và thu hồi toàn bộ hiệu ứng đang chạy (dùng khi Win/Lose/Disable).
    /// </summary>
    public void FlushPendingEnergy()
    {
        _generation++;

        int remaining = _pendingFlyingEnergy;
        _pendingFlyingEnergy = 0;

        for (int i = _activeCores.Count - 1; i >= 0; i--)
        {
            GameObject coreObj = _activeCores[i];
            if (coreObj != null)
            {
                RectTransform rt = coreObj.GetComponent<RectTransform>();
                if (rt != null) rt.DOKill();
                Image img = coreObj.GetComponent<Image>();
                if (img != null) img.DOKill();
                coreObj.SetActive(false);
                _pool.Enqueue(coreObj);
            }
        }
        _activeCores.Clear();

        if (remaining > 0)
        {
            CreditPlayerImmediate(remaining);
        }
    }

    private RectTransform ResolveContainerRect()
    {
        if (containerRect != null) return containerRect;
        return targetCanvas != null ? targetCanvas.GetComponent<RectTransform>() : null;
    }

    private void CreditPlayerImmediate(int amount)
    {
        if (amount <= 0) return;

        if (Player.Instance != null)
        {
            Player.Instance.AddEnergy(amount);
        }
        if (PlayerStatsUI.Instance != null)
        {
            PlayerStatsUI.Instance.PlayEnergyCoreCollectJuice();
        }
    }

    private IEnumerator FlyCoreRoutine(Vector3 worldSpawnPos, int rewardAmount, float delay, int myGeneration)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        if (myGeneration != _generation)
        {
            yield break;
        }

        EnsureReferences();
        RectTransform canvasRect = ResolveContainerRect();
        if (targetCanvas == null || canvasRect == null)
        {
            if (myGeneration == _generation)
            {
                _pendingFlyingEnergy = Mathf.Max(0, _pendingFlyingEnergy - rewardAmount);
                CreditPlayerImmediate(rewardAmount);
            }
            yield break;
        }

        Camera worldCam = _mainCamera != null ? _mainCamera : Camera.main;
        Camera uiCam = (targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            ? null
            : (targetCanvas.worldCamera != null ? targetCanvas.worldCamera : worldCam);

        Vector2 screenPos = worldCam != null
            ? RectTransformUtility.WorldToScreenPoint(worldCam, worldSpawnPos)
            : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, uiCam, out Vector2 startLocalPos);

        GameObject coreObj = GetCoreObject(canvasRect);
        RectTransform coreRect = coreObj.GetComponent<RectTransform>();
        Image coreImg = coreObj.GetComponent<Image>();

        coreRect.DOKill();
        if (coreImg != null) coreImg.DOKill();

        coreRect.anchorMin = new Vector2(0.5f, 0.5f);
        coreRect.anchorMax = new Vector2(0.5f, 0.5f);
        coreRect.pivot = new Vector2(0.5f, 0.5f);
        coreRect.localRotation = Quaternion.identity;
        coreRect.localScale = Vector3.one * 0.25f;
        coreRect.anchoredPosition = startLocalPos;
        if (coreImg != null)
        {
            coreImg.color = Color.white;
        }

        // Pha 1: Rơi/bung nhẹ theo quỹ đạo parabol quanh xác quái (~0.24s)
        Vector2 dropOffset = new Vector2(Random.Range(-48f, 48f), Random.Range(-34f, -8f));
        Vector2 dropLocalPos = startLocalPos + dropOffset;
        float popArcHeight = Random.Range(26f, 48f);
        float dropDuration = 0.24f;

        coreRect.DOScale(Vector3.one, dropDuration).SetEase(Ease.OutBack);
        DOVirtual.Float(0f, 1f, dropDuration, (t) =>
        {
            if (coreRect == null) return;
            Vector2 pos = Vector2.LerpUnclamped(startLocalPos, dropLocalPos, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * popArcHeight;
            coreRect.anchoredPosition = pos;
        }).SetEase(Ease.Linear).SetTarget(coreRect);

        yield return new WaitForSeconds(dropDuration + 0.05f);

        if (myGeneration != _generation || coreObj == null || !coreObj.activeSelf)
        {
            yield break;
        }

        // Pha 2: Xác định tọa độ đích của Icon Lõi Năng Lượng trên PlayerStatsBar
        Transform targetTrans = PlayerStatsUI.Instance != null ? PlayerStatsUI.Instance.EnergyCoreTargetTransform : null;
        Vector2 targetLocalPos;

        if (targetTrans != null)
        {
            Vector2 targetScreen = RectTransformUtility.WorldToScreenPoint(uiCam, targetTrans.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, targetScreen, uiCam, out targetLocalPos);
        }
        else
        {
            targetLocalPos = new Vector2(220f, -170f);
        }

        // Điểm uốn Bezier bậc 2 lệch ngang tự nhiên để các viên bay vòng cung về Stat Bar
        Vector2 delta = targetLocalPos - dropLocalPos;
        Vector2 perp = new Vector2(-delta.y, delta.x).normalized;
        float curveSide = Random.value < 0.5f ? -1f : 1f;
        float curveMag = Mathf.Clamp(delta.magnitude * 0.22f, 40f, 150f);
        Vector2 controlPoint = (dropLocalPos + targetLocalPos) * 0.5f + perp * (curveSide * curveMag);

        float flyDuration = Random.Range(0.55f, 0.72f);
        coreRect.DORotate(new Vector3(0f, 0f, Random.Range(-35f, 35f)), flyDuration).SetEase(Ease.OutQuad);

        bool completed = false;
        DOVirtual.Float(0f, 1f, flyDuration, (p) =>
        {
            if (coreRect == null) return;
            float inv = 1f - p;
            Vector2 bezierPos = (inv * inv) * dropLocalPos
                              + (2f * inv * p) * controlPoint
                              + (p * p) * targetLocalPos;
            coreRect.anchoredPosition = bezierPos;
            coreRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.75f, p);
        })
        .SetEase(Ease.InQuad)
        .SetTarget(coreRect)
        .OnComplete(() =>
        {
            completed = true;
            if (myGeneration != _generation)
            {
                return;
            }

            _pendingFlyingEnergy = Mathf.Max(0, _pendingFlyingEnergy - rewardAmount);

            if (Player.Instance != null)
            {
                Player.Instance.AddEnergy(rewardAmount);
                if (AudioManager.HasInstance) AudioManager.Instance.PlaySfx(AudioId.Energy_Collect);
            }

            if (PlayerStatsUI.Instance != null)
            {
                PlayerStatsUI.Instance.PlayEnergyCoreCollectJuice();
            }
            else if (targetTrans != null)
            {
                targetTrans.DOKill();
                targetTrans.DOPunchScale(Vector3.one * 0.35f, 0.22f, 7, 0.8f);
            }

            if (coreRect != null)
            {
                coreRect.DOScale(Vector3.zero, 0.08f).OnComplete(() => RecycleCore(coreObj));
            }
            else
            {
                RecycleCore(coreObj);
            }
        });

        while (!completed && myGeneration == _generation)
        {
            yield return null;
        }
    }

    private GameObject GetCoreObject(RectTransform parent)
    {
        GameObject obj;
        if (_pool.Count > 0)
        {
            obj = _pool.Dequeue();
            if (obj != null)
            {
                if (obj.transform.parent != parent)
                {
                    obj.transform.SetParent(parent, false);
                }
                obj.SetActive(true);
            }
            else
            {
                obj = CreateCoreObject(parent);
            }
        }
        else
        {
            obj = CreateCoreObject(parent);
        }

        Image img = obj.GetComponent<Image>();
        if (img != null && img.sprite == null && energyCoreSprite != null)
        {
            img.sprite = energyCoreSprite;
        }

        if (!_activeCores.Contains(obj))
        {
            _activeCores.Add(obj);
        }
        return obj;
    }

    private GameObject CreateCoreObject(RectTransform parent)
    {
        GameObject obj = new GameObject("FlyingEnergyCore", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(38f, 46f);

        Image img = obj.GetComponent<Image>();
        img.sprite = energyCoreSprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return obj;
    }

    private void RecycleCore(GameObject obj)
    {
        if (obj == null) return;
        _activeCores.Remove(obj);
        obj.SetActive(false);
        _pool.Enqueue(obj);
    }
}
