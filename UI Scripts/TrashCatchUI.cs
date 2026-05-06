using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class TrashCatchUI : MonoBehaviour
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


    FishData trash;

    public void Setup(FishData data)
    {
        trash = data;

        resultImage.sprite = trash.fishSprite;
        nameText.text = trash.fishName;
        descText.text = trash.shortDescription;
        priceText.text = $"{trash.baseSellPrice} PHP";
        if (locationText) locationText.text = string.IsNullOrEmpty(trash.location) ? "Unknown Location" : trash.location;

        // ---------- Buttons (prevent duplicate listeners) ----------
        if (keepBtn)
        {
            keepBtn.onClick.RemoveListener(OnKeep);
            keepBtn.onClick.AddListener(OnKeep);
            keepBtn.interactable = true;
        }
        if (throwBtn)
        {
            throwBtn.onClick.RemoveListener(OnThrow);
            throwBtn.onClick.AddListener(OnThrow);
            throwBtn.interactable = true;
        }
        if (closeBtn)
        {
            closeBtn.onClick.RemoveAllListeners();
            closeBtn.onClick.AddListener(Close);
            closeBtn.gameObject.SetActive(false);
        }
    }

    // NEW: info-only variant (no keep/throw actions from inventory)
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

        Debug.Log($"[TrashCatchUI] OnKeep called for {trash?.fishName ?? "null trash"}");
        Debug.Log($"[TrashCatchUI] Bridge reference: {bridge != null}, BoatInventoryPanel: {boatInventoryPanel != null}");

        if (boatInventoryPanel) boatInventoryPanel.SetActive(true);
        bool armed = false;
        if (bridge)
        {
            Debug.Log("[TrashCatchUI] Calling bridge.RebuildFromGlobal()");
            bridge.RebuildFromGlobal();              // make sure items are shown
            
            Debug.Log($"[TrashCatchUI] Calling bridge.BeginAddCatch() for {trash?.fishName ?? "null trash"}");
            armed = bridge.BeginAddCatch(trash, false);     // arm the placement ghost
            Debug.Log($"[TrashCatchUI] BeginAddCatch result: {armed}");
        }
        else
        {
            Debug.LogError("[TrashCatchUI] Bridge is null - cannot place trash!");
        }

        // SFX: only if arming succeeded (avoid desync)
        if (armed && SoundEffectsManager.Instance != null)
        {
            Debug.Log("[TrashCatchUI] Playing PlaceFish SFX");
            SoundEffectsManager.Instance.PlaySoundEffect("PlaceFish");
        }
        else if (!armed)
        {
            Debug.LogWarning("[TrashCatchUI] Placement not armed - PlaceFish SFX skipped");
        }

        // Player catches and keeps trash - pollution minus 1
        GameManager.Instance.ReducePollution(1);
        
        // CRITICAL: Start placement verification before closing UI (same as FishCatchUI)
        if (armed && bridge != null)
        {
            StartCoroutine(VerifyPlacementAndClose());
        }
        else
        {
            // If placement failed to arm or bridge is null, try automatic placement as fallback
            if (bridge != null)
            {
                Debug.LogWarning("[TrashCatchUI] Placement arming failed - attempting automatic placement fallback");
                bool autoPlaced = bridge.TryAutomaticPlacement();
                if (autoPlaced)
                {
                    Debug.Log("[TrashCatchUI] Automatic placement fallback successful");
                }
                else
                {
                    Debug.LogError("[TrashCatchUI] Both manual and automatic placement failed!");
                }
            }
            else
            {
                // Bridge is null but we have trash data - try to find bridge and do automatic placement
                Debug.LogWarning("[TrashCatchUI] Bridge is null but trash data available - attempting to find bridge and do automatic placement");
                var foundBridge = FindObjectOfType<BoatInventoryBridge>(true);
                if (foundBridge != null)
                {
                    Debug.Log("[TrashCatchUI] Found bridge, attempting automatic placement");
                    // Set up the bridge with the trash data for automatic placement
                    foundBridge.RebuildFromGlobal();
                    foundBridge.BeginAddCatch(trash, false);
                    bool autoPlaced = foundBridge.TryAutomaticPlacement();
                    if (autoPlaced)
                    {
                        Debug.Log("[TrashCatchUI] Automatic placement successful with found bridge");
                        // Play SFX for successful placement
                        if (SoundEffectsManager.Instance != null)
                        {
                            SoundEffectsManager.Instance.PlaySoundEffect("PlaceFish");
                        }
                    }
                    else
                    {
                        Debug.LogError("[TrashCatchUI] Automatic placement failed even with found bridge!");
                    }
                }
                else
                {
                    Debug.LogError("[TrashCatchUI] No BoatInventoryBridge found in scene - cannot place trash automatically!");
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
        Debug.Log("[TrashCatchUI] Starting placement verification process");
        
        // Wait a short time for manual placement to complete
        yield return new WaitForSeconds(0.5f);
        
        // Check if the trash was actually placed in the inventory
        bool trashPlaced = bridge != null && bridge.WasFishPlaced(trash, false);
        
        if (!trashPlaced)
        {
            Debug.LogWarning("[TrashCatchUI] Trash not found in inventory - triggering automatic placement fallback");
            
            // Try automatic placement as fallback
            if (bridge != null)
            {
                bool autoPlaced = bridge.TryAutomaticPlacement();
                if (autoPlaced)
                {
                    Debug.Log("[TrashCatchUI] Automatic placement fallback successful");
                }
                else
                {
                    Debug.LogError("[TrashCatchUI] Both manual and automatic placement failed!");
                }
            }
        }
        else
        {
            Debug.Log("[TrashCatchUI] Trash successfully placed in inventory");
        }
        
        // Close the UI after verification
        Close();
    }

    /// <summary>
    /// Public method to trigger automatic placement safeguard
    /// Called when starting new collecting activities to ensure no items are lost
    /// </summary>
    public static void TriggerPlacementSafeguard()
    {
        var bridge = FindObjectOfType<BoatInventoryBridge>(true);
        if (bridge != null)
        {
            Debug.Log("[TrashCatchUI] Triggering placement safeguard from external call");
            bridge.TriggerPlacementSafeguard();
        }
        else
        {
            Debug.LogWarning("[TrashCatchUI] No BoatInventoryBridge found for placement safeguard");
        }
    }

    void OnThrow()
    {
        // SFX: throw button
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("MenuButton");

        // Show warning notification for throwing trash BEFORE any effects
        if (NotificationManager.Instance != null)
        {
            NotificationManager.Instance.ShowNotification(NotificationManager.NotificationType.Warning_ThrowTrash, 
                                                         "warning_throwtrash_first");
            Debug.Log("[TrashCatchUI] Showing throw trash warning notification");
        }

        // Player throws trash back into water - no pollution change
        // Pollution only decreases when trash is kept (collected)
        
        // Play move sound effect
        if (SoundEffectsManager.Instance)
            SoundEffectsManager.Instance.PlaySoundEffect("MoveItem");
            
        Close();
    }

    void Close() => Destroy(gameObject);
}
