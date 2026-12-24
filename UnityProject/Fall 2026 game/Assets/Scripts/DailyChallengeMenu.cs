using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The daily challenge menu: 3 challenge rows, the all-3 bonus, the streak
/// and the time left. Put it on the menu's panel and assign the Daily
/// Challenge Data and the 3 rows. The rest is optional.
///
/// The scene needs a CoinManager, which pays the rewards.
/// </summary>
public class DailyChallengeMenu : MonoBehaviour
{
    [SerializeField] private DailyChallengeData data;
    [Tooltip("The 3 rows, top to bottom.")]
    [SerializeField] private DailyChallengeRow[] rows = new DailyChallengeRow[DailyChallenges.PerDay];

    [Header("All 3 Bonus")]
    [SerializeField] private TMP_Text bonusText;
    [Tooltip("How the bonus is written. {0} is replaced by the number of coins, streak included.")]
    [SerializeField] private string bonusFormat = "Complete all 3: {0} coins";
    [Tooltip("Shown only when the bonus can be claimed. This script hooks up its click, so leave its OnClick empty.")]
    [SerializeField] private Button claimBonusButton;
    [Tooltip("Shown until all 3 challenges are completed, such as a lock where the claim button will be.")]
    [SerializeField] private GameObject bonusInProgressObject;
    [Tooltip("Shown once the bonus has been claimed.")]
    [SerializeField] private GameObject bonusClaimedLabel;

    [Header("Streak And Timer")]
    [SerializeField] private TMP_Text streakText;
    [Tooltip("{0} is replaced by the number of days in a row.")]
    [SerializeField] private string streakFormat = "Streak: {0}";
    [SerializeField] private TMP_Text timerText;
    [Tooltip("{0} is replaced by the time until new challenges, such as 5h 12m.")]
    [SerializeField] private string timerFormat = "New challenges in {0}";

    private float nextCheck;
    private int shownDay;

    private void Awake()
    {
        if (claimBonusButton != null) claimBonusButton.onClick.AddListener(ClaimBonus);
    }

    private void OnEnable()
    {
        DailyChallenges.OnChanged += Show;
        StartToday();
    }

    private void Start()
    {
        // If this menu is already open when the scene loads, OnEnable can run
        // before the CoinManager is ready to pay out leftover rewards.
        StartToday();
    }

    private void OnDisable()
    {
        DailyChallenges.OnChanged -= Show;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 1f;

        // Midnight passed while the menu was open.
        if (DailyChallenges.Today != shownDay) StartToday();
        ShowTimer();
    }

    private void StartToday()
    {
        if (data == null)
        {
            Debug.LogWarning("DailyChallengeMenu: no Daily Challenge Data assigned.", this);
            return;
        }

        shownDay = DailyChallenges.Today;
        DailyChallenges.Begin(data);
    }

    private void ClaimBonus()
    {
        DailyChallenges.ClaimBonus();
    }

    private void Show()
    {
        for (int i = 0; i < rows.Length; i++)
        {
            if (rows[i] != null) rows[i].Show(i);
        }

        if (bonusText != null) bonusText.text = bonusFormat.Replace("{0}", DailyChallenges.BonusCoins.ToString());
        if (claimBonusButton != null) claimBonusButton.gameObject.SetActive(DailyChallenges.CanClaimBonus);
        if (bonusInProgressObject != null) bonusInProgressObject.SetActive(!DailyChallenges.AllComplete);
        if (bonusClaimedLabel != null) bonusClaimedLabel.SetActive(DailyChallenges.IsBonusClaimed);
        if (streakText != null) streakText.text = streakFormat.Replace("{0}", DailyChallenges.Streak.ToString());
        ShowTimer();
    }

    private void ShowTimer()
    {
        if (timerText == null) return;

        // Rounded up, so it never reads 0m while there's time left.
        int minutes = (int)Math.Ceiling((DateTime.Today.AddDays(1) - DateTime.Now).TotalMinutes);
        timerText.text = timerFormat.Replace("{0}", minutes >= 60 ? $"{minutes / 60}h {minutes % 60}m" : $"{minutes}m");
    }
}