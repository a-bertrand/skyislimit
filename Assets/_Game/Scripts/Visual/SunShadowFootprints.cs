using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Opaque ground-contact pixels baked from cliff sprites in the editor.</summary>
public sealed class SunShadowFootprints : ScriptableObject
{
    [Serializable]
    public sealed class Profile
    {
        public Sprite sprite;
        public int height;
        public int[] bottom;
        public int[] top;
    }
    public Profile[] profiles = Array.Empty<Profile>();
    Dictionary<Sprite, Profile> lookup;
    public Profile Find(Sprite sprite)
    {
        if (lookup == null)
        {
            lookup = new Dictionary<Sprite, Profile>();
            foreach (var profile in profiles)
                if (profile.sprite != null) lookup[profile.sprite] = profile;
        }
        return lookup.TryGetValue(sprite, out var found) ? found : null;
    }
    void OnEnable() => lookup = null;
    void OnValidate() => lookup = null;
    public void Replace(Profile[] values) { profiles = values; lookup = null; }
}
