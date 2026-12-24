using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Counts daily challenge progress during a run, and can show a notice when
/// one is completed. Put one in the gameplay scene, on an object that is
/// always active, and assign the Daily Challenge Data.
/// </summary>
public class DailyChallengeTracker : MonoBehaviour
{
    [SerializeField] private DailyChallengeData data;

    [Header("Completed Notice (optional)")]
    [Tooltip("A UI object shown for a moment when a challenge is completed, and hidden otherwise. Must not be this object or a parent of it.")]
    [SerializeField] private GameObject completedNotice;
    [Tooltip("The text inside the notice.")]
    [SerializeField] private TMP_Text noticeText;
    [Tooltip("What the notice says. {0} is replaced by the challenge.")]
    [SerializeField] private string noticeFormat = "Challenge complete!\n{0}";
    [SerializeField, Min(0.1f)] private float noticeSeconds = 2.5f;
    [Tooltip("Optional sound for completing a challenge.")]
    [SerializeField] private SfxCue completedSfx;

    private readonly Queue<string> waiting = new Queue<string>();
    private bool showing;

    private void Start()
    {
        if (completedNotice != null) completedNotice.SetActive(false);

        if (data == null)
        {
            Debug.LogWarning("DailyChallengeTracker: no Daily Challenge Data assigned, so nothing is counted.", this);
            return;
        }

        // The menu's song only counts if this scene is really playing it.
        bool playingSelectedSong = BeatManager.Instance != null && BeatManager.Instance.ActiveSongSaveKey != null;
        DailyChallenges.BeginRun(data, playingSelectedSong ? SongSelection.Current : null);
        DailyChallenges.OnCompleted += HandleCompleted;

        if (ScoreManager.Instance != null) ScoreManager.Instance.OnScoreChanged.AddListener(HandleScore);
        if (GameOverManager.Instance != null) GameOverManager.Instance.OnGameOver.AddListener(HandleGameOver);
    }

    private void OnDestroy()
    {
        DailyChallenges.OnCompleted -= HandleCompleted;
        DailyChallenges.EndRun();

        if (ScoreManager.Instance != null) ScoreManager.Instance.OnScoreChanged.RemoveListener(HandleScore);
        if (GameOverManager.Instance != null) GameOverManager.Instance.OnGameOver.RemoveListener(HandleGameOver);
    }

    private void HandleScore(int score)
    {
        CharacterRegistry characters = CharacterRegistry.Instance;
        bool bothAlive = characters != null
            && characters.Character1 != null && !characters.Character1.IsDead
            && characters.Character2 != null && !characters.Character2.IsDead;

        DailyChallenges.ReportScore(score, bothAlive);
    }

    private void HandleGameOver()
    {
        DailyChallenges.Report(RunAction.RunFinished);
        PlayerPrefs.Save();
    }

    private void HandleCompleted(int slot)
    {
        SfxPlayer.Play(completedSfx);
        if (completedNotice == null) return;

        // Shown one after another if several finish together.
        waiting.Enqueue(DailyChallenges.Describe(slot));
        if (!showing) StartCoroutine(ShowNotices());
    }

    private IEnumerator ShowNotices()
    {
        showing = true;
        while (waiting.Count > 0)
        {
            if (noticeText != null) noticeText.text = noticeFormat.Replace("{0}", waiting.Peek());
            waiting.Dequeue();
            completedNotice.SetActive(true);

            // Real time, so it still goes away after game over freezes the game.
            yield return new WaitForSecondsRealtime(noticeSeconds);
            completedNotice.SetActive(false);
        }
        showing = false;
    }
}
