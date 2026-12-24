using UnityEngine;

/// <summary>
/// Wipes ALL saved data: coins, every song's high score, the general high
/// score, lifetime stats, daily challenges, last session score, the Tutorial flag (back to false), the last
/// selected song, bought skins and the chosen skin, and anything else stored in PlayerPrefs.
///
/// Hook a Button's OnClick to ResetAllData() on this component. It can't be
/// undone, so consider putting a "Are you sure?" confirmation panel in
/// front of the button.
///
/// Anything currently on screen that shows saved values is refreshed (the
/// coin total, the song selector's high score, the stats, and the skin), so the menu doesn't keep
/// showing old numbers.
/// </summary>
public class ResetSaveData : MonoBehaviour
{
    public void ResetAllData()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        // The coin manager keeps its total in memory, so tell it to reload.
        // Without this it would keep showing, and later re-save, the old total.
        if (CoinManager.Instance != null)
        {
            CoinManager.Instance.ReloadFromSave();
        }

        SongSelector selector = FindFirstObjectByType<SongSelector>();
        if (selector != null)
        {
            selector.RefreshDisplay();
        }

        foreach (StatsDisplay stats in FindObjectsByType<StatsDisplay>(FindObjectsSortMode.None))
        {
            stats.Refresh();
        }

        DailyChallenges.Refresh();

        // Back to the standard skin, on screen as well as in the save.
        PlayerSkins.Refresh();

        Debug.Log("All saved data has been reset.");
    }
}