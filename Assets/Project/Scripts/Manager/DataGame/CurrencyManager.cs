using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Quản lý tập trung 3 loại tiền tệ meta (Gold, Gem, Stamina) xuyên suốt các Scene.
/// Lưu trữ bền vững qua PlayerPrefs JSON, hỗ trợ hồi Thể lực theo thời gian thực và thông báo qua Event Zero-GC.
/// </summary>
public class CurrencyManager : MonoBehaviour
{
    public const string DefaultSaveKey = "CAPY_PLAYER_CURRENCY_V1";
    public const int DefaultGold = 500;
    public const int DefaultGem = 100;
    public const int DefaultMaxStamina = 30;
    public const int DefaultStaminaRegenSeconds = 300; // 5 phút hồi 1 Thể lực

    private static CurrencyManager _instance;
    public static bool HasInstance => _instance != null;
    public static CurrencyManager Instance => _instance != null ? _instance : EnsureRuntimeInstance();

    [Header("Energy Stone & Legacy Stamina Config")]
    [SerializeField] private int defaultMaxStamina = DefaultMaxStamina;
    [SerializeField] private int staminaRegenIntervalSeconds = DefaultStaminaRegenSeconds;
    [SerializeField] private bool enableStaminaRegen = false;
    [SerializeField] private bool autoRegenInUpdate = false;

    private CurrencySaveData _data = new CurrencySaveData();
    private bool _isInitialized = false;
    private bool _isVolatileTestMode = false;
    private float _regenCheckTimer = 0f;

    public int Gold => EnsureInitialized().gold;
    public int Gem => EnsureInitialized().gem;
    public int EnergyStone => EnsureInitialized().stamina;
    public int Stamina => EnsureInitialized().stamina;
    public int MaxStamina => Mathf.Max(1, EnsureInitialized().maxStamina);
    public int GachaTickets => EnsureInitialized().gachaTickets;
    public int HighestClearedLevel => EnsureInitialized().highestClearedLevel;

    /// <summary>
    /// Bắn mỗi khi 1 loại tiền tệ thay đổi: (type, oldAmount, newAmount)
    /// </summary>
    public event Action<CurrencyType, int, int> OnCurrencyChanged;

    /// <summary>
    /// Bắn khi dữ liệu được nạp / reset / cộng cả gói nhiều loại tiền tệ
    /// </summary>
    public event Action OnCurrenciesSynced;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _instance = null;
    }

    private static CurrencyManager EnsureRuntimeInstance()
    {
        if (!Application.isPlaying) return null;
        if (_instance != null) return _instance;

        CurrencyManager existing = FindFirstObjectByType<CurrencyManager>(FindObjectsInactive.Include);
        if (existing != null)
        {
            existing.InitializeSingletonIfNeeded();
            existing.EnsureInitialized();
            return _instance;
        }

        // Gắn chung lên GameDataManager nếu đã tồn tại, hoặc tự tạo DontDestroyOnLoad riêng
        GameObject hostGo = GameDataManager.HasInstance
            ? GameDataManager.Instance.gameObject
            : new GameObject(nameof(CurrencyManager));

        CurrencyManager mgr = hostGo.GetComponent<CurrencyManager>();
        if (mgr == null)
        {
            mgr = hostGo.AddComponent<CurrencyManager>();
        }

        mgr.InitializeSingletonIfNeeded();
        mgr.EnsureInitialized();
        return _instance;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            if (gameObject.GetComponent<GameDataManager>() == null)
            {
                Destroy(gameObject);
            }
            else
            {
                Destroy(this);
            }
            return;
        }

        InitializeSingletonIfNeeded();
        if (Application.isPlaying)
        {
            EnsureInitialized();
        }
    }

    private void InitializeSingletonIfNeeded()
    {
        if (_instance == null)
        {
            _instance = this;
            if (Application.isPlaying && transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
        }
    }

    private void Update()
    {
        if (!enableStaminaRegen || !autoRegenInUpdate || !_isInitialized || _isVolatileTestMode) return;

        _regenCheckTimer += Time.unscaledDeltaTime;
        if (_regenCheckTimer >= 1f)
        {
            _regenCheckTimer = 0f;
            RefreshStaminaRegen(GetCurrentUnixSeconds());
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus && enableStaminaRegen && _isInitialized && !_isVolatileTestMode)
        {
            RefreshStaminaRegen(GetCurrentUnixSeconds());
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (!pauseStatus && enableStaminaRegen && _isInitialized && !_isVolatileTestMode)
        {
            RefreshStaminaRegen(GetCurrentUnixSeconds());
        }
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    public CurrencySaveData EnsureInitialized()
    {
        if (_isInitialized) return _data;

        _isInitialized = true;
        LoadFromStorage();
        return _data;
    }

    /// <summary>
    /// Thiết lập chế độ bộ nhớ tạm cho EditMode/UnitTest (không ghi đè PlayerPrefs của người chơi).
    /// </summary>
    public void ConfigureForTest(int gold = DefaultGold, int gem = DefaultGem, int stamina = DefaultMaxStamina, int maxStamina = DefaultMaxStamina, int highestCleared = 0, int gachaTickets = 0)
    {
        _instance = this;
        _isVolatileTestMode = true;
        _isInitialized = true;
        _data = new CurrencySaveData
        {
            gold = Mathf.Max(0, gold),
            gem = Mathf.Max(0, gem),
            maxStamina = Mathf.Max(1, maxStamina),
            stamina = Mathf.Max(0, stamina),
            gachaTickets = Mathf.Max(0, gachaTickets),
            lastStaminaRegenUnix = GetCurrentUnixSeconds(),
            highestClearedLevel = Mathf.Max(0, highestCleared)
        };
        if (highestCleared > 0)
        {
            for (int lv = 1; lv <= highestCleared; lv++)
            {
                _data.clearedLevels.Add(lv);
            }
        }
        OnCurrenciesSynced?.Invoke();
    }

    public int GetAmount(CurrencyType type)
    {
        var d = EnsureInitialized();
        return type switch
        {
            CurrencyType.Gold => d.gold,
            CurrencyType.Gem => d.gem,
            CurrencyType.Stamina => d.stamina,
            CurrencyType.GachaTicket => d.gachaTickets,
            _ => 0
        };
    }

    public bool IsLevelCleared(int levelNumber)
    {
        return EnsureInitialized().IsLevelCleared(levelNumber);
    }

    public void AddCurrency(CurrencyType type, int amount)
    {
        if (amount <= 0) return;

        var d = EnsureInitialized();
        int oldVal = GetAmount(type);
        SetAmountInternal(d, type, oldVal + amount);
        SaveToStorage();

        int newVal = GetAmount(type);
        OnCurrencyChanged?.Invoke(type, oldVal, newVal);
        OnCurrenciesSynced?.Invoke();
    }

    public void AddRewards(IReadOnlyList<CurrencyRewardItem> rewards)
    {
        if (rewards == null || rewards.Count == 0) return;

        var d = EnsureInitialized();
        bool changed = false;

        for (int i = 0; i < rewards.Count; i++)
        {
            CurrencyRewardItem item = rewards[i];
            if (item.amount <= 0) continue;

            int oldVal = GetAmount(item.type);
            int newVal = oldVal + item.amount;
            SetAmountInternal(d, item.type, newVal);
            OnCurrencyChanged?.Invoke(item.type, oldVal, newVal);
            changed = true;
        }

        if (changed)
        {
            SaveToStorage();
            OnCurrenciesSynced?.Invoke();
        }
    }

    /// <summary>
    /// Cộng trọn gói thưởng thắng Level và đánh dấu màn đã hoàn thành trong 1 lần ghi duy nhất.
    /// </summary>
    public void GrantLevelReward(LevelRewardBundle bundle)
    {
        var d = EnsureInitialized();

        int oldGold = d.gold;
        int oldGem = d.gem;
        int oldStamina = d.stamina;

        bool goldChanged = bundle.gold > 0;
        bool gemChanged = bundle.gem > 0;
        bool staminaChanged = bundle.stamina > 0;

        if (goldChanged) d.gold += bundle.gold;
        if (gemChanged) d.gem += bundle.gem;
        if (staminaChanged) d.stamina += bundle.stamina; // Cho phép overflow khi nhận thưởng

        d.MarkLevelCleared(bundle.levelNumber);
        SaveToStorage();

        if (goldChanged) OnCurrencyChanged?.Invoke(CurrencyType.Gold, oldGold, d.gold);
        if (gemChanged) OnCurrencyChanged?.Invoke(CurrencyType.Gem, oldGem, d.gem);
        if (staminaChanged) OnCurrencyChanged?.Invoke(CurrencyType.Stamina, oldStamina, d.stamina);
        OnCurrenciesSynced?.Invoke();
    }

    public bool TrySpendCurrency(CurrencyType type, int amount)
    {
        if (amount < 0) return false;
        if (amount == 0) return true;

        var d = EnsureInitialized();
        if (type == CurrencyType.Stamina && !_isVolatileTestMode)
        {
            RefreshStaminaRegen(GetCurrentUnixSeconds(), saveIfChanged: false);
        }

        int current = GetAmount(type);
        if (current < amount) return false;

        int next = current - amount;
        SetAmountInternal(d, type, next);

        // Nếu tiêu Thể lực từ >= Max xuống < Max, bắt đầu tính mốc hồi từ thời điểm hiện tại
        if (type == CurrencyType.Stamina && current >= d.maxStamina && next < d.maxStamina)
        {
            d.lastStaminaRegenUnix = GetCurrentUnixSeconds();
        }

        SaveToStorage();
        OnCurrencyChanged?.Invoke(type, current, next);
        OnCurrenciesSynced?.Invoke();
        return true;
    }

    public bool TrySpendEnergyStone(int amount)
    {
        return TrySpendCurrency(CurrencyType.EnergyStone, Mathf.Max(0, amount));
    }

    public bool TrySpendStaminaForStage(int cost = LevelRewardCalculator.DefaultStageStaminaCost)
    {
        return TrySpendCurrency(CurrencyType.Stamina, Mathf.Max(0, cost));
    }

    /// <summary>
    /// Tính lượng Thể lực hồi được theo chênh lệch thời gian Unix UTC.
    /// Không cắt giảm nếu Thể lực hiện tại đang vượt Max (từ thưởng/nạp).
    /// </summary>
    public int RefreshStaminaRegen(long currentUnixSeconds, bool saveIfChanged = true)
    {
        var d = EnsureInitialized();
        return RefreshStaminaRegenInternal(d, currentUnixSeconds, saveIfChanged);
    }

    private int RefreshStaminaRegenInternal(CurrencySaveData d, long currentUnixSeconds, bool saveIfChanged)
    {
        if (d == null) return 0;
        int maxCap = Mathf.Max(1, d.maxStamina);
        if (d.stamina >= maxCap)
        {
            d.lastStaminaRegenUnix = currentUnixSeconds;
            return 0;
        }

        int interval = Mathf.Max(1, staminaRegenIntervalSeconds);
        if (d.lastStaminaRegenUnix <= 0 || d.lastStaminaRegenUnix > currentUnixSeconds)
        {
            d.lastStaminaRegenUnix = currentUnixSeconds;
            if (saveIfChanged) SaveToStorage();
            return 0;
        }

        long elapsed = currentUnixSeconds - d.lastStaminaRegenUnix;
        int gained = (int)(elapsed / interval);
        if (gained <= 0) return 0;

        int oldStamina = d.stamina;
        int actualAdded = Mathf.Min(gained, maxCap - oldStamina);
        if (actualAdded <= 0) return 0;

        d.stamina = oldStamina + actualAdded;
        if (d.stamina >= maxCap)
        {
            d.lastStaminaRegenUnix = currentUnixSeconds;
        }
        else
        {
            d.lastStaminaRegenUnix += (long)actualAdded * interval;
        }

        if (saveIfChanged) SaveToStorage();
        OnCurrencyChanged?.Invoke(CurrencyType.Stamina, oldStamina, d.stamina);
        OnCurrenciesSynced?.Invoke();
        return actualAdded;
    }

    public int GetSecondsUntilNextStamina()
    {
        var d = EnsureInitialized();
        if (d.stamina >= Mathf.Max(1, d.maxStamina)) return 0;

        long now = GetCurrentUnixSeconds();
        int interval = Mathf.Max(1, staminaRegenIntervalSeconds);
        long elapsed = Math.Max(0L, now - d.lastStaminaRegenUnix);
        int remaining = interval - (int)(elapsed % interval);
        return remaining == interval ? 0 : remaining;
    }

    public void ResetToDefaults()
    {
        _isInitialized = true;
        _data = CreateDefaultData();
        SaveToStorage();
        OnCurrenciesSynced?.Invoke();
    }

    private void SetAmountInternal(CurrencySaveData data, CurrencyType type, int value)
    {
        int clamped = Mathf.Max(0, value);
        switch (type)
        {
            case CurrencyType.Gold:
                data.gold = clamped;
                break;
            case CurrencyType.Gem:
                data.gem = clamped;
                break;
            case CurrencyType.Stamina:
                data.stamina = clamped;
                break;
            case CurrencyType.GachaTicket:
                data.gachaTickets = clamped;
                break;
        }
    }

    private void LoadFromStorage()
    {
        if (_isVolatileTestMode) return;

        string json = PlayerPrefs.GetString(DefaultSaveKey, string.Empty);
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                CurrencySaveData loaded = JsonUtility.FromJson<CurrencySaveData>(json);
                if (loaded != null)
                {
                    loaded.gold = Mathf.Max(0, loaded.gold);
                    loaded.gem = Mathf.Max(0, loaded.gem);
                    loaded.maxStamina = Mathf.Max(1, loaded.maxStamina > 0 ? loaded.maxStamina : defaultMaxStamina);
                    loaded.stamina = Mathf.Max(0, loaded.stamina);
                    loaded.gachaTickets = Mathf.Max(0, loaded.gachaTickets);
                    if (loaded.clearedLevels == null) loaded.clearedLevels = new System.Collections.Generic.List<int>();
                    _data = loaded;
                    if (enableStaminaRegen)
                    {
                        RefreshStaminaRegenInternal(_data, GetCurrentUnixSeconds(), saveIfChanged: true);
                    }
                    return;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CurrencyManager] Lỗi đọc save JSON, khôi phục mặc định: {ex.Message}");
            }
        }

        _data = CreateDefaultData();
        SaveToStorage();
    }

    private CurrencySaveData CreateDefaultData()
    {
        int cap = Mathf.Max(1, defaultMaxStamina);
        return new CurrencySaveData
        {
            gold = DefaultGold,
            gem = DefaultGem,
            stamina = cap,
            maxStamina = cap,
            lastStaminaRegenUnix = GetCurrentUnixSeconds(),
            highestClearedLevel = 0
        };
    }

    private void SaveToStorage()
    {
        if (_isVolatileTestMode) return;

        string json = JsonUtility.ToJson(_data);
        PlayerPrefs.SetString(DefaultSaveKey, json);
        PlayerPrefs.Save();
    }

    private static long GetCurrentUnixSeconds()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}
