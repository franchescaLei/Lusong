using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BoatRepairButton : MonoBehaviour
{
    [Header("UI")]
    public Button button;
    public TMP_Text priceLabel;       // e.g., "Repair PHP 200"

    [Header("Pricing")]
    public int pricePerLife = 100;

    [Header("Optional feedback")]
    public ShopOneLinerUI oneLiner;   // hook for texts on the shop panel
    public string notEnoughKey = "Buy_NotEnough";
    public string successKey = "Repair_Success";

    GameManager GM => GameManager.Instance;
    PlayerCoinsManager Coins => PlayerCoinsManager.Instance;

    void Reset()
    {
        button = GetComponent<Button>();
        if (!priceLabel) priceLabel = GetComponentInChildren<TMP_Text>();
    }

    void OnEnable()
    {
        if (button)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnClick);
        }
        if (GM) GM.onLivesChanged += OnLivesChanged;
        Refresh();
        // Light polling to also react to coin changes even if nobody fires an event
        InvokeRepeating(nameof(Refresh), 0.25f, 0.25f);
    }

    void OnDisable()
    {
        if (button) button.onClick.RemoveAllListeners();
        if (GM) GM.onLivesChanged -= OnLivesChanged;
        CancelInvoke(nameof(Refresh));
    }

    void OnLivesChanged(int cur, int max) => Refresh();

    int CurrentCost()
    {
        if (!GM) return 0;
        return GM.DamageTaken * pricePerLife;
    }

    void Refresh()
    {
        int cost = CurrentCost();
        if (priceLabel) priceLabel.text = cost > 0 ? $"Repair PHP {cost}" : "Fully Repaired";
        bool canAfford = Coins != null && Coins.Coins >= cost;
        if (button) button.interactable = (cost > 0) && canAfford;
    }

    void OnClick()
    {
        int cost = CurrentCost();                   // damage * pricePerLife
        if (cost <= 0) { oneLiner?.ShowKey("Repair_None"); return; }

        if (Coins == null || Coins.Coins < cost)
        {
            oneLiner?.ShowKey(notEnoughKey);
            Refresh();
            return;
        }

		// Play repair sound effect
		if (SoundEffectsManager.Instance)
			SoundEffectsManager.Instance.PlaySoundEffect("RepairAll");

		// 1) Pay
        Coins.AddCoins(-cost);
        Coins.RefreshUI();

        // 2) Repair real lives
        GM.RepairAllLives();                        // <-- sets currentLives=maxLives + UpdateHeartsUI()

        // 3) Optional feedback
        oneLiner?.ShowKey(successKey);

        // 4) Refresh button label/interactability
        Refresh();
    }

}
