using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class FishCatchUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] Image resultImage;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text descText;
    [SerializeField] TMP_Text priceText;
    [SerializeField] TMP_Text ageText;
    [SerializeField] TMP_Text locationText;
    [SerializeField] Button keepBtn;
    [SerializeField] Button releaseBtn;
	[SerializeField] Button closeBtn;   // NEW: shown in info-only mode

    // Assigned by FishingMinigameUI at runtime when this popup is spawned
    [HideInInspector] public GameObject boatInventoryPanel;
    [HideInInspector] public BoatInventoryBridge bridge;

    // Data of the caught fish
    FishData fish;
    bool isJuvenile;

    public void Setup(FishData data, bool juvenile)
    {
        // assign first
        fish = data;
        isJuvenile = juvenile;

        // ---------- UI Fill ----------
        if (resultImage)
        {
            resultImage.sprite = fish ? fish.fishSprite : null;
            resultImage.type = Image.Type.Simple;
            resultImage.preserveAspect = true;
            resultImage.rectTransform.sizeDelta = new Vector2(380, 380); // keep inside prefab box
            resultImage.raycastTarget = false; // popup art shouldn't block clicks
        }

        if (nameText) nameText.text = fish ? fish.fishName : "Unknown Fish";
        if (descText) descText.text = fish ? fish.shortDescription : "";
        if (priceText) priceText.text = fish ? $"{fish.baseSellPrice} PHP" : "";
        if (ageText) ageText.text = juvenile ? "Juvenile" : "Adult";
        if (locationText) locationText.text = fish ? (string.IsNullOrEmpty(fish.location) ? "Unknown Location" : fish.location) : "";

        // ---------- Buttons (prevent duplicate listeners) ----------
        if (keepBtn)
        {
            keepBtn.onClick.RemoveListener(OnKeep);
            keepBtn.onClick.AddListener(OnKeep);
            keepBtn.interactable = true;
        }
        if (releaseBtn)
        {
            releaseBtn.onClick.RemoveListener(OnRelease);
            releaseBtn.onClick.AddListener(OnRelease);
            releaseBtn.interactable = true;
        }
        if (closeBtn)
        {
            closeBtn.onClick.RemoveAllListeners();
            closeBtn.onClick.AddListener(Close);
            closeBtn.gameObject.SetActive(false);
        }
    }

    // NEW: Info-only mode (no keep/release, just Close)
    public void SetupInfoOnly(FishData data, bool juvenile)
    {
        Setup(data, juvenile);
        if (keepBtn) keepBtn.gameObject.SetActive(false);
        if (releaseBtn) releaseBtn.gameObject.SetActive(false);
        if (closeBtn) { closeBtn.gameObject.SetActive(true); closeBtn.interactable = true; }
    }

    void OnKeep()
    {
        // SFX: keep button
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("MenuButton");

        Debug.Log($"[FishCatchUI] OnKeep called for {fish?.fishName ?? "null fish"}, juvenile: {isJuvenile}");

        // Show warning notification for keeping juvenile fish BEFORE karma effects
        if (isJuvenile && NotificationManager.Instance != null)
        {
            NotificationManager.Instance.ShowNotification(NotificationManager.NotificationType.Warning_KeepJuvenile, 
                                                         "warning_keepjuvenile_first");
            Debug.Log("[FishCatchUI] Showing keep juvenile warning notification");
        }

        Debug.Log($"[FishCatchUI] Bridge reference: {bridge != null}, BoatInventoryPanel: {boatInventoryPanel != null}");

        if (boatInventoryPanel) boatInventoryPanel.SetActive(true);
        bool armed = false;
        if (bridge)
        {
            Debug.Log("[FishCatchUI] Calling bridge.RebuildFromGlobal()");
            bridge.RebuildFromGlobal();              // make sure items are shown
            
            Debug.Log($"[FishCatchUI] Calling bridge.BeginAddCatch() for {fish?.fishName ?? "null fish"}");
            armed = bridge.BeginAddCatch(fish, isJuvenile);  // arm the placement ghost
            Debug.Log($"[FishCatchUI] BeginAddCatch result: {armed}");
        }
        else
        {
            Debug.LogError("[FishCatchUI] Bridge is null - cannot place fish!");
        }

        // SFX: only if arming succeeded (avoid desync)
        if (armed && SoundEffectsManager.Instance != null)
        {
            Debug.Log("[FishCatchUI] Playing PlaceFish SFX");
            SoundEffectsManager.Instance.PlaySoundEffect("PlaceFish");
        }
        else if (!armed)
        {
            Debug.LogWarning("[FishCatchUI] Placement not armed - PlaceFish SFX skipped");
        }

        // CRITICAL: Start placement verification before closing UI
        if (armed && bridge != null)
        {
            StartCoroutine(VerifyPlacementAndClose());
        }
        else
        {
            // If placement failed to arm or bridge is null, try automatic placement as fallback
            if (bridge != null)
            {
                Debug.LogWarning("[FishCatchUI] Placement arming failed - attempting automatic placement fallback");
                bool autoPlaced = bridge.TryAutomaticPlacement();
                if (autoPlaced)
                {
                    Debug.Log("[FishCatchUI] Automatic placement fallback successful");
                }
                else
                {
                    Debug.LogError("[FishCatchUI] Both manual and automatic placement failed!");
                }
            }
            else
            {
                // Bridge is null but we have fish data - try to find bridge and do automatic placement
                Debug.LogWarning("[FishCatchUI] Bridge is null but fish data available - attempting to find bridge and do automatic placement");
                var foundBridge = FindObjectOfType<BoatInventoryBridge>(true);
                if (foundBridge != null)
                {
                    Debug.Log("[FishCatchUI] Found bridge, attempting automatic placement");
                    // Set up the bridge with the fish data for automatic placement
                    foundBridge.RebuildFromGlobal();
                    foundBridge.BeginAddCatch(fish, isJuvenile);
                    bool autoPlaced = foundBridge.TryAutomaticPlacement();
                    if (autoPlaced)
                    {
                        Debug.Log("[FishCatchUI] Automatic placement successful with found bridge");
                        // Play SFX for successful placement
                        if (SoundEffectsManager.Instance != null)
                        {
                            SoundEffectsManager.Instance.PlaySoundEffect("PlaceFish");
                        }
                    }
                    else
                    {
                        Debug.LogError("[FishCatchUI] Automatic placement failed even with found bridge!");
                    }
                }
                else
                {
                    Debug.LogError("[FishCatchUI] No BoatInventoryBridge found in scene - cannot place fish automatically!");
                }
            }
            Close();
        }
    }

    /// <summary>
    /// Verifies that placement was successful and triggers fallback if needed
    /// Waits for manual placement, then checks if it succeeded
    /// </summary>
    private IEnumerator VerifyPlacementAndClose()
    {
        Debug.Log("[FishCatchUI] Starting placement verification process");
        
        // Wait a short time for manual placement to complete
        yield return new WaitForSeconds(0.5f);
        
        // Check if the fish was actually placed in the inventory
        bool fishPlaced = bridge != null && bridge.WasFishPlaced(fish, isJuvenile);
        
        if (!fishPlaced)
        {
            Debug.LogWarning("[FishCatchUI] Fish not found in inventory - triggering automatic placement fallback");
            
            // Try automatic placement as fallback
            if (bridge != null)
            {
                bool autoPlaced = bridge.TryAutomaticPlacement();
                if (autoPlaced)
                {
                    Debug.Log("[FishCatchUI] Automatic placement fallback successful");
                }
                else
                {
                    Debug.LogError("[FishCatchUI] Both manual and automatic placement failed!");
                }
            }
        }
        else
        {
            Debug.Log("[FishCatchUI] Fish successfully placed in inventory");
        }
        
        // Close the UI after verification
        Close();
    }

    /// <summary>
    /// Public method to trigger automatic placement safeguard
    /// Called when starting new fishing activities to ensure no items are lost
    /// </summary>
    public static void TriggerPlacementSafeguard()
    {
        var bridge = FindObjectOfType<BoatInventoryBridge>(true);
        if (bridge != null)
        {
            Debug.Log("[FishCatchUI] Triggering placement safeguard from external call");
            bridge.TriggerPlacementSafeguard();
        }
        else
        {
            Debug.LogWarning("[FishCatchUI] No BoatInventoryBridge found for placement safeguard");
        }
    }

    /// <summary>
    /// Debug method to test placement verification
    /// Can be called from inspector or other scripts
    /// </summary>
    [ContextMenu("Test Placement Verification")]
    public void TestPlacementVerification()
    {
        if (fish != null && bridge != null)
        {
            bool placed = bridge.WasFishPlaced(fish, isJuvenile);
            Debug.Log($"[FishCatchUI] Test: Fish {fish.fishName} (juvenile: {isJuvenile}) placed: {placed}");
        }
        else
        {
            Debug.LogWarning("[FishCatchUI] Test: No fish data or bridge available for testing");
        }
    }


    void OnRelease()
    {
        // SFX: release button
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("MenuButton");

        // Debug logging
        Debug.Log($"[FishCatchUI] OnRelease called - Fish: {fish?.fishName}, Juvenile: {isJuvenile}");

        // Karma changes only for juvenile fish
        if (isJuvenile)
        {
            // Releasing juvenile fish is good behavior - decrease karma by 2
            Debug.Log("[FishCatchUI] Juvenile fish released - decreasing karma by 2");
            GameManager.Instance?.ChangeKarma(-2);
        }
        // Adult fish release has no karma change
        
        // Track achievement for releasing endangered fish
        if (fish != null && fish.isEndangered && AchievementIntegration.Instance != null)
        {
            AchievementIntegration.Instance.OnEndangeredFishReleased(fish);
        }
        
        Close();
    }

    void Close() => Destroy(gameObject);
}
