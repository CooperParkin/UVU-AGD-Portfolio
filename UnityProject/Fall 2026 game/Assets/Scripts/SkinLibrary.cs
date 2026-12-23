using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The list of character skins, stored as an asset so it persists.
///
/// Create it with: right-click in the Project window > Create > Rhythm >
/// Skin Library. Then add an element for each skin: type its name and drag
/// its material on.
///
/// ELEMENT 0 IS THE STANDARD SKIN. It's what new players start with, it's
/// always owned, and its material must be the one the character already uses
/// (that's how SkinApplier knows which material to swap).
///
/// Purchases are saved under each skin's Save Id, which fills itself in, so
/// skins can be renamed and reordered freely. Only element 0 has to stay put.
/// </summary>
[CreateAssetMenu(fileName = "SkinLibrary", menuName = "Rhythm/Skin Library")]
public class SkinLibrary : ScriptableObject
{
    [Serializable]
    public class SkinEntry
    {
        [Tooltip("Name shown to the player. Safe to change at any time.")]
        public string skinName = "New Skin";
        [Tooltip("What this skin is saved under on players' devices. Filled in by itself. Don't change it after release, or players lose it. Renaming the skin is fine.")]
        public string saveId;
        [Tooltip("The material the character wears with this skin.")]
        public Material material;

        [Header("Unlocking")]
        [Tooltip("If ticked, the player must buy this skin with coins. If not ticked, it's owned automatically. Ignored for element 0, which is always owned.")]
        public bool costsCoins = true;
        [Tooltip("How many coins the skin costs. Only used when Costs Coins is ticked.")]
        [Min(0)] public int coinPrice = 100;

        /// <summary>What to save this skin's data under. Survives renaming the skin.</summary>
        public string SaveKey => string.IsNullOrEmpty(saveId) ? skinName : saveId;
    }

    [Tooltip("Element 0 is the standard skin every player starts with. Its material must be the one already on the character.")]
    [SerializeField] private List<SkinEntry> skins = new List<SkinEntry>();

    public IReadOnlyList<SkinEntry> Skins => skins;
    public int Count => skins.Count;
    public SkinEntry Standard => Get(0);

    public SkinEntry Get(int index)
    {
        if (skins.Count == 0) return null;

        return skins[Mathf.Clamp(index, 0, skins.Count - 1)];
    }

    /// <summary>The position of the skin saved under this key, or -1 if there isn't one.</summary>
    public int IndexOf(string saveKey)
    {
        for (int i = 0; i < skins.Count; i++)
        {
            if (skins[i] != null && skins[i].SaveKey == saveKey) return i;
        }
        return -1;
    }

    private void OnValidate()
    {
        bool changed = false;
        HashSet<string> usedIds = new HashSet<string>();

        foreach (SkinEntry skin in skins)
        {
            if (skin == null) continue;

            string id = SaveId.Resolve(skin.saveId, skin.skinName, usedIds);
            if (id != skin.saveId)
            {
                skin.saveId = id;
                changed = true;
            }
        }

#if UNITY_EDITOR
        if (changed)
        {
            // So the new IDs are written to the asset on the next save.
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
