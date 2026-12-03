using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class AvatarDefinition
{
    public string avatarId;
    public string displayName;
    public Sprite avatarSprite;
    public bool unlockedByDefault = true;
}

/// <summary>
/// Cơ sở dữ liệu các Avatar người chơi phục vụ đồng bộ ngoài HUD và mở rộng tính năng chọn Avatar về sau.
/// </summary>
[CreateAssetMenu(fileName = "AvatarDatabase", menuName = "ScriptableObjects/AvatarDatabaseSO")]
public class AvatarDatabaseSO : ScriptableObject
{
    [SerializeField] private string defaultAvatarId = "avatar_default";
    [SerializeField] private List<AvatarDefinition> avatars = new List<AvatarDefinition>();

    public string DefaultAvatarId => defaultAvatarId;
    public IReadOnlyList<AvatarDefinition> Avatars => avatars;

    public void Configure(string defaultId, List<AvatarDefinition> items)
    {
        defaultAvatarId = string.IsNullOrEmpty(defaultId) ? "avatar_default" : defaultId;
        avatars = items ?? new List<AvatarDefinition>();
    }

    public AvatarDefinition GetById(string avatarId)
    {
        if (avatars == null || avatars.Count == 0) return null;

        if (!string.IsNullOrEmpty(avatarId))
        {
            for (int i = 0; i < avatars.Count; i++)
            {
                if (avatars[i] != null && avatars[i].avatarId == avatarId)
                {
                    return avatars[i];
                }
            }
        }

        for (int i = 0; i < avatars.Count; i++)
        {
            if (avatars[i] != null && avatars[i].avatarId == defaultAvatarId)
            {
                return avatars[i];
            }
        }

        return avatars[0];
    }

    public Sprite GetSprite(string avatarId)
    {
        return GetById(avatarId)?.avatarSprite;
    }
}
