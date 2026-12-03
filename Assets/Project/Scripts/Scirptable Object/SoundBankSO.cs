using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SoundEntry
{
    public AudioId id = AudioId.None;
    public AudioClip[] clips = Array.Empty<AudioClip>();
    [Range(0f, 1.5f)] public float volume = 1f;
    public Vector2 pitchRange = new Vector2(1f, 1f);
    [Min(0f)] public float minIntervalSeconds = 0.04f;
    [Tooltip("0 = phát hết độ dài clip; > 0 để tự cắt & fade các clip dài từ Pixabay/FMOD")]
    [Min(0f)] public float maxDurationSeconds = 0f;
    [Min(0f)] public float fadeOutSeconds = 0.08f;
    public bool isBgm = false;
    public bool loop = false;

    public bool HasValidClip()
    {
        if (clips == null || clips.Length == 0) return false;
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] != null) return true;
        }
        return false;
    }

    public AudioClip PickRandomClip()
    {
        if (clips == null || clips.Length == 0) return null;
        if (clips.Length == 1) return clips[0];

        int start = UnityEngine.Random.Range(0, clips.Length);
        for (int i = 0; i < clips.Length; i++)
        {
            AudioClip c = clips[(start + i) % clips.Length];
            if (c != null) return c;
        }
        return null;
    }

    public float PickPitch(float overridePitch = -1f)
    {
        if (overridePitch > 0f) return Mathf.Clamp(overridePitch, 0.5f, 2f);
        float minP = Mathf.Min(pitchRange.x, pitchRange.y);
        float maxP = Mathf.Max(pitchRange.x, pitchRange.y);
        if (minP <= 0f) minP = 1f;
        if (maxP <= 0f) maxP = 1f;
        return Mathf.Approximately(minP, maxP) ? minP : UnityEngine.Random.Range(minP, maxP);
    }
}

/// <summary>
/// Kho âm thanh trung tâm ánh xạ AudioId -> AudioClip.
/// Hỗ trợ trống clip hoàn toàn an toàn để bổ sung dần âm thanh mà không làm gián đoạn game.
/// </summary>
[CreateAssetMenu(fileName = "SoundBank", menuName = "ScriptableObjects/SoundBankSO")]
public class SoundBankSO : ScriptableObject
{
    [SerializeField] private List<SoundEntry> entries = new List<SoundEntry>();

    private Dictionary<AudioId, SoundEntry> _lookup;

    public IReadOnlyList<SoundEntry> Entries => entries;

    private void OnEnable()
    {
        RebuildLookup();
    }

    public void RebuildLookup()
    {
        _lookup = new Dictionary<AudioId, SoundEntry>(64);
        if (entries == null) return;

        for (int i = 0; i < entries.Count; i++)
        {
            SoundEntry entry = entries[i];
            if (entry != null && entry.id != AudioId.None && !_lookup.ContainsKey(entry.id))
            {
                _lookup.Add(entry.id, entry);
            }
        }
    }

    public bool TryGetEntry(AudioId id, out SoundEntry entry)
    {
        if (id == AudioId.None)
        {
            entry = null;
            return false;
        }

        if (_lookup == null) RebuildLookup();
        return _lookup.TryGetValue(id, out entry) && entry != null;
    }

    public void PopulateMissingAudioIds()
    {
        if (entries == null) entries = new List<SoundEntry>();

        var existing = new HashSet<AudioId>();
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i] != null) existing.Add(entries[i].id);
        }

        Array allIds = Enum.GetValues(typeof(AudioId));
        for (int i = 0; i < allIds.Length; i++)
        {
            AudioId id = (AudioId)allIds.GetValue(i);
            if (id == AudioId.None || existing.Contains(id)) continue;

            bool isBgm = id == AudioId.BGM_Home || id == AudioId.BGM_Combat_Normal ||
                         id == AudioId.BGM_Combat_Boss || id == AudioId.BGM_Discovery;
            bool isJingle = id == AudioId.Jingle_Win || id == AudioId.Jingle_Lose;
            bool isMatchStone = id == AudioId.Stone_Match_Fire || id == AudioId.Stone_Match_Ice ||
                                id == AudioId.Stone_Match_Metal || id == AudioId.Stone_Match_Wood ||
                                id == AudioId.Stone_Match_Earth;

            float interval = isBgm ? 0f : (id == AudioId.Skill_Ice_Break ? 0.12f : (isMatchStone ? 0.06f : 0.04f));

            entries.Add(new SoundEntry
            {
                id = id,
                clips = Array.Empty<AudioClip>(),
                volume = 1f,
                pitchRange = (isBgm || isJingle) ? Vector2.one : new Vector2(0.96f, 1.04f),
                minIntervalSeconds = interval,
                maxDurationSeconds = 0f,
                fadeOutSeconds = 0.08f,
                isBgm = isBgm,
                loop = isBgm
            });
        }

        entries.Sort((a, b) => ((int)(a != null ? a.id : 0)).CompareTo((int)(b != null ? b.id : 0)));
        RebuildLookup();
    }

    public void SetEntriesForTest(List<SoundEntry> testEntries)
    {
        entries = testEntries ?? new List<SoundEntry>();
        RebuildLookup();
    }
}
