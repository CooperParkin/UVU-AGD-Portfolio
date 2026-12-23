using System;
using UnityEngine;

/// <summary>
/// Which skins the player owns and which one they're wearing, stored in
/// PlayerPrefs so both persist between runs of the game. No scene object
/// needed.
///
/// Buying uses the scene's CoinManager, so one must exist in the scene.
/// </summary>
public static class PlayerSkins
{
    private const string OwnedKeyPrefix = "SkinOwned_";
    private const string SelectedKey = "SelectedSkin";

    /// <summary>Fired when the worn skin may have changed, so characters should put it on.</summary>
    public static event Action OnSelectionChanged;

    /// <summary>Fired when a skin should be shown on characters without being worn or saved (scrolling the skin menu).</summary>
    public static event Action<SkinLibrary.SkinEntry> OnPreview;

    public static bool IsOwned(SkinLibrary library, SkinLibrary.SkinEntry skin)
    {
        if (library == null || skin == null) return false;
        if (skin == library.Standard || !skin.costsCoins) return true;

        return PlayerPrefs.GetInt(OwnedKeyPrefix + skin.SaveKey, 0) == 1;
    }

    public static bool CanAfford(SkinLibrary.SkinEntry skin)
    {
        return skin != null
            && CoinManager.Instance != null
            && CoinManager.Instance.TotalCoins >= skin.coinPrice;
    }

    /// <summary>
    /// Buys the skin if it's locked and the player has enough coins. Returns
    /// true only if the purchase happened. Nothing is taken if it fails.
    /// </summary>
    public static bool TryPurchase(SkinLibrary library, SkinLibrary.SkinEntry skin)
    {
        if (library == null || skin == null || IsOwned(library, skin)) return false;

        if (CoinManager.Instance == null)
        {
            Debug.LogWarning("PlayerSkins: no CoinManager found in the scene, so the skin can't be bought.");
            return false;
        }

        if (!CanAfford(skin)) return false;

        // Marked as owned first, because spending the coins announces the new
        // total and the menu redraws right then.
        PlayerPrefs.SetInt(OwnedKeyPrefix + skin.SaveKey, 1);
        CoinManager.Instance.AddCoins(-skin.coinPrice);
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>
    /// The position in the library of the skin being worn. Falls back to the
    /// standard skin if nothing was ever chosen, or if the chosen skin has
    /// been removed or isn't owned any more.
    /// </summary>
    public static int GetSelectedIndex(SkinLibrary library)
    {
        if (library == null) return 0;

        int index = library.IndexOf(PlayerPrefs.GetString(SelectedKey, ""));
        return index >= 0 && IsOwned(library, library.Get(index)) ? index : 0;
    }

    /// <summary>Wears this skin from now on, and saves the choice. Does nothing if it isn't owned.</summary>
    public static void Select(SkinLibrary library, SkinLibrary.SkinEntry skin)
    {
        if (!IsOwned(library, skin)) return;

        PlayerPrefs.SetString(SelectedKey, skin.SaveKey);
        PlayerPrefs.Save();
        OnSelectionChanged?.Invoke();
    }

    public static void Preview(SkinLibrary.SkinEntry skin)
    {
        OnPreview?.Invoke(skin);
    }

    /// <summary>Puts every character back in the worn skin. Call to end a preview, or after the save data changes.</summary>
    public static void Refresh()
    {
        OnSelectionChanged?.Invoke();
    }
}
