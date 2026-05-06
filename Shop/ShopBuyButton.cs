using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopBuyButton : MonoBehaviour
{
    [Header("What this button sells")]
    public RigUsableData item;            // gear
    public EngineData engine;             // engine

    [Header("Buyer (fallback path)")]
    public ShopBuyer buyer;               // existing ShopBuyer (optional fallback)

    [Header("UI")]
    public Button button;                 // this Button
    public TMP_Text priceLabel;           // optional "PHP ###" label
    public bool disableIfInsufficient = true;

    [Header("Close panel on click")]
    [Tooltip("Panel GameObject to hide when Buy is clicked.")]
    public GameObject panelToClose;
    [Tooltip("SetActive(false) or Destroy()")]
    public bool deactivateInsteadOfDestroy = true;
    [Tooltip("Delay (seconds) before closing�use 0 unless you want a tiny visual grace.")]
    public float closeDelay = 0f;

    [Header("Simple hand-place (preferred)")]
    [Tooltip("Assign the bridge on the rig panel to use FishCatch-style placement. If empty, we fallback to ShopBuyer.")]
    public RigShopPlacementBridge simpleBridge;
    [Tooltip("If true, player can place multiple copies after one Buy. Coins are deducted per placement.")]
    public bool multiPlace = false;

    void Reset()
    {
        button = GetComponent<Button>();
        priceLabel = GetComponentInChildren<TMP_Text>();
    }

    void OnEnable()
    {
        if (item != null && engine != null)
            Debug.LogWarning("[ShopBuyButton] Both 'item' and 'engine' are assigned. Using ENGINE.");

        if (priceLabel) priceLabel.text = $"PHP {GetPrice()}";
        RefreshCoins();

        if (button)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnClick);
        }

        if (simpleBridge) simpleBridge.stayArmedForMultiple = multiPlace;
    }

    int GetPrice()
    {
        if (engine) return Mathf.Max(0, engine.price);
        if (item) return Mathf.Max(0, item.price);
        return 0;
    }

    public void RefreshCoins()
    {
        if (!button) return;
        if (!disableIfInsufficient) { button.interactable = true; return; }

        int coins = PlayerCoinsManager.Instance ? PlayerCoinsManager.Instance.Coins : 0;
        button.interactable = coins >= GetPrice();
    }

    void OnClick()
    {
        // Play buy sound effect
        if (SoundEffectsManager.Instance)
            SoundEffectsManager.Instance.PlaySoundEffect("BuyItem");

        // Preferred: simple hand-place
        if (simpleBridge)
        {
            if (engine) simpleBridge.BeginAddEngine(engine);
            else if (item) simpleBridge.BeginAddGear(item);
            else Debug.LogWarning("[ShopBuyButton] No item/engine assigned.");
            ClosePanelIfAny();
            return;
        }

        // Fallback: old ShopBuyer route
        if (!buyer)
        {
            Debug.LogWarning("[ShopBuyButton] No SimpleBridge or Buyer wired.");
        }
        else if (engine)
        {
            buyer.BuyEngine(engine);
        }
        else if (item)
        {
            buyer.BuyGear(item);
        }
        else
        {
            Debug.LogWarning("[ShopBuyButton] No item/engine assigned.");
        }

        ClosePanelIfAny();
    }

    void ClosePanelIfAny()
    {
        if (!panelToClose) return;

        if (closeDelay <= 0f) CloseNow();
        else Invoke(nameof(CloseNow), closeDelay);
    }

    void CloseNow()
    {
        if (!panelToClose) return;
        if (deactivateInsteadOfDestroy) panelToClose.SetActive(false);
        else Destroy(panelToClose);
    }

    // Hook this to ShopSeller.onCoinsTotal so buttons enable/disable after selling
    public void OnCoinsTotal(int newTotal) { RefreshCoins(); }
}
