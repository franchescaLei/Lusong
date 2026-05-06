using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Minimal bridge to show a tiny panel with:
///   - Survey button (always)
///   - Leave Collector button (only if allowed)
/// Wire this to a small Canvas panel in your gameplay UI.
/// </summary>
public class TrashSpotUIBridge : MonoBehaviour
{
    public static TrashSpotUIBridge Instance { get; private set; }

    [Header("UI")]
    public GameObject panelRoot;     // the small panel root
    public Button surveyButton;
    public Button leaveCollectorButton;
    public TMP_Text stockLabel;      // optional: "High/Medium/Low/Empty"

    static TrashSpot activeSpot;
    static bool canLeaveCollector;

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        HideInternal();
    }

    // Called by TrashSpot when player enters a node
    public static void ShowFor(TrashSpot spot, bool hasCollector, string stock)
    {
        Debug.Log($"[TrashSpotUIBridge] ShowFor called - Instance: {Instance != null}, Spot: {spot != null}");
        
        if (!Instance || !spot) 
        {
            Debug.LogError($"[TrashSpotUIBridge] Cannot show UI - Instance: {Instance != null}, Spot: {spot != null}");
            return;
        }
        
        activeSpot = spot;
        canLeaveCollector = hasCollector;
        
        Debug.Log($"[TrashSpotUIBridge] Setting panelRoot active - panelRoot: {Instance.panelRoot != null}");
        Instance.panelRoot?.SetActive(true);

        if (Instance.stockLabel) Instance.stockLabel.text = stock;

        // Clear old listeners
        if (Instance.surveyButton)
        {
            Instance.surveyButton.onClick.RemoveAllListeners();
            Instance.surveyButton.onClick.AddListener(() => activeSpot?.OnPressedSurvey());
            Debug.Log("[TrashSpotUIBridge] Survey button listeners set up");
        }
        else
        {
            Debug.LogError("[TrashSpotUIBridge] Survey button is null!");
        }

        if (Instance.leaveCollectorButton)
        {
            Instance.leaveCollectorButton.gameObject.SetActive(canLeaveCollector);
            Instance.leaveCollectorButton.onClick.RemoveAllListeners();
            Instance.leaveCollectorButton.onClick.AddListener(() => activeSpot?.OnPressedLeaveCollector());
        }
    }

    // Called by TrashSpot when player exits
    public static void Hide()
    {
        if (!Instance) return;
        Instance.HideInternal();
        activeSpot = null;
        canLeaveCollector = false;
    }

    // Optional: let spot update stock label while panel is open
    public static void RefreshStock(TrashSpot spot, string stock)
    {
        if (!Instance || !Instance.panelRoot || !Instance.panelRoot.activeSelf) return;
        if (activeSpot != spot) return;
        if (Instance.stockLabel) Instance.stockLabel.text = stock;
    }

    void HideInternal()
    {
        if (panelRoot) panelRoot.SetActive(false);
        if (stockLabel) stockLabel.text = "";
        if (surveyButton) surveyButton.onClick.RemoveAllListeners();
        if (leaveCollectorButton) leaveCollectorButton.onClick.RemoveAllListeners();
    }
}
