using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One challenge's row in the daily challenge menu. Build one row, assign its
/// parts, then duplicate it twice and drag all 3 into DailyChallengeMenu.
/// Everything is optional except the claim button.
/// </summary>
public class DailyChallengeRow : MonoBehaviour
{
    [SerializeField] private TMP_Text descriptionText;
    [Tooltip("Shows progress, such as 12/30.")]
    [SerializeField] private TMP_Text progressText;
    [Tooltip("An Image with Image Type set to Filled, used as a progress bar.")]
    [SerializeField] private Image progressFill;
    [SerializeField] private TMP_Text rewardText;
    [Tooltip("How the reward is written. {0} is replaced by the number of coins.")]
    [SerializeField] private string rewardFormat = "{0} coins";
    [Tooltip("Used in the same text instead of Reward Format while the reward is ready to claim. {0} is replaced by the number of coins.")]
    [SerializeField] private string claimFormat = "Claim {0} coins!";
    [Tooltip("Used in the same text once the reward has been claimed. Can include {0} for the number of coins.")]
    [SerializeField] private string claimedFormat = "Claimed";
    [Tooltip("Shown only when the reward can be claimed. This script hooks up its click, so leave its OnClick empty.")]
    [SerializeField] private Button claimButton;
    [Tooltip("Shown until the challenge is completed, such as a lock where the claim button will be.")]
    [SerializeField] private GameObject inProgressObject;
    [Tooltip("Shown once the reward has been claimed, such as a checkmark.")]
    [SerializeField] private GameObject claimedLabel;

    private int slot;

    private void Awake()
    {
        if (claimButton != null) claimButton.onClick.AddListener(Claim);
    }

    private void Claim()
    {
        DailyChallenges.Claim(slot);
    }

    /// <summary>Fills the row in. Called by DailyChallengeMenu.</summary>
    public void Show(int challengeSlot)
    {
        slot = challengeSlot;

        DailyChallenge challenge = DailyChallenges.Get(slot);
        gameObject.SetActive(challenge != null);
        if (challenge == null) return;

        int progress = DailyChallenges.Progress(slot), target = DailyChallenges.Target(slot);

        if (descriptionText != null) descriptionText.text = DailyChallenges.Describe(slot);
        if (progressText != null) progressText.text = $"{progress}/{target}";
        if (progressFill != null) progressFill.fillAmount = (float)progress / target;
        if (rewardText != null)
        {
            string format = DailyChallenges.IsClaimed(slot) ? claimedFormat
                : DailyChallenges.CanClaim(slot) ? claimFormat
                : rewardFormat;
            rewardText.text = format.Replace("{0}", challenge.coins.ToString());
        }
        if (claimButton != null) claimButton.gameObject.SetActive(DailyChallenges.CanClaim(slot));
        if (inProgressObject != null) inProgressObject.SetActive(!DailyChallenges.IsComplete(slot));
        if (claimedLabel != null) claimedLabel.SetActive(DailyChallenges.IsClaimed(slot));
    }
}