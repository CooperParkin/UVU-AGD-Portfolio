using UnityEngine;

/// <summary>
/// Applies mobile performance settings automatically when the game starts.
/// No scene object needed: just keep this script anywhere in the project.
/// Only does anything on phones and tablets, so the Editor and desktop
/// builds are left alone.
///
/// - Frame rate cap of 60. Unity on iOS otherwise defaults to 30.
/// - VSync off, so the frame rate cap is what controls the rate.
/// - The screen doesn't dim or sleep during play.
/// </summary>
public static class MobilePerformanceSettings
{
    // Change this to 30 for battery life, or 120 on devices that support
    // it (120 also needs the iOS ProMotion setting enabled in the build).
    private const int TargetFrameRate = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        if (!Application.isMobilePlatform) return;

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = TargetFrameRate;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }
}
