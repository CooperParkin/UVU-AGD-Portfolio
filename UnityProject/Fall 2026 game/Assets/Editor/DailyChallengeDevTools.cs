#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor-only tools for testing daily challenges. Put this in a folder named
/// "Editor". Players can't reach any of it.
///
/// Menu bar: Tools > Daily Challenges.
/// </summary>
public static class DailyChallengeDevTools
{
    private const string Menu = "Tools/Daily Challenges/";

    [MenuItem(Menu + "Complete All Today (Play Mode)")]
    private static void CompleteAll()
    {
        DailyChallenges.CompleteAllForTesting();
    }

    [MenuItem(Menu + "Complete All Today (Play Mode)", true)]
    private static bool CanCompleteAll()
    {
        return Application.isPlaying;
    }

    [MenuItem(Menu + "Skip To Next Day")]
    private static void NextDay()
    {
        SetTestDays(PlayerPrefs.GetInt(DailyChallenges.TestDaysKey, 0) + 1);
    }

    [MenuItem(Menu + "Back To The Real Date")]
    private static void RealDate()
    {
        SetTestDays(0);
    }

    private static void SetTestDays(int days)
    {
        PlayerPrefs.SetInt(DailyChallenges.TestDaysKey, days);
        PlayerPrefs.Save();
        if (Application.isPlaying) DailyChallenges.Refresh();
        Debug.Log($"Daily challenges are now {days} day(s) ahead of the real date.");
    }
}
#endif
