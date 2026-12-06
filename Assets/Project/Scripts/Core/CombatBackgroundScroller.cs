using UnityEngine;

/// <summary>
/// Điều khiển cuộn phông nền trận đấu (SceneGameCombat/BackGround)
/// theo tốc độ di chuyển của người chơi và ngược hướng quái vật.
/// Tuân thủ Zero-GC theo unity-performance.md và chuẩn coding unity-core.md.
/// </summary>
public class CombatBackgroundScroller : MonoBehaviour
{
    [Header("Direction Settings")]
    [Tooltip("Hướng di chuyển của nền. Mặc định là sang trái (Vector2.left), ngược lại với hướng quái vật (+X).")]
    [SerializeField] private Vector2 _scrollDirection = Vector2.left;

    [Tooltip("Đảo ngược chiều di chuyển nếu muốn tinh chỉnh nhanh.")]
    [SerializeField] private bool _invertDirection = false;

    [Header("Speed Settings")]
    [Tooltip("Hệ số nhân tốc độ di chuyển.")]
    [SerializeField] private float _speedMultiplier = 1.0f;

    [Tooltip("Tốc độ mặc định nếu chưa khởi tạo Player hoặc trong test scene (đã nhân 2 theo yêu cầu).")]
    [SerializeField] private float _fallbackSpeed = 3.2f;

    [Tooltip("Tốc độ cuộn nền nhanh trong giai đoạn chuyển wave (Pre-Wave / Marching 3.0s).")]
    [SerializeField] private float _marchingSpeed = 10.0f;

    [Header("Looping & Boundary Settings")]
    [Tooltip("Chiều rộng của sprite nền để ghép nối vòng lặp vô hạn không kẽ hở.")]
    [SerializeField] private float _backgroundWidth = 20.0f;

    [Header("State Control")]
    [Tooltip("Chỉ cuộn trong giai đoạn chuyển wave (Pre-Wave / Marching). Đứng yên tuyệt đối khi vào Wave.")]
    [SerializeField] private bool _onlyScrollInMarching = true;

    // Cached References
    private Transform _transform;
    private Transform _clonePiece;
    private SpriteRenderer _cachedSpriteRenderer;
    private SpriteRenderer _cloneSpriteRenderer;
    private Vector3 _startLocalPos;
    private float _wrapAnchorLocalX;
    private bool _hasCustomWrapAnchor;
    private float _accumulatedDistance;
    private Player _cachedPlayer;
    private GameManager _cachedGameManager;
    private bool _manualScrollOverride;
    private bool _hasManualOverride;
    private bool _isMarchingActive;

    private Transform CachedTransform
    {
        get
        {
            if (_transform == null)
            {
                _transform = transform;
            }
            return _transform;
        }
    }

    // Public Properties
    public float CurrentSpeed => GetCurrentSpeed();
    public bool IsActive => ShouldScroll();
    public float AccumulatedDistance => _accumulatedDistance;
    public Vector2 EffectiveDirection => _invertDirection ? -_scrollDirection.normalized : _scrollDirection.normalized;
    public float BackgroundWidth => _backgroundWidth;
    public Transform ClonePiece => _clonePiece;

    private void Awake()
    {
        InitializeBackground();
    }

    /// <summary>
    /// Khởi tạo transform, anchor, sprite chapter và mảnh clone ghép vòng lặp.
    /// </summary>
    public void InitializeBackground()
    {
        _transform = transform;
        _startLocalPos = _transform.localPosition;
        CacheWrapAnchorLocalX();
        ApplyChapterBackground();
        EnsureClonePiece();
    }

    private void Start()
    {
        CacheReferences();
        CacheWrapAnchorLocalX();
        ApplyChapterBackground();
        EnsureClonePiece();
    }

    public void ApplyChapterBackground()
    {
        if (!GameDataManager.HasInstance) return;
        Sprite chapterBg = GameDataManager.Instance.GetCombatBackgroundForCurrentLevel();
        ApplyBackgroundSprite(chapterBg);
    }

    /// <summary>
    /// Áp dụng sprite nền cho mảnh chính + clone ở chế độ Simple và tính lại chiều rộng lặp.
    /// </summary>
    public void ApplyBackgroundSprite(Sprite sprite)
    {
        if (sprite == null) return;

        if (_cachedSpriteRenderer == null)
        {
            TryGetComponent(out _cachedSpriteRenderer);
        }

        if (_cachedSpriteRenderer != null)
        {
            if (_cachedSpriteRenderer.sprite != sprite)
            {
                _cachedSpriteRenderer.sprite = sprite;
            }
            if (_cachedSpriteRenderer.drawMode != SpriteDrawMode.Simple)
            {
                _cachedSpriteRenderer.drawMode = SpriteDrawMode.Simple;
            }
            RecalculateBackgroundWidth(_cachedSpriteRenderer);
        }

        if (_clonePiece != null)
        {
            if (_cloneSpriteRenderer == null)
            {
                _clonePiece.TryGetComponent(out _cloneSpriteRenderer);
            }
            if (_cloneSpriteRenderer != null && _cachedSpriteRenderer != null)
            {
                _cloneSpriteRenderer.sprite = _cachedSpriteRenderer.sprite;
                _cloneSpriteRenderer.drawMode = _cachedSpriteRenderer.drawMode;
                _cloneSpriteRenderer.size = _cachedSpriteRenderer.size;
            }
            if (Mathf.Approximately(_accumulatedDistance, 0f))
            {
                PlaceCloneInitially();
            }
        }
    }

    private void EnsureClonePiece()
    {
        if (_cachedSpriteRenderer == null)
        {
            TryGetComponent(out _cachedSpriteRenderer);
        }

        if (_cachedSpriteRenderer != null)
        {
            RecalculateBackgroundWidth(_cachedSpriteRenderer);
        }

        if (_clonePiece == null && transform.parent != null)
        {
            Transform existing = transform.parent.Find("BackGround_Clone");
            if (existing != null)
            {
                _clonePiece = existing;
                _clonePiece.TryGetComponent(out _cloneSpriteRenderer);
            }
            else
            {
                GameObject cloneObj = new GameObject("BackGround_Clone");
                cloneObj.transform.SetParent(transform.parent, false);
                _clonePiece = cloneObj.transform;

                if (_cachedSpriteRenderer != null)
                {
                    _cloneSpriteRenderer = cloneObj.AddComponent<SpriteRenderer>();
                    _cloneSpriteRenderer.sprite = _cachedSpriteRenderer.sprite;
                    _cloneSpriteRenderer.drawMode = _cachedSpriteRenderer.drawMode;
                    _cloneSpriteRenderer.size = _cachedSpriteRenderer.size;
                    _cloneSpriteRenderer.color = _cachedSpriteRenderer.color;
                    _cloneSpriteRenderer.sortingLayerID = _cachedSpriteRenderer.sortingLayerID;
                    _cloneSpriteRenderer.sortingOrder = _cachedSpriteRenderer.sortingOrder;
                    _cloneSpriteRenderer.sharedMaterial = _cachedSpriteRenderer.sharedMaterial;
                }
            }
        }

        if (_clonePiece != null)
        {
            _clonePiece.localScale = CachedTransform.localScale;
            _clonePiece.localRotation = CachedTransform.localRotation;
            if (Mathf.Approximately(_accumulatedDistance, 0f))
            {
                PlaceCloneInitially();
            }
        }
    }

    private void RecalculateBackgroundWidth(SpriteRenderer sr)
    {
        if (sr == null) return;

        float rawWidth = 20f;
        if (sr.drawMode != SpriteDrawMode.Simple && sr.size.x > 0f)
        {
            rawWidth = sr.size.x;
        }
        else if (sr.sprite != null)
        {
            rawWidth = sr.sprite.rect.width / sr.sprite.pixelsPerUnit;
        }

        float scaleX = Mathf.Abs(CachedTransform.localScale.x);
        _backgroundWidth = rawWidth * (scaleX > 0f ? scaleX : 1f);
    }

    private void CacheWrapAnchorLocalX()
    {
        if (_hasCustomWrapAnchor) return;

        Camera cam = Camera.main;
        if (cam != null && CachedTransform.parent != null)
        {
            _wrapAnchorLocalX = CachedTransform.parent.InverseTransformPoint(cam.transform.position).x;
        }
        else
        {
            _wrapAnchorLocalX = _startLocalPos.x;
        }
    }

    private float GetInitialCloneOffsetX()
    {
        // Nếu mảnh chính bắt đầu lệch về bên phải so với tâm camera (ví dụ panorama mở đầu ở phân đoạn 1),
        // đặt bản clone sang bên trái để che phủ hoàn toàn mép trái camera ngay từ khung hình đầu tiên.
        return (_startLocalPos.x > _wrapAnchorLocalX + 0.01f) ? -_backgroundWidth : _backgroundWidth;
    }

    private void PlaceCloneInitially()
    {
        if (_clonePiece == null) return;
        _clonePiece.localPosition = _startLocalPos + new Vector3(GetInitialCloneOffsetX(), 0f, 0f);
    }

    private void Update()
    {
        StepScroll(Time.deltaTime);
    }

    /// <summary>
    /// Thực hiện một bước cuộn nền theo deltaTime (tách riêng để kiểm thử EditMode không phụ thuộc Time.deltaTime).
    /// </summary>
    public void StepScroll(float deltaTime)
    {
        if (!ShouldScroll() || deltaTime <= 0f) return;

        float speed = GetCurrentSpeed();
        if (speed <= 0f) return;

        float moveDelta = EffectiveDirection.x * speed * deltaTime;
        _accumulatedDistance += Mathf.Abs(moveDelta);

        // Cuộn cả 2 mảnh nền đồng thời (Zero-GC)
        CachedTransform.localPosition += new Vector3(moveDelta, 0f, 0f);
        if (_clonePiece != null)
        {
            _clonePiece.localPosition += new Vector3(moveDelta, 0f, 0f);

            if (moveDelta < 0f && _backgroundWidth > 0f)
            {
                float leftWrapThreshold = _wrapAnchorLocalX - _backgroundWidth;
                if (CachedTransform.localPosition.x <= leftWrapThreshold)
                {
                    CachedTransform.localPosition = new Vector3(_clonePiece.localPosition.x + _backgroundWidth, _startLocalPos.y, _startLocalPos.z);
                }
                if (_clonePiece.localPosition.x <= leftWrapThreshold)
                {
                    _clonePiece.localPosition = new Vector3(CachedTransform.localPosition.x + _backgroundWidth, _startLocalPos.y, _startLocalPos.z);
                }
            }
            else if (moveDelta > 0f && _backgroundWidth > 0f)
            {
                float rightWrapThreshold = _wrapAnchorLocalX + _backgroundWidth;
                if (CachedTransform.localPosition.x >= rightWrapThreshold)
                {
                    CachedTransform.localPosition = new Vector3(_clonePiece.localPosition.x - _backgroundWidth, _startLocalPos.y, _startLocalPos.z);
                }
                if (_clonePiece.localPosition.x >= rightWrapThreshold)
                {
                    _clonePiece.localPosition = new Vector3(CachedTransform.localPosition.x - _backgroundWidth, _startLocalPos.y, _startLocalPos.z);
                }
            }
        }
        else
        {
            // Fallback lặp đơn nếu không có clone (như trong môi trường test cô lập)
            float wrappedOffset = (_backgroundWidth > 0f) ? Mathf.Repeat(_accumulatedDistance, _backgroundWidth) : _accumulatedDistance;
            Vector2 dir = EffectiveDirection;
            CachedTransform.localPosition = new Vector3(
                _startLocalPos.x + dir.x * wrappedOffset,
                _startLocalPos.y + dir.y * wrappedOffset,
                _startLocalPos.z
            );
        }
    }

    private void CacheReferences()
    {
        if (_cachedPlayer == null)
        {
            _cachedPlayer = Player.Instance;
        }

        if (_cachedGameManager == null)
        {
            _cachedGameManager = GameManager.instance;
        }
    }

    public bool ShouldScroll()
    {
        if (_hasManualOverride)
        {
            return _manualScrollOverride;
        }

        if (_isMarchingActive)
        {
            return true;
        }

        // Khi đang ở trong Wave (Combat, Match-3, Khám phá): Background ĐỨNG YÊN HOÀN TOÀN
        if (_cachedGameManager == null)
        {
            _cachedGameManager = GameManager.instance;
        }

        if (_cachedGameManager != null)
        {
            if (_cachedGameManager.CurrentState == GamePlayState.Combat || 
                _cachedGameManager.CurrentState == GamePlayState.MatchBoard ||
                _cachedGameManager.IsWaveCombatActive)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>
    /// Kích hoạt cuộn nền trong giai đoạn hành tiến chuyển Wave (Pre-Wave)
    /// </summary>
    public void StartMarching()
    {
        _isMarchingActive = true;
    }

    /// <summary>
    /// Dừng cuộn nền khi tiếp cận Wave mới
    /// </summary>
    public void StopMarching()
    {
        _isMarchingActive = false;
    }

    private float GetCurrentSpeed()
    {
        // Giai đoạn hành tiến chuyển Wave (Pre-Wave 3.0s): Dùng tốc độ lướt nhanh riêng biệt
        if (_isMarchingActive)
        {
            return _marchingSpeed * _speedMultiplier;
        }

        if (_cachedPlayer == null)
        {
            _cachedPlayer = Player.Instance;
        }

        // Tốc độ di chuyển cơ bản nhân 2 theo yêu cầu trải nghiệm mượt mà
        float baseSpeed = (_cachedPlayer != null) ? (_cachedPlayer.MoveSpeed * 2.0f) : _fallbackSpeed;
        return baseSpeed * _speedMultiplier;
    }

    /// <summary>
    /// Ghi đè trạng thái cuộn cho mục đích test hoặc cutscene
    /// </summary>
    public void SetManualOverride(bool enableOverride, bool isScrolling)
    {
        _hasManualOverride = enableOverride;
        _manualScrollOverride = isScrolling;
    }

    /// <summary>
    /// Đặt lại vị trí ban đầu của nền
    /// </summary>
    public void ResetPosition()
    {
        _accumulatedDistance = 0f;
        if (CachedTransform != null)
        {
            _transform.localPosition = _startLocalPos;
        }
        PlaceCloneInitially();
    }

    /// <summary>
    /// Cho phép thiết lập vị trí gốc thủ công
    /// </summary>
    public void SetStartLocalPosition(Vector3 pos)
    {
        _startLocalPos = pos;
        CacheWrapAnchorLocalX();
        PlaceCloneInitially();
    }

    /// <summary>
    /// Cho phép đặt neo cuộn theo không gian local của parent (dùng cho test hoặc chuyển camera).
    /// </summary>
    public void SetWrapAnchorLocalX(float anchorLocalX)
    {
        _hasCustomWrapAnchor = true;
        _wrapAnchorLocalX = anchorLocalX;
        if (Mathf.Approximately(_accumulatedDistance, 0f))
        {
            PlaceCloneInitially();
        }
    }

    /// <summary>
    /// Cập nhật hệ số tốc độ linh hoạt
    /// </summary>
    public void SetSpeedMultiplier(float multiplier)
    {
        _speedMultiplier = Mathf.Max(0f, multiplier);
    }

    /// <summary>
    /// Đảo chiều cuộn linh hoạt từ mã nguồn hoặc UI
    /// </summary>
    public void SetInvertDirection(bool invert)
    {
        _invertDirection = invert;
    }
}
