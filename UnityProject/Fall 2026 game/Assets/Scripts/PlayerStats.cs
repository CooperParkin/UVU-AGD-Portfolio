using UnityEngine;

/// <summary>
/// Lifetime player stats, stored in PlayerPrefs so they persist between runs
/// of the game. No scene object needed. ResetSaveData wipes them along with
/// everything else.
///
/// The highest score isn't counted here, because it's worked out from the
/// songs' saved high scores (see GetBestSong).
/// </summary>
public static class PlayerStats
{
    private const string TotalScoreKey = "Stats_TotalScore";
    private const string GameOversKey = "Stats_GameOvers";
    private const string SwipesKey = "Stats_Swipes";

    /// <summary>Every run's score added together, including runs that were quit early.</summary>
    public static int TotalScore => PlayerPrefs.GetInt(TotalScoreKey, 0);
    public static int GameOvers => PlayerPrefs.GetInt(GameOversKey, 0);
    /// <summary>Every accepted swipe (or arrow key), whether or not it hit anything.</summary>
    public static int Swipes => PlayerPrefs.GetInt(SwipesKey, 0);

    // These don't call PlayerPrefs.Save(), so counting a swipe never writes
    // to storage mid-game. ScoreManager and GameOverManager save at the end
    // of a run, and when the app goes to the background.
    public static void AddScore(int amount) => Add(TotalScoreKey, amount);
    public static void AddGameOver() => Add(GameOversKey, 1);
    public static void AddSwipe() => Add(SwipesKey, 1);

    private static void Add(string key, int amount)
    {
        if (amount <= 0) return;
        PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) + amount);
    }

    /// <summary>The song with the highest saved high score, or null if no song has one yet.</summary>
    public static SongLibrary.SongEntry GetBestSong(SongLibrary library, out int score)
    {
        SongLibrary.SongEntry best = null;
        score = 0;
        if (library == null) return null;

        foreach (SongLibrary.SongEntry song in library.Songs)
        {
            if (song == null) continue;

            int songScore = SongHighScores.Get(song.SaveKey);
            if (songScore > score)
            {
                score = songScore;
                best = song;
            }
        }
        return best;
    }

    /// <summary>
    /// Players from before stats existed have high scores but no total. This
    /// raises their total to at least those high scores added together, since
    /// they definitely earned that much. Does nothing for anyone else.
    /// </summary>
    public static void CreditOldHighScores(SongLibrary library)
    {
        if (library == null) return;

        int earned = 0;
        foreach (SongLibrary.SongEntry song in library.Songs)
        {
            if (song != null) earned += SongHighScores.Get(song.SaveKey);
        }

        if (earned > TotalScore)
        {
            PlayerPrefs.SetInt(TotalScoreKey, earned);
            PlayerPrefs.Save();
        }
    }
}
