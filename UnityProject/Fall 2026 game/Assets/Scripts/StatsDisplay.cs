using TMPro;
using UnityEngine;

/// <summary>
/// Shows the player's lifetime stats. Put this on a TextMeshPro text object,
/// type the wording into the text itself, and use these placeholders where
/// the numbers go:
///
///   {hs}       highest score on any song
///   {hsong}    the song that score was on
///   {alltime}  every run's score added together
///   {g}        number of game overs
///   {ts}       number of swipes
///
/// Updates each time the object is switched on, such as when its menu opens.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class StatsDisplay : MonoBehaviour
{
    [Tooltip("The same Song Library the song menu uses. Needed for the highest score and its song.")]
    [SerializeField] private SongLibrary library;
    [Tooltip("Shown in place of {hsong} until the player has a high score.")]
    [SerializeField] private string noSongText = "-";

    private TMP_Text text;
    private string wording;

    private void Awake()
    {
        // Remembers the text with its placeholders, before they're filled in.
        text = GetComponent<TMP_Text>();
        wording = text.text;

        if (library == null)
        {
            Debug.LogWarning("StatsDisplay: no Song Library assigned, so the highest score can't be shown.", this);
        }
    }

    private void OnEnable()
    {
        Refresh();
    }

    /// <summary>Fills in the current stats.</summary>
    public void Refresh()
    {
        if (text == null) return;

        PlayerStats.CreditOldHighScores(library);
        SongLibrary.SongEntry bestSong = PlayerStats.GetBestSong(library, out int bestScore);

        text.text = wording
            .Replace("{hs}", bestScore.ToString("N0"))
            .Replace("{alltime}", PlayerStats.TotalScore.ToString("N0"))
            .Replace("{g}", PlayerStats.GameOvers.ToString("N0"))
            .Replace("{ts}", PlayerStats.Swipes.ToString("N0"))
            .Replace("{hsong}", bestSong != null ? bestSong.title : noSongText);
    }
}
