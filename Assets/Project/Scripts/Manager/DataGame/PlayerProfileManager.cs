using System;
using UnityEngine;

[Serializable]
public class PlayerProfileSaveData
{
    public string playerName = "Pháp Sư Capy";
    public string selectedAvatarId = "avatar_default";
}

/// <summary>
/// Quản lý hồ sơ người chơi (Avatar, Tên hiển thị) lưu bền vững qua PlayerPrefs.
/// Sẵn sàng mở rộng giao diện đổi Avatar về sau mà không làm xáo trộn hệ thống Settings/HUD.
/// </summary>
public class PlayerProfileManager : MonoBehaviour
{
    public const string DefaultSaveKey = "CAPY_PLAYER_PROFILE_V1";
    public const string AvatarDatabaseResourcePath = "Database/AvatarDatabase";

    private static PlayerProfileManager _instance;
    public static bool HasInstance => _instance != null;
    public static PlayerProfileManager Instance => _instance != null ? _instance : EnsureRuntimeInstance();

    [SerializeField] private AvatarDatabaseSO avatarDatabase;

    private PlayerProfileSaveData _data = new PlayerProfileSaveData();
    private bool _isInitialized;
    private bool _isVolatileTestMode;

    public string PlayerName => EnsureInitialized().playerName;
    public string SelectedAvatarId => EnsureInitialized().selectedAvatarId;
    public AvatarDatabaseSO AvatarDatabase => EnsureAvatarDatabase();

    public event Action<Sprite> OnAvatarChanged;
    public event Action<string> OnPlayerNameChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _instance = null;
    }

    private static PlayerProfileManager EnsureRuntimeInstance()
    {
        if (!Application.isPlaying) return null;
        if (_instance != null) return _instance;

        PlayerProfileManager existing = FindFirstObjectByType<PlayerProfileManager>(FindObjectsInactive.Include);
        if (existing != null)
        {
            existing.InitializeSingletonIfNeeded();
            existing.EnsureInitialized();
            return _instance;
        }

        GameObject host = GameDataManager.HasInstance
            ? GameDataManager.Instance.gameObject
            : new GameObject(nameof(PlayerProfileManager));

        PlayerProfileManager mgr = host.GetComponent<PlayerProfileManager>();
        if (mgr == null) mgr = host.AddComponent<PlayerProfileManager>();
        mgr.InitializeSingletonIfNeeded();
        mgr.EnsureInitialized();
        return _instance;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            if (gameObject.GetComponent<GameDataManager>() == null) Destroy(gameObject);
            else Destroy(this);
            return;
        }

        InitializeSingletonIfNeeded();
        if (Application.isPlaying) EnsureInitialized();
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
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

    public PlayerProfileSaveData EnsureInitialized()
    {
        if (_isInitialized) return _data;
        _isInitialized = true;
        EnsureAvatarDatabase();
        LoadFromStorage();
        return _data;
    }

    public void ConfigureForTest(AvatarDatabaseSO db, string avatarId = "avatar_default", string playerName = "Pháp Sư Capy")
    {
        _instance = this;
        _isVolatileTestMode = true;
        _isInitialized = true;
        avatarDatabase = db;
        _data = new PlayerProfileSaveData
        {
            playerName = string.IsNullOrEmpty(playerName) ? "Pháp Sư Capy" : playerName,
            selectedAvatarId = string.IsNullOrEmpty(avatarId) ? (db != null ? db.DefaultAvatarId : "avatar_default") : avatarId
        };
    }

    public Sprite GetCurrentAvatarSprite()
    {
        var d = EnsureInitialized();
        AvatarDatabaseSO db = EnsureAvatarDatabase();
        return db != null ? db.GetSprite(d.selectedAvatarId) : null;
    }

    public bool SelectAvatar(string avatarId)
    {
        if (string.IsNullOrEmpty(avatarId)) return false;
        var d = EnsureInitialized();
        AvatarDatabaseSO db = EnsureAvatarDatabase();
        if (db != null)
        {
            AvatarDefinition def = db.GetById(avatarId);
            if (def == null || def.avatarId != avatarId) return false;
        }

        d.selectedAvatarId = avatarId;
        SaveToStorage();
        OnAvatarChanged?.Invoke(GetCurrentAvatarSprite());
        return true;
    }

    public void SetPlayerName(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName)) return;
        var d = EnsureInitialized();
        d.playerName = newName.Trim();
        SaveToStorage();
        OnPlayerNameChanged?.Invoke(d.playerName);
    }

    private AvatarDatabaseSO EnsureAvatarDatabase()
    {
        if (avatarDatabase == null)
        {
            avatarDatabase = Resources.Load<AvatarDatabaseSO>(AvatarDatabaseResourcePath);
        }
        return avatarDatabase;
    }

    private void LoadFromStorage()
    {
        if (_isVolatileTestMode) return;
        string json = PlayerPrefs.GetString(DefaultSaveKey, string.Empty);
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                PlayerProfileSaveData loaded = JsonUtility.FromJson<PlayerProfileSaveData>(json);
                if (loaded != null)
                {
                    if (string.IsNullOrEmpty(loaded.playerName)) loaded.playerName = "Pháp Sư Capy";
                    if (string.IsNullOrEmpty(loaded.selectedAvatarId))
                    {
                        loaded.selectedAvatarId = avatarDatabase != null ? avatarDatabase.DefaultAvatarId : "avatar_default";
                    }
                    _data = loaded;
                    return;
                }
            }
            catch
            {
                // Fallback default below
            }
        }

        _data = new PlayerProfileSaveData
        {
            playerName = "Pháp Sư Capy",
            selectedAvatarId = avatarDatabase != null ? avatarDatabase.DefaultAvatarId : "avatar_default"
        };
        SaveToStorage();
    }

    private void SaveToStorage()
    {
        if (_isVolatileTestMode) return;
        PlayerPrefs.SetString(DefaultSaveKey, JsonUtility.ToJson(_data));
        PlayerPrefs.Save();
    }
}
