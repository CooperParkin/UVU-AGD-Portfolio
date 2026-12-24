using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main menu song picker. Shows one song at a time with Previous / Next
/// buttons (wrapping around the list), and a Play button that loads the
/// gameplay scene with the shown song.
///
/// Setup:
///  - Put this on an object in the main menu scene and assign the Song
///    Library asset, a TMP text for the title (and optionally one for the
///    BPM), and type the gameplay scene's name.
///  - Hook the buttons' OnClick events to this component: Previous(),
///    Next() and Play().
///  - The gameplay scene must be in File > Build Settings, and its
///    BeatManager does the rest (see BeatManager's Use Selected Song).
///
/// The last song you picked is remembered between runs of the game, so the
/// menu opens on it next time.
/// </summary>
public class SongSelector : MonoBehaviour
{
    private const string LastSongKey = "LastSelectedSongIndex";

    [Header("References")]
    [SerializeField] private SongLibrary library;
    [SerializeField] private TMP_Text titleText;
    [Tooltip("Optional. Shows the BPM of the current song.")]
    [SerializeField] private TMP_Text bpmText;
    [Tooltip("Optional. Shows the difficulty of the current song (Easy, Medium or Hard).")]
    [SerializeField] private TMP_Text difficultyText;
    [Tooltip("Optional. Shows the saved high score of the current song.")]
    [SerializeField] private TMP_Text highScoreText;

    [Header("Preview")]
    [Tooltip("Optional. An AudioSource in the menu scene (Play On Awake off) used to preview songs as you scroll. Leave empty for no preview.")]
    [SerializeField] private AudioSource previewSource;
    [Range(0f, 1f)]
    [SerializeField] private float previewVolume = 1f;
    [Tooltip("Also play the preview of the first shown song when the menu opens. Off by default so it doesn't clash with menu music.")]
    [SerializeField] private bool previewOnOpen = false;
    [Tooltip("Loop the preview back to its start point when it reaches the end of the clip.")]
    [SerializeField] private bool loopPreview = true;
    [Tooltip("When the menu opens, quietly load every song's audio in the background (one per frame), so scrolling to a song doesn't stall. Uses more memory if your clips are set to Decompress On Load. Turn off if memory is a concern.")]
    [SerializeField] private bool preloadAllClips = true;

    [Header("Play")]
    [Tooltip("Exact name of the gameplay scene to load (must be in Build Settings).")]
    [SerializeField] private string gameplaySceneName = "Endless";
    [Tooltip("Optional. The menu's Play button. Its whole GameObject is hidden while the shown song is locked, and shown when it's owned. This script must NOT be on the Play button or one of its children.")]
    [SerializeField] private Button playButton;

    [Header("Locked Songs")]
    [Tooltip("Optional. One object (with the price text and purchase button as children) that is shown only while the shown song is locked, and hidden otherwise.")]
    [SerializeField] private GameObject purchasePanel;
    [Tooltip("Optional. Shows the shown song's price.")]
    [SerializeField] private TMP_Text priceText;
    [Tooltip("How the price is written. {0} is replaced by the number of coins, e.g. 'Buy for {0} coins'.")]
    [SerializeField] private string priceFormat = "{0}";
    [Tooltip("The purchase button. This script hooks its click by itself (don't also add it to the button's OnClick). It's disabled while the player can't afford the song.")]
    [SerializeField] private Button purchaseButton;

    private int index;
    private bool previewing;
    private bool preparingPreview;
    private bool previewWhenOpened;
    private int previewRequest;

    private void Start()
    {
        if (purchaseButton != null)
        {
            purchaseButton.onClick.AddListener(PurchaseCurrent);
        }

        // So the purchase button greys out/in as the coin total changes.
        if (CoinManager.Instance != null)
        {
            CoinManager.Instance.OnCoinsChanged.AddListener(OnCoinsChanged);
        }

        if (library == null || library.Count == 0)
        {
            Debug.LogWarning("SongSelector: no Song Library assigned, or it has no songs.");
            ShowCurrent();
            return;
        }

        index = Mathf.Clamp(PlayerPrefs.GetInt(LastSongKey, 0), 0, library.Count - 1);
        ShowCurrent();

        if (preloadAllClips && previewSource != null)
        {
            StartCoroutine(PreloadClips());
        }

        if (previewOnOpen)
        {
            PlayPreview();
        }
    }

    private void OnDisable()
    {
        // Turning this object off also stops a preview that's still loading.
        if (preparingPreview)
        {
            preparingPreview = false;
            previewing = false;
            previewWhenOpened = true;
        }
    }

    private void OnDestroy()
    {
        if (purchaseButton != null)
        {
            purchaseButton.onClick.RemoveListener(PurchaseCurrent);
        }

        if (CoinManager.Instance != null)
        {
            CoinManager.Instance.OnCoinsChanged.RemoveListener(OnCoinsChanged);
        }
    }

    private void OnCoinsChanged(int total)
    {
        ShowCurrent();
    }

    /// <summary>Buys the shown song with coins, if it's locked and the player can afford it.</summary>
    public void PurchaseCurrent()
    {
        SongLibrary.SongEntry song = library != null ? library.Get(index) : null;
        if (song == null) return;

        if (SongOwnership.TryPurchase(song))
        {
            ShowCurrent();
        }
    }

    private void Update()
    {
        if (previewSource == null) return;

        // The preview's AudioSource is off while the song menu is closed.
        // Nothing can play then, so remember to carry on when it opens.
        if (!previewSource.isActiveAndEnabled)
        {
            if (previewing) previewWhenOpened = true;
            previewing = false;
            return;
        }

        if (previewWhenOpened)
        {
            PlayPreview();
            return;
        }

        // Loops the preview from its start point, rather than from 0.
        if (!loopPreview || previewSource.clip == null) return;

        if (previewSource.isPlaying) return;
        if (!previewing || preparingPreview) return;

        PlayPreview();
    }

    // Starts loading every song's audio in the background, one per frame so
    // the work is spread out instead of landing all at once.
    private IEnumerator PreloadClips()
    {
        foreach (SongLibrary.SongEntry song in library.Songs)
        {
            if (song != null && song.clip != null && song.clip.loadState == AudioDataLoadState.Unloaded)
            {
                song.clip.LoadAudioData();
                yield return null;
            }
        }
    }

    /// <summary>Redraws the shown song's info, including its high score. Call after the saved data changes.</summary>
    public void RefreshDisplay()
    {
        ShowCurrent();
    }

    public void Next()
    {
        Step(1);
    }

    public void Previous()
    {
        Step(-1);
    }

    public void Play()
    {
        SongLibrary.SongEntry song = library != null ? library.Get(index) : null;
        if (song == null)
        {
            Debug.LogWarning("SongSelector: no song to play.");
            return;
        }

        // Locked songs can't be played, even if the Play button is somehow pressed.
        if (!SongOwnership.IsOwned(song))
        {
            Debug.LogWarning($"SongSelector: '{song.title}' is locked, so it can't be played until it's bought.");
            return;
        }

        if (song.clip == null)
        {
            Debug.LogWarning($"SongSelector: '{song.title}' has no audio clip assigned in the Song Library.");
        }

        SongSelection.Select(song);
        PlayerPrefs.SetInt(LastSongKey, index);
        PlayerPrefs.Save();

        // Same loading rules as SceneLoader: fade out if this scene has a
        // SceneTransition, otherwise load straight away.
        if (SceneTransition.Instance != null)
        {
            SceneTransition.Instance.LoadScene(gameplaySceneName);
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    private void Step(int direction)
    {
        if (library == null || library.Count == 0) return;

        // Wraps around at both ends.
        index = (index + direction + library.Count) % library.Count;
        ShowCurrent();
        PlayPreview();
    }

    // Plays the current song from its preview start point, replacing
    // whatever preview was playing.
    private void PlayPreview()
    {
        if (previewSource == null) return;

        // Any earlier request that's still waiting for its clip is now stale.
        previewRequest++;
        previewSource.Stop();

        SongLibrary.SongEntry song = library != null ? library.Get(index) : null;
        bool menuClosed = !previewSource.isActiveAndEnabled;
        previewWhenOpened = menuClosed;

        if (song == null || song.clip == null || menuClosed)
        {
            previewing = false;
            preparingPreview = false;
            return;
        }

        previewing = true;
        preparingPreview = true;
        StartCoroutine(PlayWhenLoaded(song, previewRequest));
    }

    // Waits for the clip's audio to be loaded before playing it, so the
    // load can't stall the audio mid-playback. If the clip is already
    // loaded (for example by the preload), it plays straight away.
    private IEnumerator PlayWhenLoaded(SongLibrary.SongEntry song, int request)
    {
        AudioClip clip = song.clip;

        if (clip.loadState == AudioDataLoadState.Unloaded)
        {
            clip.LoadAudioData();
        }

        // Gives up after a few seconds so a clip that never loads can't hang this.
        float waited = 0f;
        while ((clip.loadState == AudioDataLoadState.Loading || clip.loadState == AudioDataLoadState.Unloaded) && waited < 5f)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;

            // The player scrolled on to another song while this was loading.
            if (request != previewRequest) yield break;
        }

        if (request != previewRequest) yield break;

        if (clip.loadState == AudioDataLoadState.Failed)
        {
            Debug.LogWarning($"SongSelector: the audio for '{song.title}' failed to load, so there is no preview.");
            previewing = false;
            preparingPreview = false;
            yield break;
        }

        // The menu was closed while this was loading.
        if (!previewSource.isActiveAndEnabled)
        {
            previewWhenOpened = true;
            previewing = false;
            preparingPreview = false;
            yield break;
        }

        previewSource.clip = clip;
        previewSource.volume = previewVolume;
        previewSource.loop = false;
        previewSource.Play();

        // Set after Play() so it applies to the new clip. Kept just inside
        // the clip so a bad start value can't skip past the end.
        previewSource.time = Mathf.Clamp(song.previewStartSeconds, 0f, Mathf.Max(0f, clip.length - 0.1f));
        preparingPreview = false;
    }

    private void ShowCurrent()
    {
        SongLibrary.SongEntry song = library != null ? library.Get(index) : null;

        if (titleText != null)
        {
            titleText.text = song != null ? song.title : "No songs";
        }

        if (bpmText != null)
        {
            bpmText.text = song != null ? $"{song.bpm:0.#} BPM" : "";
        }

        if (difficultyText != null)
        {
            difficultyText.text = song != null ? song.difficulty.ToString() : "";
        }

        if (highScoreText != null)
        {
            highScoreText.text = song != null ? $"HIGHSCORE: {SongHighScores.Get(song.SaveKey)}" : "";
        }

        RefreshLockState(song);
    }

    // Play is only available for owned songs. The purchase panel is shown
    // only for locked ones, with the price, and its button is only usable
    // when the player has enough coins.
    private void RefreshLockState(SongLibrary.SongEntry song)
    {
        bool owned = SongOwnership.IsOwned(song);

        if (playButton != null)
        {
            playButton.gameObject.SetActive(owned);
        }

        if (purchasePanel != null)
        {
            purchasePanel.SetActive(song != null && !owned);
        }

        if (priceText != null && song != null)
        {
            // A plain replace rather than string.Format, so a typo in the
            // format text can't throw an error.
            priceText.text = priceFormat.Replace("{0}", song.coinPrice.ToString());
        }

        if (purchaseButton != null)
        {
            purchaseButton.interactable = song != null && !owned && SongOwnership.CanAfford(song);
        }
    }
}