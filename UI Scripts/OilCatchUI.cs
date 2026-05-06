using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class OilCatchUI : MonoBehaviour
{
    [SerializeField] Image resultImage;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text descText;
    [SerializeField] TMP_Text priceText;
    [SerializeField] TMP_Text locationText;
    [SerializeField] Button keepBtn;
    [SerializeField] Button throwBtn;
    [SerializeField] Button closeBtn; // NEW: for info-only mode
    [HideInInspector] public GameObject boatInventoryPanel;
    [HideInInspector] public BoatInventoryBridge bridge;

    FishData oil;

    public void Setup(FishData data)
    {
        oil = data;

        resultImage.sprite = oil.fishSprite;
        nameText.text = oil.fishName;
        descText.text = oil.shortDescription;
        priceText.text = $"{oil.baseSellPrice} PHP";
        if (locationText) locationText.text = string.IsNullOrEmpty(oil.location) ? "Unknown Location" : oil.location;

        keepBtn.onClick.RemoveAllListeners();
        throwBtn.onClick.RemoveAllListeners();
        keepBtn.onClick.AddListener(OnKeep);
        throwBtn.onClick.AddListener(OnThrow);
        if (closeBtn)
        {
            closeBtn.onClick.RemoveAllListeners();
            closeBtn.onClick.AddListener(Close);
            closeBtn.gameObject.SetActive(false);
        }
    }

    // NEW: info-only variant for viewing from inventory
    public void SetupInfoOnly(FishData data)
    {
        Setup(data);
        if (keepBtn) keepBtn.gameObject.SetActive(false);
        if (throwBtn) throwBtn.gameObject.SetActive(false);
        if (closeBtn) { closeBtn.gameObject.SetActive(true); closeBtn.interactable = true; }
    }

    void OnKeep()
    {
        // SFX: keep button
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("MenuButton");

        if (boatInventoryPanel) boatInventoryPanel.SetActive(true);
        if (bridge)
        {
            bridge.RebuildFromGlobal();              // make sure items are shown
            bridge.BeginAddCatch(oil, false);       // arm the placement ghost
        }

        // Player catches and keeps oil - pollution minus 1
        GameManager.Instance.ReducePollution(1);
        Close();
    }

    void OnThrow()
    {
        // SFX: throw button
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("MenuButton");

        // Show warning notification for throwing oil BEFORE pollution effects
        if (NotificationManager.Instance != null)
        {
            NotificationManager.Instance.ShowNotification(NotificationManager.NotificationType.Warning_ThrowTrash, 
                                                         "warning_throwtrash_first");
            Debug.Log("[OilCatchUI] Showing throw trash/oil warning notification");
        }

        // Player throws oil from inventory - pollution plus 1 for each item thrown
        GameManager.Instance.IncreasePollution(1);
        
        // Play move sound effect
        if (SoundEffectsManager.Instance)
            SoundEffectsManager.Instance.PlaySoundEffect("MoveItem");
            
        Close();
    }

    void Close()
    {
        // SFX: close button
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("ClosePanel");
        
        Destroy(gameObject);
    }
}
