using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dresses a character in the player's chosen skin. Put one on the
/// character's top object in every scene where it appears (main menu, level,
/// tutorial and so on) and assign the Skin Library. Nothing else to set up.
///
/// It finds every part of the character, in this object and its children,
/// that uses the standard skin's material (element 0 in the library), and
/// swaps just those. Parts with other materials are left alone.
///
/// In the main menu it also follows the skin menu live while scrolling.
/// </summary>
public class SkinApplier : MonoBehaviour
{
    [SerializeField] private SkinLibrary library;

    // One material slot on one renderer that wears the skin.
    private struct Slot
    {
        public Renderer renderer;
        public int index;
    }

    private readonly List<Slot> slots = new List<Slot>();

    private void Awake()
    {
        FindSlots();
    }

    private void OnEnable()
    {
        PlayerSkins.OnSelectionChanged += WearSelected;
        PlayerSkins.OnPreview += Wear;
        WearSelected();
    }

    private void OnDisable()
    {
        PlayerSkins.OnSelectionChanged -= WearSelected;
        PlayerSkins.OnPreview -= Wear;
    }

    // Done once, while the character still has its original materials on.
    private void FindSlots()
    {
        SkinLibrary.SkinEntry standard = library != null ? library.Standard : null;
        if (standard == null || standard.material == null)
        {
            Debug.LogWarning($"SkinApplier on '{name}': no Skin Library assigned, or its element 0 has no material.", this);
            return;
        }

        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = r.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == standard.material)
                {
                    slots.Add(new Slot { renderer = r, index = i });
                }
            }
        }

        if (slots.Count == 0)
        {
            Debug.LogWarning($"SkinApplier on '{name}': nothing here uses '{standard.material.name}', the standard skin's material, so skins won't show. Element 0's material must be the one already on the character.", this);
        }
    }

    private void WearSelected()
    {
        if (library == null) return;
        Wear(library.Get(PlayerSkins.GetSelectedIndex(library)));
    }

    private void Wear(SkinLibrary.SkinEntry skin)
    {
        if (skin == null) return;

        if (skin.material == null)
        {
            Debug.LogWarning($"SkinApplier: the skin '{skin.skinName}' has no material assigned in the Skin Library.", this);
            return;
        }

        foreach (Slot slot in slots)
        {
            if (slot.renderer == null) continue;

            // sharedMaterials returns a copy, so it has to be assigned back.
            // Shared, so no extra copies of the material are created.
            Material[] materials = slot.renderer.sharedMaterials;
            materials[slot.index] = skin.material;
            slot.renderer.sharedMaterials = materials;
        }
    }
}
