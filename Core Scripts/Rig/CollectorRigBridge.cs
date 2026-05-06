using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Unified bridge between rig inventory and collector deployment system
/// Handles the deploy button functionality for both trash and oil collectors
/// </summary>
public class CollectorRigBridge : MonoBehaviour
{
    [Header("UI References")]
    public Button deployButton;
    public GameObject deployButtonContainer;
    
    [Header("References")]
    public CollectorDeployer deployer;
    
    private int currentCollectorGridId = -1; // Store grid ID instead of item reference
    
    void Start()
    {
        if (deployButton != null)
            deployButton.onClick.AddListener(OnDeployButtonClicked);
            
        if (deployButtonContainer != null)
            deployButtonContainer.SetActive(false);
            
        // Auto-find CollectorDeployer if not assigned
        if (deployer == null)
        {
            deployer = CollectorDeployer.Instance;
            if (deployer == null)
            {
                Debug.LogWarning("[CollectorRigBridge] No CollectorDeployer found! Please assign one in the inspector.");
            }
        }
    }
    
    void Update()
    {
        // Check if we should show deploy button
        CheckForDeployableCollector();
    }
    
    /// <summary>
    /// Called when a collector is selected in the rig inventory (unified for both trash and oil)
    /// </summary>
    public void OnCollectorSelected(RigGearInventoryItem collectorItem)
    {
        Debug.Log($"[CollectorRigBridge] OnCollectorSelected called. collectorItem: {(collectorItem != null ? "not null" : "null")}");
        
        if (collectorItem == null)
        {
            Debug.LogWarning("[CollectorRigBridge] collectorItem is null in OnCollectorSelected");
            return;
        }
        
        Debug.Log($"[CollectorRigBridge] collectorItem.data: {(collectorItem.data != null ? "not null" : "null")}");
        
        if (collectorItem.data == null)
        {
            Debug.LogError("[CollectorRigBridge] collectorItem.data is null in OnCollectorSelected! This should not happen.");
            return;
        }
        
        // Check if this is a collector (trash or oil)
        bool isCollector = IsCollectorItem(collectorItem.data.kind);
        
        if (isCollector)
        {
            // Store the grid ID instead of the item reference (persistent across scene transitions)
            currentCollectorGridId = collectorItem.gridId;
            ShowDeployButton();
            
            string collectorType = GetCollectorTypeName(collectorItem.data.kind);
            Debug.Log($"[CollectorRigBridge] {collectorType} collector selected: {collectorItem.data.displayName} (gridId: {collectorItem.gridId})");
        }
        else
        {
            currentCollectorGridId = -1;
            HideDeployButton();
        }
    }
    
    /// <summary>
    /// Called when no item is selected or a non-collector is selected
    /// </summary>
    public void OnNoCollectorSelected()
    {
        currentCollectorGridId = -1;
        HideDeployButton();
    }
    
    private bool IsCollectorItem(RigGearKind kind)
    {
        return kind == RigGearKind.TrashCollectorV1 || 
               kind == RigGearKind.TrashCollectorV2 ||
               kind == RigGearKind.OilCollectorV1 || 
               kind == RigGearKind.OilCollectorV2 ||
               kind == RigGearKind.SmallBubo ||
               kind == RigGearKind.Bungsod;
    }
    
    private string GetCollectorTypeName(RigGearKind kind)
    {
        if (kind == RigGearKind.TrashCollectorV1 || kind == RigGearKind.TrashCollectorV2)
            return "Trash";
        else if (kind == RigGearKind.OilCollectorV1 || kind == RigGearKind.OilCollectorV2)
            return "Oil";
        else if (kind == RigGearKind.SmallBubo)
            return "Bubo";
        else if (kind == RigGearKind.Bungsod)
            return "Bungsod";
        return "Unknown";
    }
    
    private void CheckForDeployableCollector()
    {
        // This method can be used for additional checks if needed
        // For now, the selection logic is handled by OnCollectorSelected/OnNoCollectorSelected
    }
    
    private void ShowDeployButton()
    {
        if (deployButtonContainer != null)
            deployButtonContainer.SetActive(true);
    }
    
    private void HideDeployButton()
    {
        if (deployButtonContainer != null)
            deployButtonContainer.SetActive(false);
    }
    
    public void OnDeployButtonClicked()
    {
        Debug.Log($"[CollectorRigBridge] Deploy button clicked. currentCollectorGridId: {currentCollectorGridId}");
        
        if (currentCollectorGridId == -1)
        {
            Debug.LogWarning("[CollectorRigBridge] No collector item selected for deployment");
            return;
        }
        
        // Reconstruct the collector item from the grid ID
        var collectorItem = GetCollectorItemFromGridId(currentCollectorGridId);
        if (collectorItem == null)
        {
            Debug.LogError($"[CollectorRigBridge] Could not find collector item at grid ID {currentCollectorGridId}! Cannot deploy.");
            return;
        }
        
        Debug.Log($"[CollectorRigBridge] collectorItem.data: {(collectorItem.data != null ? "not null" : "null")}");
        
        if (collectorItem.data == null)
        {
            Debug.LogError("[CollectorRigBridge] Collector item data is null! Cannot deploy.");
            return;
        }
        
        if (deployer == null)
        {
            Debug.LogError("[CollectorRigBridge] No CollectorDeployer assigned!");
            return;
        }
        
        // Store the collector type before deployment (in case the item gets modified during deployment)
        string collectorType = GetCollectorTypeName(collectorItem.data.kind);
        Debug.Log($"[CollectorRigBridge] Attempting to deploy {collectorType} collector");
        
        // Attempt to deploy the collector
        bool success = deployer.DeployCollector(collectorItem);
        
        if (success)
        {
            Debug.Log($"[CollectorRigBridge] Successfully deployed {collectorType} collector");
            
            // Show feedback to player
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SendMessage("Toast", 
                    $"{collectorType} collector deployed!", 
                    SendMessageOptions.DontRequireReceiver);
            }
            
            // Clear selection
            currentCollectorGridId = -1;
            HideDeployButton();
        }
        else
        {
            Debug.LogError("[CollectorRigBridge] Failed to deploy collector");
            
            // Show error feedback to player
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SendMessage("Toast", 
                    "Failed to deploy collector!", 
                    SendMessageOptions.DontRequireReceiver);
            }
        }
    }
    
    /// <summary>
    /// Reconstruct the collector item from the stored grid ID (persistent across scene transitions)
    /// </summary>
    private RigGearInventoryItem GetCollectorItemFromGridId(int gridId)
    {
        // Try to find the item in the global inventory manager
        if (GlobalInventoryManager.I != null && GlobalInventoryManager.I.gearManager != null)
        {
            var gearItem = GlobalInventoryManager.I.FindGearByGridId(gridId);
            if (gearItem != null)
            {
                Debug.Log($"[CollectorRigBridge] Found collector item at grid ID {gridId} in global inventory");
                return gearItem;
            }
        }
        
        Debug.LogWarning($"[CollectorRigBridge] Could not find collector item at grid ID {gridId}");
        return null;
    }
}
