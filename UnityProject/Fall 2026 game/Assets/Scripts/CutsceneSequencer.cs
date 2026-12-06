using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Plays a CutsceneData: each element fades in, stays fully visible for its
/// own number of seconds, fades out, and is removed, then the next one starts.
/// When the list is finished, it loads the scene you choose.
///
/// Setup (in the cutscene scene):
///  - Put this on an object, and assign the Cutscene Data asset.
///  - Assign a Content Parent: a UI object (usually a full-screen panel on a
///    Canvas) that the elements are created under.
///  - Type the Next Scene Name (it must be in File > Build Settings).
///  - Optionally assign the scene's SceneLoader to load through it. If left
///    empty, the same fade-out-and-load is done directly.
///
/// Elements are UI prefabs. A CanvasGroup is added to each one at runtime to
/// fade it, so every element, including any children, fades together.
///
/// TAP TO SKIP: tapping or clicking anywhere (or pressing Space) while an
/// element is fading in or showing skips ahead: it starts fading out right
/// away (from however visible it already is), then the next element begins.
/// Taps during a fade out are ignored, so a double tap can't skip two.
///
/// Fade timing and curves are shared by every element. Uses real time, so it
/// plays the same regardless of Time.timeScale.
/// </summary>
public class CutsceneSequencer : MonoBehaviour
{
    [Header("Cutscene")]
    [SerializeField] private CutsceneData cutscene;
    [Tooltip("Each element is created under this object. Usually a full-screen panel on a Canvas.")]
    [SerializeField] private Transform contentParent;

    [Header("Fades (same for every element)")]
    [SerializeField, Min(0f)] private float fadeInSeconds = 0.5f;
    [Tooltip("Left to right is time through the fade, bottom to top is how visible the element is (0 = invisible, 1 = fully visible).")]
    [SerializeField] private AnimationCurve fadeInCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField, Min(0f)] private float fadeOutSeconds = 0.5f;
    [Tooltip("Left to right is time through the fade, bottom to top is how far along the fade out is (0 = fully visible, 1 = gone).")]
    [SerializeField] private AnimationCurve fadeOutCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Tap To Skip")]
    [Tooltip("Lets the player tap anywhere (or press Space) to skip the rest of the current element.")]
    [SerializeField] private bool allowTapToSkip = true;
    [Tooltip("Taps are ignored for this long after each element appears, so a tap carried over from the previous screen (or a quick double tap) can't skip it by accident.")]
    [SerializeField, Min(0f)] private float ignoreTapsForSeconds = 0.25f;

    [Tooltip("Played once each time a tap skips ahead to the next element. Taps that don't skip anything (too early, or during a fade out) make no sound. Needs an SfxPlayer in this scene. Leave empty for no sound.")]
    [SerializeField] private SfxCue skipSfx;

    [Header("When Finished")]
    [Tooltip("Exact name of the scene to load after the last element (must be in Build Settings).")]
    [SerializeField] private string nextSceneName;
    [Tooltip("Optional. The scene's SceneLoader. If empty, the scene is loaded directly (with the same fade, if there's a SceneTransition).")]
    [SerializeField] private SceneLoader sceneLoader;

    // The most a single frame can advance a fade or a wait, so a hitch
    // can't skip a big chunk of it.
    private const float MaxStep = 1f / 30f;

    private bool skipRequested;
    private bool canSkip;
    private float elementStartTime;

    private void Start()
    {
        StartCoroutine(PlayRoutine());
    }

    private void Update()
    {
        // Only listens while an element can be skipped (fading in or showing).
        if (!allowTapToSkip || !canSkip || skipRequested) return;
        if (Time.unscaledTime - elementStartTime < ignoreTapsForSeconds) return;

        bool pointerTap = Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
        bool keyTap = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

        if (pointerTap || keyTap)
        {
            skipRequested = true;
        }
    }

    private IEnumerator PlayRoutine()
    {
        if (cutscene != null && contentParent != null)
        {
            foreach (CutsceneElement element in cutscene.elements)
            {
                if (element == null || element.content == null)
                {
                    Debug.LogWarning("CutsceneSequencer: an element has no content assigned, so it was skipped.");
                    continue;
                }

                yield return StartCoroutine(ShowElement(element));
            }
        }
        else
        {
            Debug.LogWarning("CutsceneSequencer: no Cutscene Data or Content Parent assigned. Skipping straight to the next scene.");
        }

        LoadNextScene();
    }

    private IEnumerator ShowElement(CutsceneElement element)
    {
        GameObject instance = Instantiate(element.content, contentParent, false);

        // One CanvasGroup on the root fades the whole element and everything under it.
        CanvasGroup group = instance.GetComponent<CanvasGroup>();
        if (group == null)
        {
            group = instance.AddComponent<CanvasGroup>();
        }

        group.alpha = 0f;

        skipRequested = false;
        elementStartTime = Time.unscaledTime;
        canSkip = true;

        yield return StartCoroutine(Fade(group, fadeInSeconds, fadeInCurve, 1f, interruptible: true));
        yield return StartCoroutine(Wait(element.seconds));

        // From here on taps are ignored, and a tap that skipped ahead has
        // done its job.
        bool skipped = skipRequested;
        canSkip = false;
        skipRequested = false;

        if (skipped)
        {
            SfxPlayer.Play(skipSfx);
        }

        yield return StartCoroutine(Fade(group, fadeOutSeconds, fadeOutCurve, 0f, interruptible: false));

        Destroy(instance);
    }

    // Fades the group's alpha from wherever it is now to the target. If
    // interruptible, a skip request ends it early and leaves the alpha as it
    // is, so the fade out that follows starts from there with no flash.
    private IEnumerator Fade(CanvasGroup group, float seconds, AnimationCurve curve, float targetAlpha, bool interruptible)
    {
        float from = group.alpha;
        float elapsed = 0f;

        while (elapsed < seconds)
        {
            if (interruptible && skipRequested) yield break;

            elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxStep);

            float t = Mathf.Clamp01(elapsed / seconds);
            float progress = (curve != null && curve.length > 0) ? curve.Evaluate(t) : t;
            group.alpha = Mathf.Lerp(from, targetAlpha, progress);
            yield return null;
        }

        group.alpha = targetAlpha;
    }

    private IEnumerator Wait(float seconds)
    {
        float elapsed = 0f;

        while (elapsed < seconds)
        {
            if (skipRequested) yield break;

            elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            yield return null;
        }
    }

    private void LoadNextScene()
    {
        if (string.IsNullOrEmpty(nextSceneName))
        {
            Debug.LogWarning("CutsceneSequencer: the cutscene finished, but no Next Scene Name is set.");
            return;
        }

        if (sceneLoader != null)
        {
            sceneLoader.LoadScene(nextSceneName);
            return;
        }

        // Same rules as SceneLoader.
        if (SceneTransition.Instance != null)
        {
            SceneTransition.Instance.LoadScene(nextSceneName);
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(nextSceneName);
    }
}