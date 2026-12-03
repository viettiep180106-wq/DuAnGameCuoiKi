using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>
/// Quản lý âm thanh tập trung toàn game (DontDestroyOnLoad):
/// - Kết nối MainAudioMixer + PlayerPrefs ("BGM_Volume", "SFX_Volume") + SettingsPopup.
/// - 2 kênh BGM Crossfade theo Time.unscaledDeltaTime (hỗ trợ override BGM theo từng Hồi).
/// - Pool AudioSource cho SFX kèm chống dội tiếng (cooldown) và an toàn tuyệt đối khi SoundBank chưa gán AudioClip.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public const string SoundBankResourcePath = "Database/SoundBank";
    public const string BgmVolumeKey = "BGM_Volume";
    public const string SfxVolumeKey = "SFX_Volume";
    public const string MixerBgmParam = "BGMVolume";
    public const string MixerSfxParam = "SFXVolume";

    private static AudioManager _instance;
    public static bool HasInstance => _instance != null;
    public static AudioManager Instance => _instance != null ? _instance : EnsureRuntimeInstance();

    [Header("Audio Assets & Mixer")]
    [SerializeField] private SoundBankSO soundBank;
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private AudioMixerGroup bgmMixerGroup;
    [SerializeField] private AudioMixerGroup sfxMixerGroup;

    [Header("Playback Config")]
    [SerializeField] private int sfxPoolSize = 12;
    [SerializeField] private float defaultBgmCrossfadeSeconds = 0.85f;
    [SerializeField] private bool autoPlaySceneBgm = true;

    private AudioSource _bgmSourceA;
    private AudioSource _bgmSourceB;
    private bool _usingSourceAAsPrimary = true;
    private AudioClip _currentBgmClip;
    private float _bgmFadeElapsed;
    private float _bgmFadeDuration;
    private float _bgmTargetEntryVolume = 1f;
    private float _bgmOutgoingEntryVolume = 1f;
    private bool _isCrossfading;

    private struct TimedSfxPlayback
    {
        public AudioSource source;
        public float elapsed;
        public float maxDuration;
        public float fadeOutSeconds;
        public float baseVolume;
    }

    private readonly List<AudioSource> _sfxPool = new List<AudioSource>(16);
    private readonly List<TimedSfxPlayback> _timedSfx = new List<TimedSfxPlayback>(8);
    private int _sfxNextIndex;
    private AudioSource _activeStingerSource;
    private readonly Dictionary<AudioId, float> _lastPlayedTime = new Dictionary<AudioId, float>(64);

    private float _bgmVolume = 0.8f;
    private float _sfxVolume = 1.0f;
    private bool _isInitialized;

    public float BgmVolume => _bgmVolume;
    public float SfxVolume => _sfxVolume;
    public SoundBankSO SoundBank => soundBank;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _instance = null;
    }

    private static AudioManager EnsureRuntimeInstance()
    {
        if (!Application.isPlaying) return null;
        if (_instance != null) return _instance;

        AudioManager existing = FindFirstObjectByType<AudioManager>(FindObjectsInactive.Include);
        if (existing != null)
        {
            existing.InitializeIfNeeded();
            return _instance;
        }

        GameObject host = GameDataManager.HasInstance
            ? GameDataManager.Instance.gameObject
            : new GameObject(nameof(AudioManager));

        AudioManager mgr = host.GetComponent<AudioManager>();
        if (mgr == null) mgr = host.AddComponent<AudioManager>();
        mgr.InitializeIfNeeded();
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

        InitializeIfNeeded();
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
        if (_instance == this) _instance = null;
    }

    private void SubscribeEvents()
    {
        SettingsPopup.OnBgmVolumeChanged -= SetBgmVolume;
        SettingsPopup.OnBgmVolumeChanged += SetBgmVolume;
        SettingsPopup.OnSfxVolumeChanged -= SetSfxVolume;
        SettingsPopup.OnSfxVolumeChanged += SetSfxVolume;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void UnsubscribeEvents()
    {
        SettingsPopup.OnBgmVolumeChanged -= SetBgmVolume;
        SettingsPopup.OnSfxVolumeChanged -= SetSfxVolume;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void InitializeIfNeeded()
    {
        if (_instance == null)
        {
            _instance = this;
            if (Application.isPlaying && transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
        }

        if (_isInitialized) return;
        _isInitialized = true;

        SubscribeEvents();

        if (soundBank == null)
        {
            soundBank = Resources.Load<SoundBankSO>(SoundBankResourcePath);
        }

        SetupAudioSources();
        LoadSavedVolumes();

        if (autoPlaySceneBgm && Application.isPlaying)
        {
            PlaySceneDefaultBgm(SceneManager.GetActiveScene().name);
        }
    }

    public void ConfigureForTest(SoundBankSO customBank, AudioMixer mixer = null)
    {
        _instance = this;
        soundBank = customBank;
        audioMixer = mixer;
        autoPlaySceneBgm = false;
        InitializeIfNeeded();
    }

    private void SetupAudioSources()
    {
        if (_bgmSourceA == null) _bgmSourceA = CreateAudioSource(true, bgmMixerGroup);
        if (_bgmSourceB == null) _bgmSourceB = CreateAudioSource(true, bgmMixerGroup);

        int poolCount = Mathf.Clamp(sfxPoolSize, 4, 24);
        while (_sfxPool.Count < poolCount)
        {
            _sfxPool.Add(CreateAudioSource(false, sfxMixerGroup));
        }
    }

    private AudioSource CreateAudioSource(bool loop, AudioMixerGroup group)
    {
        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        src.outputAudioMixerGroup = group;
        return src;
    }

    private void LoadSavedVolumes()
    {
        SetBgmVolume(PlayerPrefs.GetFloat(BgmVolumeKey, 0.8f));
        SetSfxVolume(PlayerPrefs.GetFloat(SfxVolumeKey, 1.0f));
    }

    private void Update()
    {
        UpdateBgmCrossfade();
        UpdateTimedSfx();
    }

    private void UpdateBgmCrossfade()
    {
        if (!_isCrossfading || _bgmSourceA == null || _bgmSourceB == null) return;

        _bgmFadeElapsed += Time.unscaledDeltaTime;
        float t = _bgmFadeDuration > 0f ? Mathf.Clamp01(_bgmFadeElapsed / _bgmFadeDuration) : 1f;

        AudioSource incoming = _usingSourceAAsPrimary ? _bgmSourceA : _bgmSourceB;
        AudioSource outgoing = _usingSourceAAsPrimary ? _bgmSourceB : _bgmSourceA;

        float bgmScale = audioMixer != null ? 1f : _bgmVolume;
        incoming.volume = Mathf.Lerp(0f, _bgmTargetEntryVolume * bgmScale, t);
        outgoing.volume = Mathf.Lerp(_bgmOutgoingEntryVolume * bgmScale, 0f, t);

        if (t >= 1f)
        {
            outgoing.Stop();
            outgoing.clip = null;
            _isCrossfading = false;
        }
    }

    private void UpdateTimedSfx()
    {
        for (int i = _timedSfx.Count - 1; i >= 0; i--)
        {
            TimedSfxPlayback item = _timedSfx[i];
            if (item.source == null || !item.source.isPlaying)
            {
                _timedSfx.RemoveAt(i);
                continue;
            }

            item.elapsed += Time.unscaledDeltaTime;
            float fade = Mathf.Clamp(item.fadeOutSeconds, 0f, item.maxDuration);
            float fadeStart = Mathf.Max(0f, item.maxDuration - fade);

            if (item.elapsed >= item.maxDuration)
            {
                item.source.Stop();
                item.source.clip = null;
                _timedSfx.RemoveAt(i);
                continue;
            }

            if (fade > 0.001f && item.elapsed >= fadeStart)
            {
                float t = Mathf.Clamp01((item.elapsed - fadeStart) / fade);
                item.source.volume = Mathf.Lerp(item.baseVolume, 0f, t);
            }

            _timedSfx[i] = item;
        }
    }

    public void SetBgmVolume(float linear01)
    {
        _bgmVolume = Mathf.Clamp01(linear01);
        ApplyMixerParameter(MixerBgmParam, _bgmVolume);

        if (!_isCrossfading && audioMixer == null)
        {
            AudioSource active = _usingSourceAAsPrimary ? _bgmSourceA : _bgmSourceB;
            if (active != null && active.isPlaying)
            {
                active.volume = _bgmTargetEntryVolume * _bgmVolume;
            }
        }
    }

    public void SetSfxVolume(float linear01)
    {
        _sfxVolume = Mathf.Clamp01(linear01);
        ApplyMixerParameter(MixerSfxParam, _sfxVolume);
    }

    private void ApplyMixerParameter(string paramName, float linear01)
    {
        if (audioMixer == null || string.IsNullOrEmpty(paramName)) return;
        float db = linear01 <= 0.0001f ? -80f : Mathf.Log10(linear01) * 20f;
        audioMixer.SetFloat(paramName, db);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!autoPlaySceneBgm || !Application.isPlaying) return;
        PlaySceneDefaultBgm(scene.name);
    }

    public void PlaySceneDefaultBgm(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        if (sceneName == "HomeScene")
        {
            AudioClip chapterOverride = GameDataManager.HasInstance
                ? GameDataManager.Instance.GetCurrentChapterInfo().homeBgmOverride
                : null;
            if (chapterOverride != null) PlayBgmClip(chapterOverride, 1f);
            else PlayBgm(AudioId.BGM_Home);
        }
        else if (sceneName == "MainScene")
        {
            AudioClip chapterOverride = GameDataManager.HasInstance
                ? GameDataManager.Instance.GetCurrentChapterInfo().combatBgmOverride
                : null;
            if (chapterOverride != null) PlayBgmClip(chapterOverride, 1f);
            else PlayBgm(AudioId.BGM_Combat_Normal);
        }
    }

    public void PlayBgm(AudioId id, float crossfadeDuration = -1f)
    {
        if (soundBank == null || !soundBank.TryGetEntry(id, out SoundEntry entry)) return;
        AudioClip clip = entry.PickRandomClip();
        if (clip == null) return; // An toàn: chưa gắn file AudioClip -> bỏ qua im lặng

        PlayBgmClip(clip, entry.volume, crossfadeDuration);
    }

    public void PlayBgmClip(AudioClip clip, float entryVolume = 1f, float crossfadeDuration = -1f)
    {
        if (clip == null || _bgmSourceA == null || _bgmSourceB == null) return;
        if (_currentBgmClip == clip)
        {
            AudioSource cur = _usingSourceAAsPrimary ? _bgmSourceA : _bgmSourceB;
            if (cur.isPlaying) return;
        }

        float fadeTime = crossfadeDuration >= 0f ? crossfadeDuration : defaultBgmCrossfadeSeconds;
        float clampedEntryVol = Mathf.Clamp(entryVolume, 0f, 1.5f);

        _usingSourceAAsPrimary = !_usingSourceAAsPrimary;
        AudioSource incoming = _usingSourceAAsPrimary ? _bgmSourceA : _bgmSourceB;
        AudioSource outgoing = _usingSourceAAsPrimary ? _bgmSourceB : _bgmSourceA;

        _currentBgmClip = clip;
        _bgmOutgoingEntryVolume = _bgmTargetEntryVolume;
        _bgmTargetEntryVolume = clampedEntryVol;

        incoming.clip = clip;
        incoming.loop = true;

        float bgmScale = audioMixer != null ? 1f : _bgmVolume;
        if (fadeTime <= 0.01f || !outgoing.isPlaying)
        {
            outgoing.Stop();
            outgoing.clip = null;
            incoming.volume = clampedEntryVol * bgmScale;
            incoming.Play();
            _isCrossfading = false;
        }
        else
        {
            incoming.volume = 0f;
            incoming.Play();
            _bgmFadeElapsed = 0f;
            _bgmFadeDuration = fadeTime;
            _isCrossfading = true;
        }
    }

    public void StopBgm(float fadeOutSeconds = 0.4f)
    {
        _currentBgmClip = null;
        if (_bgmSourceA == null || _bgmSourceB == null) return;

        _bgmSourceA.Stop();
        _bgmSourceB.Stop();
        _isCrossfading = false;
    }

    public bool HasClip(AudioId id)
    {
        return id != AudioId.None && soundBank != null && soundBank.TryGetEntry(id, out SoundEntry entry) && entry.HasValidClip();
    }

    public void PlaySfx(AudioId id, float volumeMultiplier = 1f, float pitchOverride = -1f)
    {
        PlaySfxInternal(id, volumeMultiplier, pitchOverride, trackAsStinger: false);
    }

    public void PlayStinger(AudioId id, bool stopBgm = true)
    {
        if (stopBgm) StopBgm(0.15f);
        StopStingers();
        PlaySfxInternal(id, 1f, -1f, trackAsStinger: true);
    }

    public void StopStingers(float fadeOutSeconds = 0.15f)
    {
        if (_activeStingerSource == null) return;

        if (fadeOutSeconds <= 0.01f || !_activeStingerSource.isPlaying)
        {
            ClearTimedEntry(_activeStingerSource);
            _activeStingerSource.Stop();
            _activeStingerSource.clip = null;
            _activeStingerSource = null;
            return;
        }

        RegisterTimedSfx(_activeStingerSource, fadeOutSeconds, fadeOutSeconds, _activeStingerSource.volume);
        _activeStingerSource = null;
    }

    private void PlaySfxInternal(AudioId id, float volumeMultiplier, float pitchOverride, bool trackAsStinger)
    {
        if (id == AudioId.None || soundBank == null) return;
        if (!soundBank.TryGetEntry(id, out SoundEntry entry)) return;

        AudioClip clip = entry.PickRandomClip();
        if (clip == null) return; // An toàn: chưa có clip thì không lỗi

        if (entry.minIntervalSeconds > 0f && _lastPlayedTime.TryGetValue(id, out float lastTime))
        {
            if (Time.unscaledTime - lastTime < entry.minIntervalSeconds)
            {
                return;
            }
        }
        _lastPlayedTime[id] = Time.unscaledTime;

        AudioSource src = AcquireSfxSource();
        if (src == null) return;

        ClearTimedEntry(src);
        float sfxScale = audioMixer != null ? 1f : _sfxVolume;
        float finalVolume = Mathf.Clamp01(entry.volume * Mathf.Max(0f, volumeMultiplier) * sfxScale);

        src.clip = clip;
        src.pitch = entry.PickPitch(pitchOverride);
        src.volume = finalVolume;
        src.loop = false;
        src.Play();

        if (trackAsStinger)
        {
            _activeStingerSource = src;
        }
        if (entry.maxDurationSeconds > 0.01f)
        {
            RegisterTimedSfx(src, entry.maxDurationSeconds, entry.fadeOutSeconds, finalVolume);
        }
    }

    private void RegisterTimedSfx(AudioSource source, float maxDuration, float fadeOut, float baseVolume)
    {
        ClearTimedEntry(source);
        _timedSfx.Add(new TimedSfxPlayback
        {
            source = source,
            elapsed = 0f,
            maxDuration = maxDuration,
            fadeOutSeconds = Mathf.Clamp(fadeOut, 0f, maxDuration),
            baseVolume = baseVolume
        });
    }

    private void ClearTimedEntry(AudioSource source)
    {
        for (int i = _timedSfx.Count - 1; i >= 0; i--)
        {
            if (_timedSfx[i].source == source)
            {
                _timedSfx.RemoveAt(i);
            }
        }
    }

    private AudioSource AcquireSfxSource()
    {
        if (_sfxPool.Count == 0) return null;

        for (int i = 0; i < _sfxPool.Count; i++)
        {
            int idx = (_sfxNextIndex + i) % _sfxPool.Count;
            if (!_sfxPool[idx].isPlaying)
            {
                _sfxNextIndex = (idx + 1) % _sfxPool.Count;
                return _sfxPool[idx];
            }
        }

        AudioSource fallback = _sfxPool[_sfxNextIndex];
        _sfxNextIndex = (_sfxNextIndex + 1) % _sfxPool.Count;
        return fallback;
    }
}
