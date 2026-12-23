using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Main menu skin picker, built like SongSelector. Previous / Next scroll
/// through the skins (wrapping around), and the character on screen changes
/// live. Scrolling only previews: the skin is worn and saved when the player
/// presses Select, or straight away when they buy it.
///
/// Setup:
///  - Put this on the skin menu's panel: the object that gets switched on
///    when the menu opens and off when it closes. Opening shows the worn
///    skin, and closing puts the character back in it.
///  - Hook the arrow buttons' OnClick to Previous() and Next().
///  - The purchase and select buttons are hooked up by this script, so don't
///    add them to OnClick yourself.
///  - The character on screen needs a SkinApplier.
/// </summary>
public class SkinSelector : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SkinLibrary library;
    [SerializeField] private TMP_Text nameText;

    [Header("Owned Skins")]
    [Tooltip("Wears the shown skin. Hidden while the shown skin is locked or already being worn. Must not be this object or a parent of it.")]
    [SerializeField] private Button selectButton;
    [Tooltip("Optional. An object (such as a 'Selected' text) shown only while the shown skin is the one being worn.")]
    [SerializeField] private GameObject selectedLabel;

    [Header("Locked Skins")]
    [Tooltip("Optional. One object (with the price text and purchase button as children) shown only while the shown skin is locked.")]
    [SerializeField] private GameObject purchasePanel;
    [Tooltip("Optional. Shows the shown skin's price.")]
    [SerializeField] private TMP_Text priceText;
    [Tooltip("How the price is written. {0} is replaced by the number of coins, e.g. 'Buy for {0} coins'.")]
    [SerializeField] private string priceFormat = "{0}";
    [Tooltip("The purchase button. It's disabled while the player can't afford the skin.")]
    [SerializeField] private Button purchaseButton;

    private int index;
    private CoinManager coins;

    private void OnEnable()
    {
        if (selectButton != null) selectButton.onClick.AddListener(SelectCurrent);
        if (purchaseButton != null) purchaseButton.onClick.AddListener(PurchaseCurrent);
        PlayerSkins.OnSelectionChanged += ShowSelected;
        WatchCoins();

        if (library == null || library.Count == 0)
        {
            Debug.LogWarning("SkinSelector: no Skin Library assigned, or it has no skins.", this);
        }

        ShowSelected();
    }

    private void Start()
    {
        // If this menu is already open when the scene loads, OnEnable can run
        // before the CoinManager is ready.
        WatchCoins();
        RefreshDisplay();
    }

    private void OnDisable()
    {
        if (selectButton != null) selectButton.onClick.RemoveListener(SelectCurrent);
        if (purchaseButton != null) purchaseButton.onClick.RemoveListener(PurchaseCurrent);
        PlayerSkins.OnSelectionChanged -= ShowSelected;

        if (coins != null) coins.OnCoinsChanged.RemoveListener(OnCoinsChanged);
        coins = null;

        // Ends the preview, so a skin that was only looked at comes off.
        PlayerSkins.Refresh();
    }

    // So the purchase button greys out/in as the coin total changes.
    private void WatchCoins()
    {
        if (coins != null || CoinManager.Instance == null) return;

        coins = CoinManager.Instance;
        coins.OnCoinsChanged.AddListener(OnCoinsChanged);
    }

    private void OnCoinsChanged(int total)
    {
        RefreshDisplay();
    }

    public void Next()
    {
        Step(1);
    }

    public void Previous()
    {
        Step(-1);
    }

    /// <summary>Wears the shown skin and saves it, if it's owned.</summary>
    public void SelectCurrent()
    {
        PlayerSkins.Select(library, GetShown());
    }

    /// <summary>Buys the shown skin if it's locked and affordable, and wears it.</summary>
    public void PurchaseCurrent()
    {
        SkinLibrary.SkinEntry skin = GetShown();
        if (PlayerSkins.TryPurchase(library, skin))
        {
            PlayerSkins.Select(library, skin);
        }
    }

    private void Step(int direction)
    {
        if (library == null || library.Count == 0) return;

        // Wraps around at both ends.
        index = (index + direction + library.Count) % library.Count;
        RefreshDisplay();
        PlayerSkins.Preview(GetShown());
    }

    private SkinLibrary.SkinEntry GetShown()
    {
        return library != null ? library.Get(index) : null;
    }

    private void ShowSelected()
    {
        index = PlayerSkins.GetSelectedIndex(library);
        RefreshDisplay();
    }

    private void RefreshDisplay()
    {
        SkinLibrary.SkinEntry skin = GetShown();
        bool owned = PlayerSkins.IsOwned(library, skin);
        bool worn = owned && index == PlayerSkins.GetSelectedIndex(library);

        if (nameText != null) nameText.text = skin != null ? skin.skinName : "No skins";
        if (selectButton != null) selectButton.gameObject.SetActive(owned && !worn);
        if (selectedLabel != null) selectedLabel.SetActive(worn);
        if (purchasePanel != null) purchasePanel.SetActive(skin != null && !owned);

        if (priceText != null && skin != null)
        {
            // A plain replace rather than string.Format, so a typo in the
            // format text can't throw an error.
            priceText.text = priceFormat.Replace("{0}", skin.coinPrice.ToString());
        }

        if (purchaseButton != null)
        {
            purchaseButton.interactable = skin != null && !owned && PlayerSkins.CanAfford(skin);
        }
    }
}
