using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Flashes an encouraging message when the player reaches certain scores.
/// All messages share one text and one image in the scene; what they say and
/// show comes from the Encouragement Data asset.
///
/// Put this on an object that is always active, NOT on the popup itself,
/// since the popup is hidden between messages.
/// </summary>
public class EncouragementPopup : MonoBehaviour
{
    [SerializeField] private EncouragementData data;

    [Header("Scene Objects")]
    [Tooltip("The UI object holding the text and image. Hidden except while a message shows. Must not be this object or a parent of it.")]
    [SerializeField] private GameObject popup;
    [Tooltip("The text shared by every message.")]
    [SerializeField] private TMP_Text messageText;
    [Tooltip("The image shared by every message.")]
    [SerializeField] private Image messageImage;

    [Header("Flashing")]
    [Tooltip("How many times it flashes before disappearing.")]
    [SerializeField, Min(1)] private int flashes = 2;
    [Tooltip("How see-through it gets between flashes. 0 is invisible, 1 doesn't fade at all.")]
    [SerializeField, Range(0f, 1f)] private float lowAlpha = 0.5f;
    [Tooltip("Seconds each flash takes.")]
    [SerializeField, Min(0.05f)] private float flashSeconds = 0.75f;
    [Tooltip("Seconds it takes to fade in from nothing at the start, and back out at the end. Part of the flashing time, not added to it. 0 makes it pop in and out.")]
    [SerializeField, Min(0f)] private float fadeSeconds = 0.3f;

    private readonly Queue<EncouragementData.Message> waiting = new Queue<EncouragementData.Message>();
    private bool showing;
    private int lastScore;

    private void Awake()
    {
        if (popup != null) popup.SetActive(false);
    }

    private void Start()
    {
        if (data == null || popup == null)
        {
            Debug.LogWarning("EncouragementPopup: assign both the Encouragement Data and the Popup, or no messages will show.", this);
            return;
        }

        if (ScoreManager.Instance == null)
        {
            Debug.LogWarning("EncouragementPopup: no ScoreManager in this scene, so no messages will show.", this);
            return;
        }

        ScoreManager.Instance.OnScoreChanged.AddListener(HandleScore);
    }

    private void OnDestroy()
    {
        if (ScoreManager.Instance != null) ScoreManager.Instance.OnScoreChanged.RemoveListener(HandleScore);
    }

    private void HandleScore(int score)
    {
        foreach (EncouragementData.Message message in data.messages)
        {
            if (message != null && message.score > lastScore && message.score <= score)
            {
                // Shown one after another if two come close together.
                waiting.Enqueue(message);
            }
        }
        lastScore = score;

        if (waiting.Count > 0 && !showing) StartCoroutine(ShowMessages());
    }

    private IEnumerator ShowMessages()
    {
        showing = true;

        // A CanvasGroup fades the text and image together.
        CanvasGroup group = popup.GetComponent<CanvasGroup>();
        if (group == null) group = popup.AddComponent<CanvasGroup>();

        // So it can't get in the way of the pause button.
        group.blocksRaycasts = false;

        while (waiting.Count > 0 && !IsGameOver)
        {
            EncouragementData.Message message = waiting.Dequeue();
            if (messageText != null) messageText.text = message.text;
            if (messageImage != null)
            {
                messageImage.sprite = message.sprite;
                messageImage.enabled = message.sprite != null;
            }

            group.alpha = 0f;
            popup.SetActive(true);

            // Goes from low to full and back once per flash. Uses game time,
            // so it holds still while paused.
            float duration = flashes * flashSeconds;
            float fade = Mathf.Clamp(fadeSeconds, 0.001f, duration * 0.5f);
            for (float elapsed = 0f; elapsed < duration && !IsGameOver; elapsed += Time.deltaTime)
            {
                float brightness = 0.5f - 0.5f * Mathf.Cos(elapsed / flashSeconds * 2f * Mathf.PI);
                float fadeInOut = Mathf.Clamp01(Mathf.Min(elapsed, duration - elapsed) / fade);
                group.alpha = Mathf.Lerp(lowAlpha, 1f, brightness) * Mathf.SmoothStep(0f, 1f, fadeInOut);
                yield return null;
            }

            popup.SetActive(false);
        }

        waiting.Clear();
        showing = false;
    }

    private static bool IsGameOver => GameOverManager.Instance != null && GameOverManager.Instance.IsGameOver;
}