using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Endless mode scoring: adds 1 point per beat until game over, then saves
/// the final score as "last session" and updates the persistent high score
/// if beaten. When a song picked in the main menu is playing, the high score
/// is that song's own (see SongHighScores); otherwise it's the single
/// general high score. Persists across scene reloads and app restarts via
/// PlayerPrefs.
///
/// A new high score is also saved when the run is left early, not just at
/// game over: when the scene is left or reloaded (e.g. quitting to the main
/// menu), and when the app is sent to the background or closed. These saves
/// only write to storage. The high score shown during a run stays the
/// "score to beat" from before the run, and only changes at game over.
///
/// To use this only on endless levels, either leave Scoring Enabled
/// unchecked on the GameObject in standard-level scenes, or simply don't
/// place this component in those scenes at all — both work, since every
/// public method and the beat-listening itself all respect the flag.
/// </summary>
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [System.Serializable]
    public class IntUnityEvent : UnityEvent<int> { }

    [Header("Settings")]
    [Tooltip("If false, this scoring system does nothing — use this to disable scoring on standard (non-endless) levels.")]
    [SerializeField] private bool scoringEnabled = true;
    [Tooltip("Score doesn't start increasing until this beat number. Avoids the first few beats appearing to jump quickly, since a startup delay can cause several early beats to fire in close succession as the clock catches up.")]
    [SerializeField] private int startScoringAtBeat = 4;

    [Header("Events")]
    [Tooltip("Fired with the new current score every time it increases.")]
    public IntUnityEvent OnScoreChanged;
    [Tooltip("Fired with the final score once, when a run's game over is saved.")]
    public IntUnityEvent OnSessionScoreSaved;
    [Tooltip("Fired with the new high score, only when a run actually beats the previous high score.")]
    public IntUnityEvent OnHighScoreChanged;

    private const string HighScoreKey = "ScoreManager_HighScore";
    private const string LastSessionScoreKey = "ScoreManager_LastSessionScore";

    private bool hasSavedThisRun;

    // How much of this run's score is already in the all-time total. The
    // total can be updated several times in one run (each time the app goes
    // to the background), so only the part that's new gets added.
    private int scoreInTotal;

    // The song being played, whose own high score is tracked. Empty when the
    // scene isn't playing a song picked in the menu (for example when you
    // press Play directly in a level scene), in which case the single
    // general high score is used instead, as before.
    private string songSaveKey;

    private bool HasSong => !string.IsNullOrEmpty(songSaveKey);

    public int CurrentScore { get; private set; }
    public int LastSessionScore { get; private set; }
    public int HighScore { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // BeatManager runs first (it has an earlier execution order), so its
        // song is already decided by now.
        songSaveKey = BeatManager.Instance != null ? BeatManager.Instance.ActiveSongSaveKey : null;

        HighScore = HasSong ? SongHighScores.Get(songSaveKey) : PlayerPrefs.GetInt(HighScoreKey, 0);
        LastSessionScore = PlayerPrefs.GetInt(LastSessionScoreKey, 0);
    }

    private void Start()
    {
        if (!scoringEnabled) return;

        if (BeatManager.Instance != null)
        {
            BeatManager.Instance.OnBeat.AddListener(HandleBeat);
        }
        else
        {
            Debug.LogWarning("ScoreManager: No BeatManager found in scene, scoring won't tick.");
        }

        if (GameOverManager.Instance != null)
        {
            GameOverManager.Instance.OnGameOver.AddListener(HandleGameOver);
        }
        else
        {
            Debug.LogWarning("ScoreManager: No GameOverManager found in scene, final score won't be saved.");
        }
    }

    // Everything that has to be saved when a run might be ending early.
    private void SaveProgress()
    {
        if (!scoringEnabled) return;

        AddScoreToTotal();
        SaveHighScoreIfBeaten();
        PlayerPrefs.Save();
    }

    private void AddScoreToTotal()
    {
        PlayerStats.AddScore(CurrentScore - scoreInTotal);
        scoreInTotal = CurrentScore;
    }

    // Saves the current score as the high score if it has beaten the best
    // from before this run, without ending the run. Does nothing after game
    // over (that already saved), or if the score hasn't beaten the best.
    //
    // Only the SAVED value changes. HighScore (the "score to beat" shown
    // during the run) is left alone and no events fire, so the on-screen
    // high score never changes mid-run; it's only updated at game over.
    private void SaveHighScoreIfBeaten()
    {
        if (!scoringEnabled || hasSavedThisRun) return;
        if (CurrentScore <= HighScore) return;

        if (HasSong)
        {
            SongHighScores.TrySet(songSaveKey, CurrentScore);
        }
        else
        {
            PlayerPrefs.SetInt(HighScoreKey, CurrentScore);
        }
    }

    // Covers the player leaving without pausing: the app being sent to the
    // background (common on iOS), or closed.
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && Instance == this)
        {
            SaveProgress();
        }
    }

    private void OnApplicationQuit()
    {
        if (Instance == this)
        {
            SaveProgress();
        }
    }

    private void HandleBeat(int beatNumber)
    {
        if (!scoringEnabled || hasSavedThisRun) return;
        if (beatNumber < startScoringAtBeat) return;

        CurrentScore++;
        OnScoreChanged?.Invoke(CurrentScore);
    }

    private void HandleGameOver()
    {
        if (!scoringEnabled || hasSavedThisRun) return;

        hasSavedThisRun = true;
        AddScoreToTotal();

        LastSessionScore = CurrentScore;
        PlayerPrefs.SetInt(LastSessionScoreKey, LastSessionScore);
        OnSessionScoreSaved?.Invoke(LastSessionScore);

        if (CurrentScore > HighScore)
        {
            HighScore = CurrentScore;

            if (HasSong)
            {
                // This song's own high score.
                SongHighScores.TrySet(songSaveKey, HighScore);
            }
            else
            {
                PlayerPrefs.SetInt(HighScoreKey, HighScore);
            }

            OnHighScoreChanged?.Invoke(HighScore);
        }

        PlayerPrefs.Save();
    }

    private void OnDestroy()
    {
        // The scene is being left or reloaded. Save a new best on the way
        // out (a duplicate that destroyed itself in Awake does nothing).
        if (Instance == this)
        {
            SaveProgress();
        }

        if (BeatManager.Instance != null)
        {
            BeatManager.Instance.OnBeat.RemoveListener(HandleBeat);
        }

        if (GameOverManager.Instance != null)
        {
            GameOverManager.Instance.OnGameOver.RemoveListener(HandleGameOver);
        }
    }
}