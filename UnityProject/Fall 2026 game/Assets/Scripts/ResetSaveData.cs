using UnityEngine;

/// <summary>
/// Wipes ALL saved data: coins, every song's high score, the general high
/// score, last session score, the Tutorial flag (back to false), the last
/// selected song, and anything else stored in PlayerPrefs.
///
/// Hook a Button's OnClick to ResetAllData() on this component. It can't be
/// undone, so consider putting a "Are you sure?" confirmation panel in
/// front of the button.
///
/// Anything currently on screen that shows saved values is refreshed (the
/// coin total, and the song selector's high score), so the menu doesn't keep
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

        Debug.Log("All saved data has been reset.");
    }
}
