using UnityEngine;

public class InventoryTabsController : MonoBehaviour
{
    [Header("Buttons")]
    public UnityEngine.UI.Button InventoryButton;
    public UnityEngine.UI.Button RigButton;

    [Header("Panels")]
    public GameObject InventoryPanel;
    public GameObject RigPanel;

    [Header("UIs (optional)")]
    public InventoryUI inventoryUI;
    public InventoryUI rigUI;

    [Header("Bridges (optional)")]
    public BoatInventoryBridge boatBridge;
    public RigInventoryBridge rigBridge;
    public RigShopPlacementBridge rigShopBridge;
    
    [Header("Shop Hydrator (optional)")]
    public NGOShopInventoryHydrator shopHydrator;
    
    [Header("Collector (optional)")]
    public CollectorRigBridge collectorBridge;

    void Awake()
    {
        if (InventoryButton) InventoryButton.onClick.AddListener(() => { PlayTabSfx("OpenInventoryTab"); ShowInventoryTab(); });
        if (RigButton) RigButton.onClick.AddListener(() => { PlayTabSfx("OpenRigTab"); ShowRigTab(); });
    }

    public void ShowInventoryTab()
    {
        if (InventoryPanel) InventoryPanel.SetActive(true);
        if (RigPanel) RigPanel.SetActive(false);
        inventoryUI?.ClearSelection();
        rigUI?.ClearSelection();
        boatBridge?.RebuildFromGlobal();   // NEW
        shopHydrator?.RefreshAll();        // NEW: Refresh shop hydrator when showing inventory tab
    }

    public void ShowRigTab()
    {
        if (InventoryPanel) InventoryPanel.SetActive(false);
        if (RigPanel) RigPanel.SetActive(true);
        inventoryUI?.ClearSelection();
        rigUI?.ClearSelection();
        rigBridge?.RebuildFromGlobal();    // NEW
        
        // Show rig panel in shop bridge
        rigShopBridge?.ShowRigPanel();
        
        // NEW: Refresh shop hydrator when showing rig tab to ensure rig items are visible
        shopHydrator?.RefreshRig();
    }

    void PlayTabSfx(string effectName)
    {
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect(effectName);
    }
}
