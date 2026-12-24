using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Things the player does during a run that challenges count.</summary>
public enum RunAction { CoinCollected, HazardDeflected, BatteryUsed, BatteryWasted, Swipe, HealedToFull, RunFinished }

/// <summary>
/// Today's challenges: progress, rewards and the streak, all stored in
/// PlayerPrefs. No scene object needed. DailyChallengeTracker feeds it during
/// a run, and DailyChallengeMenu shows it.
///
/// A new day starts at midnight on the player's device, but only takes over
/// when a run starts or the menu is open, so a run that passes midnight still
/// counts for the day it began. Anything completed but not claimed by then is
/// paid out automatically.
/// </summary>
public static class DailyChallenges
{
    public const int PerDay = 3;

    private const string DayKey = "Daily_Day";
    private const string ProgressKey = "Daily_Progress";
    private const string ClaimedKey = "Daily_Claimed";
    private const string BonusClaimedKey = "Daily_BonusClaimed";
    private const string NoSongForItKey = "Daily_NoSongForIt";
    private const string OwnedSongsKey = "Daily_OwnedSongs";
    private const string SongsDoneKey = "Daily_SongsDone";
    private const string StreakKey = "Daily_Streak";
    private const string StreakDayKey = "Daily_StreakDay";
    private const string OwedCoinsKey = "Daily_OwedCoins";
    public const string TestDaysKey = "Daily_TestDays";

    private static DailyChallengeData data;

    // The current run. Reports are ignored when there isn't one, so the
    // tutorial doesn't count unless it has a tracker too.
    private static bool inRun;
    private static int runScore;
    private static bool wastedBattery;
    private static string runSongKey;
    private static SongLibrary.SongEntry runSong;

    /// <summary>Fired with the challenge's slot (0 to 2) the moment it's completed.</summary>
    public static event Action<int> OnCompleted;
    /// <summary>Fired when a new day starts or something is claimed.</summary>
    public static event Action OnChanged;

    public static int ToDayNumber(DateTime date) => (date.Date - new DateTime(2000, 1, 1)).Days;

    public static int Today
    {
        get
        {
            int today = ToDayNumber(DateTime.Now);
#if UNITY_EDITOR
            today += PlayerPrefs.GetInt(TestDaysKey, 0);
#endif
            return today;
        }
    }

    private static int Day => PlayerPrefs.GetInt(DayKey, -1);

    // ---- Starting a day ----

    /// <summary>Loads the schedule and moves on to today's challenges if it's a new day.</summary>
    public static void Begin(DailyChallengeData challengeData)
    {
        if (challengeData == null) return;
        data = challengeData;

        int today = Today;

        // One day behind is fine too: that's what flying west just after
        // midnight looks like, and it shouldn't wipe the player's progress.
        if (Day != today && Day != today + 1)
        {
            StartDay(today);
        }

        PayOwedCoins();
        OnChanged?.Invoke();
    }

    /// <summary>Checks the date again, for example after the save data was wiped.</summary>
    public static void Refresh()
    {
        Begin(data);
    }

    private static void StartDay(int today)
    {
        // Pay for anything finished but not claimed on the old day.
        if (Day >= 0)
        {
            int owed = PlayerPrefs.GetInt(OwedCoinsKey, 0);
            for (int i = 0; i < PerDay; i++)
            {
                if (CanClaim(i)) owed += Get(i).coins;
            }
            if (CanClaimBonus) owed += BonusCoins;
            PlayerPrefs.SetInt(OwedCoinsKey, owed);
        }

        PlayerPrefs.SetInt(DayKey, today);
        PlayerPrefs.SetInt(BonusClaimedKey, 0);

        // Decided once per day, so buying a song halfway through can't change
        // a challenge the player is already working on.
        PlayerPrefs.SetInt(OwnedSongsKey, CountOwnedSongs(null));
        for (int i = 0; i < PerDay; i++)
        {
            PlayerPrefs.SetInt(ProgressKey + i, 0);
            PlayerPrefs.SetInt(ClaimedKey + i, 0);
            PlayerPrefs.SetString(SongsDoneKey + i, "");

            DailyChallenge c = Get(i);
            bool needsSong = c != null && c.type == ChallengeType.ScoreOnDifficulty;
            PlayerPrefs.SetInt(NoSongForItKey + i, needsSong && CountOwnedSongs(c.difficulty) == 0 ? 1 : 0);
        }
        PlayerPrefs.Save();
    }

    private static int CountOwnedSongs(SongLibrary.Difficulty? difficulty)
    {
        if (data.songLibrary == null)
        {
            Debug.LogWarning("DailyChallenges: no Song Library assigned in the Daily Challenge Data, so song challenges are simplified.", data);
            return 0;
        }

        int count = 0;
        foreach (SongLibrary.SongEntry song in data.songLibrary.Songs)
        {
            if (song != null && (difficulty == null || song.difficulty == difficulty) && SongOwnership.IsOwned(song)) count++;
        }
        return count;
    }

    // ---- Reading ----

    /// <summary>The challenge in this slot (0 to 2), or null if the day has none there.</summary>
    public static DailyChallenge Get(int slot)
    {
        ChallengeDay day = data != null ? data.GetDay(Day) : null;
        return day != null && day.challenges != null && slot >= 0 && slot < day.challenges.Length ? day.challenges[slot] : null;
    }

    // A song challenge the player owns no song for becomes a plain score one.
    private static ChallengeType TypeOf(int slot)
    {
        return PlayerPrefs.GetInt(NoSongForItKey + slot, 0) == 1 ? ChallengeType.ScoreInOneRun : Get(slot).type;
    }

    public static int Target(int slot)
    {
        DailyChallenge c = Get(slot);
        if (c == null) return 0;

        // Never asks for more songs than the player owns.
        return c.type == ChallengeType.DifferentSongs
            ? Mathf.Clamp(c.amount, 1, Mathf.Max(1, PlayerPrefs.GetInt(OwnedSongsKey, 1)))
            : c.amount;
    }

    public static int Progress(int slot) => Mathf.Min(PlayerPrefs.GetInt(ProgressKey + slot, 0), Target(slot));
    public static bool IsComplete(int slot) => Get(slot) != null && Progress(slot) >= Target(slot);
    public static bool IsClaimed(int slot) => PlayerPrefs.GetInt(ClaimedKey + slot, 0) == 1;
    public static bool CanClaim(int slot) => IsComplete(slot) && !IsClaimed(slot);

    public static bool AllComplete
    {
        get
        {
            bool any = false;
            for (int i = 0; i < PerDay; i++)
            {
                if (Get(i) == null) continue;
                if (!IsComplete(i)) return false;
                any = true;
            }
            return any;
        }
    }

    public static bool IsBonusClaimed => PlayerPrefs.GetInt(BonusClaimedKey, 0) == 1;
    public static bool CanClaimBonus => AllComplete && !IsBonusClaimed;

    /// <summary>Days in a row with all 3 completed. Still counts yesterday's until today is over.</summary>
    public static int Streak => PlayerPrefs.GetInt(StreakDayKey, -10) >= Day - 1 ? PlayerPrefs.GetInt(StreakKey, 0) : 0;

    /// <summary>What today's bonus is worth, or will be once all 3 are done.</summary>
    public static int BonusCoins
    {
        get
        {
            if (data == null) return 0;
            int daysBefore = PlayerPrefs.GetInt(StreakDayKey, -10) == Day ? Streak - 1 : Streak;
            return data.bonusCoins + Mathf.Min(Mathf.Max(0, daysBefore) * data.streakCoinsPerDay, data.maxStreakCoins);
        }
    }

    public static string Describe(int slot)
    {
        DailyChallenge c = Get(slot);
        if (c == null) return "";
        if (!string.IsNullOrEmpty(c.customText) && PlayerPrefs.GetInt(NoSongForItKey + slot, 0) == 0) return c.customText;

        int n = Target(slot);
        switch (TypeOf(slot))
        {
            case ChallengeType.ScoreInOneRun: return $"Score {n} in one run";
            case ChallengeType.ScoreInOneDay: return $"Score {n} in total today";
            case ChallengeType.CollectCoins: return n == 1 ? "Collect 1 coin" : $"Collect {n} coins";
            case ChallengeType.DeflectHazards: return n == 1 ? "Deflect 1 hazard" : $"Deflect {n} hazards";
            case ChallengeType.UseBatteries: return n == 1 ? "Heal with 1 battery" : $"Heal with {n} batteries";
            case ChallengeType.Swipe: return n == 1 ? "Swipe once" : $"Swipe {n} times";
            case ChallengeType.HealToFull: return n == 1 ? "Heal a character to full" : $"Heal a character to full {n} times";
            case ChallengeType.ScoreBothAlive: return $"Reach {n} with both characters alive";
            case ChallengeType.ScoreNoWaste: return $"Reach {n} without wasting a battery";
            case ChallengeType.FinishRuns: return n == 1 ? "Finish a run" : $"Finish {n} runs";
            case ChallengeType.DifferentSongs: return n == 1 ? $"Score {c.scorePerSong} on any song" : $"Score {c.scorePerSong} on {n} different songs";
            default: return $"Score {n} on {(c.difficulty == SongLibrary.Difficulty.Easy ? "an" : "a")} {c.difficulty} song";
        }
    }

    // ---- Claiming ----

    /// <summary>Pays out a completed challenge. Returns true if it was paid.</summary>
    public static bool Claim(int slot)
    {
        if (!CanClaim(slot) || CoinManager.Instance == null) return false;

        PlayerPrefs.SetInt(ClaimedKey + slot, 1);
        CoinManager.Instance.AddRewardCoins(Get(slot).coins);
        OnChanged?.Invoke();
        return true;
    }

    /// <summary>Pays out the bonus for completing all 3. Returns true if it was paid.</summary>
    public static bool ClaimBonus()
    {
        if (!CanClaimBonus || CoinManager.Instance == null) return false;

        PlayerPrefs.SetInt(BonusClaimedKey, 1);
        CoinManager.Instance.AddRewardCoins(BonusCoins);
        OnChanged?.Invoke();
        return true;
    }

    private static void PayOwedCoins()
    {
        int owed = PlayerPrefs.GetInt(OwedCoinsKey, 0);
        if (owed <= 0 || CoinManager.Instance == null) return;

        PlayerPrefs.SetInt(OwedCoinsKey, 0);
        CoinManager.Instance.AddRewardCoins(owed);
    }

    // ---- Tracking a run ----

    /// <param name="song">The song being played, or null if none was picked in the menu.</param>
    public static void BeginRun(DailyChallengeData challengeData, SongLibrary.SongEntry song)
    {
        Begin(challengeData);
        inRun = data != null;
        runScore = 0;
        wastedBattery = false;
        runSong = song;
        runSongKey = song != null ? song.SaveKey : null;
    }

    public static void EndRun()
    {
        inRun = false;
        runSong = null;
        PlayerPrefs.Save();
    }

    public static void ReportScore(int score, bool bothAlive)
    {
        if (!inRun) return;

        int gained = score - runScore;
        runScore = score;

        for (int i = 0; i < PerDay; i++)
        {
            DailyChallenge c = Get(i);
            if (c == null || IsComplete(i)) continue;

            switch (TypeOf(i))
            {
                case ChallengeType.ScoreInOneRun:
                    RaiseTo(i, score);
                    break;
                case ChallengeType.ScoreInOneDay:
                    RaiseTo(i, Progress(i) + gained);
                    break;
                case ChallengeType.ScoreBothAlive:
                    if (bothAlive) RaiseTo(i, score);
                    break;
                case ChallengeType.ScoreNoWaste:
                    if (!wastedBattery) RaiseTo(i, score);
                    break;
                case ChallengeType.ScoreOnDifficulty:
                    if (runSong != null && runSong.difficulty == c.difficulty) RaiseTo(i, score);
                    break;
                case ChallengeType.DifferentSongs:
                    if (runSongKey != null && score >= c.scorePerSong) CountSong(i);
                    break;
            }
        }
    }

    public static void Report(RunAction action, int amount = 1)
    {
        if (!inRun) return;

        if (action == RunAction.BatteryWasted)
        {
            wastedBattery = true;
            return;
        }

        for (int i = 0; i < PerDay; i++)
        {
            if (Get(i) != null && !IsComplete(i) && Counts(TypeOf(i), action))
            {
                RaiseTo(i, Progress(i) + amount);
            }
        }
    }

    private static bool Counts(ChallengeType type, RunAction action)
    {
        switch (type)
        {
            case ChallengeType.CollectCoins: return action == RunAction.CoinCollected;
            case ChallengeType.DeflectHazards: return action == RunAction.HazardDeflected;
            case ChallengeType.UseBatteries: return action == RunAction.BatteryUsed;
            case ChallengeType.Swipe: return action == RunAction.Swipe;
            case ChallengeType.HealToFull: return action == RunAction.HealedToFull;
            case ChallengeType.FinishRuns: return action == RunAction.RunFinished;
            default: return false;
        }
    }

    private static void CountSong(int slot)
    {
        string done = PlayerPrefs.GetString(SongsDoneKey + slot, "");
        List<string> songs = new List<string>(done.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries));
        if (songs.Contains(runSongKey)) return;

        songs.Add(runSongKey);
        PlayerPrefs.SetString(SongsDoneKey + slot, string.Join("\n", songs));
        RaiseTo(slot, songs.Count);
    }

    // Progress only ever goes up, so a one-run challenge shows the best try.
    private static void RaiseTo(int slot, int value)
    {
        if (value <= Progress(slot)) return;

        PlayerPrefs.SetInt(ProgressKey + slot, Mathf.Min(value, Target(slot)));
        if (!IsComplete(slot)) return;

        if (AllComplete && PlayerPrefs.GetInt(StreakDayKey, -10) != Day)
        {
            PlayerPrefs.SetInt(StreakKey, Streak + 1);
            PlayerPrefs.SetInt(StreakDayKey, Day);
        }

        PlayerPrefs.Save();
        OnCompleted?.Invoke(slot);
    }

#if UNITY_EDITOR
    /// <summary>Editor testing only: completes today's challenges without playing.</summary>
    public static void CompleteAllForTesting()
    {
        if (data == null) return;
        for (int i = 0; i < PerDay; i++)
        {
            if (Get(i) != null) RaiseTo(i, Target(i));
        }
        OnChanged?.Invoke();
    }
#endif
}