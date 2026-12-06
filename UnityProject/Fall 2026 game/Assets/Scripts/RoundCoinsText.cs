using TMPro;
using UnityEngine;

/// <summary>
/// Shows how many coins the player earned this round on the game over
/// screen. It turns a whole object (the text plus its background) on at game
/// over if coins were earned, and leaves it off if none were.
///
/// Setup: put this on an object that is ALWAYS active (for example your main
/// UI container), not on something that only turns on at game over. Assign:
/// - Object To Hide: the object holding the text and its background. It's
///   turned off at the start, and on at game over only if coins were earned.
///   You no longer need to turn it on from the game over event yourself.
/// - Text: the TextMeshPro text to fill in (found inside Object To Hide if
///   left empty).
/// Object To Hide must not be this object or one of its parents.
///
/// Format uses {0} for the number, e.g. "You got {0} coins this round!".
/// Optionally set a Singular Format for exactly 1 coin, e.g.
/// "You got {0} coin this round!". Leave it empty to always use Format.
/// </summary>
public class RoundCoinsText : MonoBehaviour
{
    [SerializeField] private GameObject objectToHide;
    [SerializeField] private TMP_Text text;

    [SerializeField] private string format = "You got {0} coins this round!";
    [Tooltip("Optional. Used when the amount is exactly 1.")]
    [SerializeField] private string singularFormat = "";

    [Tooltip("Off: shows the moment game over starts. On: waits until the game over slowdown finishes (GameOverManager's OnFrozen event).")]
    [SerializeField] private bool waitUntilFrozen = false;

    private GameOverManager subscribedTo;

    private void Awake()
    {
        if (objectToHide != null && transform.IsChildOf(objectToHide.transform))
        {
            Debug.LogWarning("RoundCoinsText: Object To Hide is this object or one of its parents. Put this script on a separate always-active object. Ignoring Object To Hide.");
            objectToHide = null;
        }

        if (text == null && objectToHide != null)
        {
            text = objectToHide.GetComponentInChildren<TMP_Text>(true);
        }

        // Starts hidden. It's only shown at game over, if coins were earned.
        if (objectToHide != null)
        {
            objectToHide.SetActive(false);
        }
    }

    // Start, not OnEnable, so the GameOverManager's Awake has certainly run.
    private void Start()
    {
        GameOverManager manager = GameOverManager.Instance;
        if (manager == null) return;

        subscribedTo = manager;
        if (waitUntilFrozen)
        {
            manager.OnFrozen.AddListener(ShowIfEarned);
        }
        else
        {
            manager.OnGameOver.AddListener(ShowIfEarned);
        }
    }

    private void OnDestroy()
    {
        if (subscribedTo == null) return;

        subscribedTo.OnFrozen.RemoveListener(ShowIfEarned);
        subscribedTo.OnGameOver.RemoveListener(ShowIfEarned);
        subscribedTo = null;
    }

    private void ShowIfEarned()
    {
        int amount = CoinManager.Instance != null ? CoinManager.Instance.RoundCoins : 0;
        if (amount <= 0) return;

        if (text != null)
        {
            string chosen = (amount == 1 && !string.IsNullOrEmpty(singularFormat)) ? singularFormat : format;
            text.text = string.Format(chosen, amount);
        }

        if (objectToHide != null)
        {
            objectToHide.SetActive(true);
        }
    }
}