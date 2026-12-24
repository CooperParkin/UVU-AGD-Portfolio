using System;
using System.Collections.Generic;
using UnityEngine;

// Saved in the asset by number, so only ever add new ones at the end.
public enum ChallengeType
{
    ScoreInOneRun,
    ScoreInOneDay,
    CollectCoins,
    DeflectHazards,
    UseBatteries,
    Swipe,
    HealToFull,
    ScoreBothAlive,
    ScoreNoWaste,
    FinishRuns,
    DifferentSongs,
    ScoreOnDifficulty
}

[Serializable]
public class DailyChallenge
{
    [Tooltip("Score In One Day adds up every run. Heal To Full counts batteries that bring a character up to full health. Score Both Alive needs both characters living. Score No Waste fails for that run once a battery is sent to someone who can't use it.")]
    public ChallengeType type;
    [Tooltip("The number to reach: a score, a count, or how many songs.")]
    [Min(1)] public int amount = 1;
    [Tooltip("Different Songs only: the score needed on each song.")]
    [Min(1)] public int scorePerSong = 60;
    [Tooltip("Score On Difficulty only: which songs count.")]
    public SongLibrary.Difficulty difficulty;
    [Tooltip("Coins for completing it.")]
    [Min(0)] public int coins = 15;
    [Tooltip("Optional. Your own wording, used instead of the automatic one.")]
    public string customText = "";
}

[Serializable]
public class ChallengeDay
{
    [Tooltip("Exactly 3 challenges: usually easy, medium, hard.")]
    public DailyChallenge[] challenges = new DailyChallenge[DailyChallenges.PerDay];
}

/// <summary>
/// The daily challenge schedule and its rewards.
///
/// Create it with: right-click in the Project window > Create > Rhythm >
/// Daily Challenge Data. It comes already filled with 40 days, which then
/// repeat forever. Edit, add or remove any of them.
///
/// The date decides the day, so every player gets the same challenges on the
/// same date. Adding or removing days changes which set lands on which date.
/// </summary>
[CreateAssetMenu(fileName = "DailyChallengeData", menuName = "Rhythm/Daily Challenge Data")]
public class DailyChallengeData : ScriptableObject
{
    [Tooltip("The Song Library your menu uses. Needed so a challenge never asks for a song the player doesn't own.")]
    public SongLibrary songLibrary;

    [Header("All 3 Bonus")]
    [Tooltip("Coins for completing all 3 challenges in a day.")]
    [Min(0)] public int bonusCoins = 25;
    [Tooltip("Extra bonus coins for each day in a row before today.")]
    [Min(0)] public int streakCoinsPerDay = 5;
    [Tooltip("The most the streak can add to the bonus.")]
    [Min(0)] public int maxStreakCoins = 50;

    [Header("Schedule")]
    [Tooltip("The date that gets element 0 of the list.")]
    public int startYear = 2027;
    [Range(1, 12)] public int startMonth = 1;
    [Range(1, 31)] public int startDay = 1;
    public List<ChallengeDay> days = BuildDefaultDays();

    /// <summary>The set for a day number (see DailyChallenges.Today), looping around the list.</summary>
    public ChallengeDay GetDay(int dayNumber)
    {
        if (days == null || days.Count == 0) return null;

        int lastDay = DateTime.DaysInMonth(Mathf.Clamp(startYear, 2000, 9000), Mathf.Clamp(startMonth, 1, 12));
        DateTime start = new DateTime(Mathf.Clamp(startYear, 2000, 9000), Mathf.Clamp(startMonth, 1, 12), Mathf.Clamp(startDay, 1, lastDay));
        int index = (dayNumber - DailyChallenges.ToDayNumber(start)) % days.Count;
        return days[index < 0 ? index + days.Count : index];
    }

    [ContextMenu("Restore The Original 40 Days")]
    private void RestoreDefaults()
    {
        days = BuildDefaultDays();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    private static DailyChallenge New(ChallengeType type, int amount, int coins)
    {
        return new DailyChallenge { type = type, amount = amount, coins = coins };
    }

    private static DailyChallenge Songs(int count, int scorePerSong, int coins)
    {
        return new DailyChallenge { type = ChallengeType.DifferentSongs, amount = count, scorePerSong = scorePerSong, coins = coins };
    }

    private static DailyChallenge OnDifficulty(SongLibrary.Difficulty difficulty, int score, int coins)
    {
        return new DailyChallenge { type = ChallengeType.ScoreOnDifficulty, difficulty = difficulty, amount = score, coins = coins };
    }

    private static ChallengeDay Day(DailyChallenge easy, DailyChallenge medium, DailyChallenge hard)
    {
        return new ChallengeDay { challenges = new[] { easy, medium, hard } };
    }

    private static List<ChallengeDay> BuildDefaultDays()
    {
        return new List<ChallengeDay>
        {
            Day(New(ChallengeType.CollectCoins, 10, 15), New(ChallengeType.DeflectHazards, 25, 25), New(ChallengeType.ScoreInOneDay, 800, 45)), // 1
            Day(New(ChallengeType.FinishRuns, 2, 15), New(ChallengeType.Swipe, 250, 25), New(ChallengeType.ScoreNoWaste, 125, 45)), // 2
            Day(New(ChallengeType.ScoreInOneRun, 60, 15), New(ChallengeType.UseBatteries, 45, 25), New(ChallengeType.DeflectHazards, 50, 45)), // 3
            Day(New(ChallengeType.ScoreInOneDay, 150, 15), New(ChallengeType.FinishRuns, 4, 25), New(ChallengeType.Swipe, 600, 45)), // 4
            Day(New(ChallengeType.UseBatteries, 15, 15), New(ChallengeType.ScoreInOneRun, 130, 25), OnDifficulty(SongLibrary.Difficulty.Hard, 75, 45)), // 5
            Day(New(ChallengeType.Swipe, 75, 15), New(ChallengeType.ScoreBothAlive, 100, 25), New(ChallengeType.HealToFull, 12, 45)), // 6
            Day(New(ChallengeType.DeflectHazards, 8, 15), OnDifficulty(SongLibrary.Difficulty.Medium, 75, 25), New(ChallengeType.UseBatteries, 110, 45)), // 7
            Day(New(ChallengeType.HealToFull, 2, 15), New(ChallengeType.ScoreInOneDay, 350, 25), New(ChallengeType.ScoreInOneRun, 225, 45)), // 8
            Day(OnDifficulty(SongLibrary.Difficulty.Easy, 60, 15), New(ChallengeType.CollectCoins, 40, 25), Songs(3, 75, 45)), // 9
            Day(New(ChallengeType.ScoreInOneDay, 200, 15), New(ChallengeType.HealToFull, 5, 25), New(ChallengeType.ScoreBothAlive, 180, 45)), // 10
            Day(New(ChallengeType.UseBatteries, 20, 15), New(ChallengeType.ScoreNoWaste, 60, 25), New(ChallengeType.CollectCoins, 90, 45)), // 11
            Day(New(ChallengeType.HealToFull, 3, 15), Songs(2, 60, 25), OnDifficulty(SongLibrary.Difficulty.Hard, 100, 45)), // 12
            Day(New(ChallengeType.Swipe, 100, 15), New(ChallengeType.DeflectHazards, 30, 25), New(ChallengeType.ScoreInOneDay, 900, 45)), // 13
            Day(New(ChallengeType.CollectCoins, 15, 15), New(ChallengeType.HealToFull, 6, 25), Songs(3, 100, 45)), // 14
            Day(OnDifficulty(SongLibrary.Difficulty.Easy, 75, 15), New(ChallengeType.ScoreInOneRun, 150, 25), New(ChallengeType.Swipe, 700, 45)), // 15
            Day(New(ChallengeType.FinishRuns, 3, 15), New(ChallengeType.CollectCoins, 50, 25), New(ChallengeType.HealToFull, 15, 45)), // 16
            Day(New(ChallengeType.ScoreInOneRun, 75, 15), Songs(2, 80, 25), New(ChallengeType.ScoreBothAlive, 200, 45)), // 17
            Day(New(ChallengeType.DeflectHazards, 10, 15), New(ChallengeType.ScoreNoWaste, 75, 25), New(ChallengeType.CollectCoins, 100, 45)), // 18
            Day(OnDifficulty(SongLibrary.Difficulty.Easy, 60, 15), New(ChallengeType.Swipe, 300, 25), New(ChallengeType.ScoreInOneRun, 250, 45)), // 19
            Day(New(ChallengeType.UseBatteries, 25, 15), New(ChallengeType.ScoreInOneDay, 400, 25), New(ChallengeType.DeflectHazards, 60, 45)), // 20
            Day(New(ChallengeType.Swipe, 150, 15), OnDifficulty(SongLibrary.Difficulty.Medium, 100, 25), New(ChallengeType.ScoreNoWaste, 150, 45)), // 21
            Day(New(ChallengeType.HealToFull, 2, 15), New(ChallengeType.UseBatteries, 50, 25), New(ChallengeType.ScoreInOneDay, 1000, 45)), // 22
            Day(New(ChallengeType.DeflectHazards, 12, 15), New(ChallengeType.ScoreBothAlive, 120, 25), New(ChallengeType.CollectCoins, 120, 45)), // 23
            Day(New(ChallengeType.ScoreInOneRun, 90, 15), New(ChallengeType.FinishRuns, 5, 25), New(ChallengeType.UseBatteries, 120, 45)), // 24
            Day(New(ChallengeType.CollectCoins, 20, 15), New(ChallengeType.ScoreBothAlive, 140, 25), New(ChallengeType.ScoreNoWaste, 175, 45)), // 25
            Day(New(ChallengeType.FinishRuns, 2, 15), New(ChallengeType.HealToFull, 8, 25), New(ChallengeType.UseBatteries, 140, 45)), // 26
            Day(New(ChallengeType.ScoreInOneDay, 250, 15), New(ChallengeType.DeflectHazards, 35, 25), New(ChallengeType.Swipe, 800, 45)), // 27
            Day(New(ChallengeType.UseBatteries, 15, 15), New(ChallengeType.FinishRuns, 4, 25), New(ChallengeType.HealToFull, 12, 45)), // 28
            Day(New(ChallengeType.CollectCoins, 10, 15), New(ChallengeType.ScoreNoWaste, 90, 25), Songs(3, 75, 45)), // 29
            Day(New(ChallengeType.FinishRuns, 3, 15), New(ChallengeType.ScoreInOneRun, 175, 25), New(ChallengeType.ScoreBothAlive, 225, 45)), // 30
            Day(OnDifficulty(SongLibrary.Difficulty.Easy, 75, 15), New(ChallengeType.CollectCoins, 60, 25), New(ChallengeType.DeflectHazards, 70, 45)), // 31
            Day(New(ChallengeType.Swipe, 75, 15), New(ChallengeType.ScoreInOneDay, 500, 25), New(ChallengeType.ScoreInOneRun, 275, 45)), // 32
            Day(New(ChallengeType.DeflectHazards, 8, 15), OnDifficulty(SongLibrary.Difficulty.Medium, 120, 25), New(ChallengeType.UseBatteries, 110, 45)), // 33
            Day(New(ChallengeType.HealToFull, 3, 15), New(ChallengeType.Swipe, 350, 25), New(ChallengeType.ScoreInOneDay, 800, 45)), // 34
            Day(New(ChallengeType.ScoreInOneRun, 100, 15), New(ChallengeType.UseBatteries, 60, 25), OnDifficulty(SongLibrary.Difficulty.Hard, 125, 45)), // 35
            Day(New(ChallengeType.ScoreInOneDay, 150, 15), Songs(2, 60, 25), New(ChallengeType.HealToFull, 15, 45)), // 36
            Day(New(ChallengeType.Swipe, 100, 15), New(ChallengeType.UseBatteries, 45, 25), OnDifficulty(SongLibrary.Difficulty.Hard, 75, 45)), // 37
            Day(New(ChallengeType.ScoreInOneDay, 200, 15), New(ChallengeType.HealToFull, 5, 25), New(ChallengeType.ScoreInOneRun, 300, 45)), // 38
            Day(OnDifficulty(SongLibrary.Difficulty.Easy, 60, 15), New(ChallengeType.Swipe, 250, 25), Songs(3, 100, 45)), // 39
            Day(New(ChallengeType.HealToFull, 2, 15), New(ChallengeType.CollectCoins, 40, 25), New(ChallengeType.DeflectHazards, 50, 45)), // 40
        };
    }
}