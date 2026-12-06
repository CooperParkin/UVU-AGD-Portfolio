#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor-only developer tool for the saved coin total.
///
/// Put this in a folder named "Editor" (for example Assets/Editor/). Unity
/// never includes Editor folders in a build, and the whole file is also
/// wrapped in #if UNITY_EDITOR, so the player can't reach any of this.
///
/// Menu bar: Tools > Coins > Set To 10,000  /  Set To 0
/// Works in or out of Play mode. In Play mode the on-screen coin displays
/// update immediately; otherwise the new total is just saved.
/// </summary>
public static class CoinDevTools
{
    // Same key CoinManager saves under.
    private const string TotalCoinsKey = "CoinManager_TotalCoins";

    [MenuItem("Tools/Coins/Set To 10,000")]
    private static void SetTo10000()
    {
        SetCoins(10000);
    }

    [MenuItem("Tools/Coins/Set To 0")]
    private static void SetTo0()
    {
        SetCoins(0);
    }

    private static void SetCoins(int amount)
    {
        PlayerPrefs.SetInt(TotalCoinsKey, amount);
        PlayerPrefs.Save();

        // If the game is running, make the live coin total and any displays
        // pick up the change right away.
        if (Application.isPlaying && CoinManager.Instance != null)
        {
            CoinManager.Instance.ReloadFromSave();
        }

        Debug.Log($"Coins set to {amount:N0}.");
    }
}
#endif