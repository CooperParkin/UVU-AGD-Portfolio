using UnityEngine;

/// <summary>
/// Saved high scores, one per song, stored in PlayerPrefs and keyed by the
/// song's Save Id from the Song Library (SongEntry.SaveKey), so renaming a
/// song keeps its high score. No scene object needed.
/// </summary>
public static class SongHighScores
{
    private const string KeyPrefix = "SongHighScore_";

    private static string KeyFor(string saveKey)
    {
        return KeyPrefix + saveKey;
    }

    /// <summary>The saved high score for this song, 0 if it has none yet.</summary>
    public static int Get(string saveKey)
    {
        return PlayerPrefs.GetInt(KeyFor(saveKey), 0);
    }

    /// <summary>
    /// Saves the score if it beats the song's current high score. Returns
    /// true if it did. Doesn't call PlayerPrefs.Save(); the caller does that.
    /// </summary>
    public static bool TrySet(string saveKey, int score)
    {
        if (score <= Get(saveKey)) return false;

        PlayerPrefs.SetInt(KeyFor(saveKey), score);
        return true;
    }
}