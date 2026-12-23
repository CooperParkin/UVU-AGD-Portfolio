using UnityEngine;

/// <summary>
/// Which songs the player owns, stored in PlayerPrefs per song (keyed by the
/// song's Save Id, the same way SongHighScores works, so renaming a song
/// doesn't lose the purchase).
///
/// A song that doesn't have "Costs Coins" ticked in the Song Library is
/// always owned, with nothing stored. A song that does cost coins is owned
/// only once it has been bought. Ticking "Costs Coins" on a song players
/// could previously play makes it locked from then on, until bought.
///
/// Buying uses the scene's CoinManager, so one must exist in the scene.
/// </summary>
public static class SongOwnership
{
    private const string KeyPrefix = "SongOwned_";

    private static string KeyFor(string saveKey)
    {
        return KeyPrefix + saveKey;
    }

    public static bool IsOwned(SongLibrary.SongEntry song)
    {
        if (song == null) return false;
        if (!song.costsCoins) return true;

        return PlayerPrefs.GetInt(KeyFor(song.SaveKey), 0) == 1;
    }

    public static bool CanAfford(SongLibrary.SongEntry song)
    {
        return song != null
            && CoinManager.Instance != null
            && CoinManager.Instance.TotalCoins >= song.coinPrice;
    }

    /// <summary>
    /// Buys the song if it's locked and the player has enough coins: takes
    /// the coins and marks it owned (saved immediately). Returns true only if
    /// the purchase happened. Nothing is taken if it fails.
    /// </summary>
    public static bool TryPurchase(SongLibrary.SongEntry song)
    {
        if (song == null || IsOwned(song)) return false;

        if (CoinManager.Instance == null)
        {
            Debug.LogWarning("SongOwnership: no CoinManager found in the scene, so the song can't be bought.");
            return false;
        }

        if (!CanAfford(song)) return false;

        // Coins are taken first, then the song is marked owned, then saved.
        CoinManager.Instance.AddCoins(-song.coinPrice);
        PlayerPrefs.SetInt(KeyFor(song.SaveKey), 1);
        PlayerPrefs.Save();
        return true;
    }
}