using UnityEngine;

#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine.InputSystem;

/// <summary>
/// Editor-only screenshot tool for App Store screenshots. Press F12 while
/// playing and the Game view is saved as a PNG, at the Game view's exact
/// resolution (set a Fixed Resolution of 1320 x 2868 in the Game tab for the
/// App Store's 6.9" size).
///
/// Saved to a "Screenshots" folder next to your Assets folder, with no alpha
/// channel (App Store Connect rejects images that have one).
///
/// Setup: put this on any object in the scene. It does nothing in builds.
/// </summary>
public class ScreenshotTaker : MonoBehaviour
{
    [SerializeField] private Key captureKey = Key.F12;

    private bool capturing;

    private void Update()
    {
        if (!capturing && Keyboard.current != null && Keyboard.current[captureKey].wasPressedThisFrame)
        {
            StartCoroutine(Capture());
        }
    }

    private IEnumerator Capture()
    {
        capturing = true;

        // Wait until the frame is fully drawn.
        yield return new WaitForEndOfFrame();

        Texture2D source = ScreenCapture.CaptureScreenshotAsTexture();

        // Copy into an RGB texture so the PNG has no alpha channel.
        Texture2D rgb = new Texture2D(source.width, source.height, TextureFormat.RGB24, false);
        rgb.SetPixels(source.GetPixels());
        rgb.Apply();

        string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Screenshots");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, $"screenshot_{System.DateTime.Now:yyyyMMdd_HHmmss}_{source.width}x{source.height}.png");
        File.WriteAllBytes(path, rgb.EncodeToPNG());

        Destroy(source);
        Destroy(rgb);

        Debug.Log($"Screenshot saved: {path}");
        capturing = false;
    }
}
#else
public class ScreenshotTaker : MonoBehaviour { }
#endif
