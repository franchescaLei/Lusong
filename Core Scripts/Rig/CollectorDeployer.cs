using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Unified deployer for both trash and oil collectors
/// </summary>
public class CollectorDeployer : MonoBehaviour
{
    [Header("References")]
    public Transform boatTransform;
    public Transform collectorsParent; // Parent object for deployed collectors
    
    [Header("Deployment Settings")]
    public float deploymentDistance = 5f;
    public LayerMask waterLayerMask = 1; // Layer mask for water detection
    
    private List<CollectorInstance> deployedCollectors = new List<CollectorInstance>();
    
    public static CollectorDeployer Instance { get; private set; }
    
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    
    /// <summary>
    /// Deploy a collector from the rig inventory (unified for both trash and oil)
    /// </summary>
    public bool DeployCollector(RigGearInventoryItem collectorItem)
    {
        if (collectorItem?.data == null) return false;
        
        // Determine collector type and data
        CollectorInstance.CollectorType collectorType;
        TrashCollectorData trashData = null;
        OilCollectorData oilData = null;
        FishingCollectorData fishingData = null;
        
        if (collectorItem.data.kind == RigGearKind.TrashCollectorV1 || 
            collectorItem.data.kind == RigGearKind.TrashCollectorV2)
        {
            collectorType = CollectorInstance.CollectorType.Trash;
            trashData = FindTrashCollectorData(collectorItem.data.kind);
            if (trashData == null)
            {
                Debug.LogError($"[CollectorDeployer] No TrashCollectorData found for {collectorItem.data.kind}");
                return false;
            }
        }
        else if (collectorItem.data.kind == RigGearKind.OilCollectorV1 || 
                 collectorItem.data.kind == RigGearKind.OilCollectorV2)
        {
            collectorType = CollectorInstance.CollectorType.Oil;
            oilData = FindOilCollectorData(collectorItem.data.kind);
            if (oilData == null)
            {
                Debug.LogError($"[CollectorDeployer] No OilCollectorData found for {collectorItem.data.kind}");
                return false;
            }
        }
        else if (collectorItem.data.kind == RigGearKind.SmallBubo || 
                 collectorItem.data.kind == RigGearKind.Bungsod)
        {
            collectorType = CollectorInstance.CollectorType.Fishing;
            fishingData = FindFishingCollectorData(collectorItem.data.kind);
            if (fishingData == null)
            {
                Debug.LogError($"[CollectorDeployer] No FishingCollectorData found for {collectorItem.data.kind}");
                return false;
            }
        }
        else
        {
            Debug.LogWarning("[CollectorDeployer] Item is not a collector");
            return false;
        }
        
        // Calculate deployment position
        float deploymentDistance = collectorType == CollectorInstance.CollectorType.Trash ? 
            trashData.deploymentDistance : 
            collectorType == CollectorInstance.CollectorType.Oil ? 
            oilData.deploymentDistance : 
            fishingData.deploymentDistance;
        Vector3 deploymentPos = CalculateDeploymentPosition(deploymentDistance);
        
        // Spawn the collector instance
        GameObject collectorPrefab = collectorType == CollectorInstance.CollectorType.Trash ? 
            trashData.collectorPrefab : 
            collectorType == CollectorInstance.CollectorType.Oil ? 
            oilData.collectorPrefab : 
            fishingData.collectorPrefab;
        GameObject collectorObj = Instantiate(collectorPrefab, deploymentPos, Quaternion.identity, collectorsParent);
        CollectorInstance collectorInstance = collectorObj.GetComponent<CollectorInstance>();
        
        if (collectorInstance == null)
        {
            collectorInstance = collectorObj.AddComponent<CollectorInstance>();
        }
        
        // Initialize the collector
        collectorInstance.Initialize(collectorType, trashData, oilData, fishingData, collectorItem);
        deployedCollectors.Add(collectorInstance);
        
        // Remove from rig inventory
        RigGearInventoryManager.I?.RemoveByGridId(collectorItem.gridId);
        
        // Track achievement for traditional fishing method deployment
        if (AchievementIntegration.Instance != null)
        {
            if (collectorItem.data.kind == RigGearKind.SmallBubo || collectorItem.data.kind == RigGearKind.Bungsod)
            {
                AchievementIntegration.Instance.OnTraditionalFishingMethodUsed(collectorItem.data.kind);
                Debug.Log($"[CollectorDeployer] Tracked traditional fishing method: {collectorItem.data.kind}");
            }
        }
        
        string displayName = collectorType == CollectorInstance.CollectorType.Trash ? 
            trashData.displayName : 
            collectorType == CollectorInstance.CollectorType.Oil ? 
            oilData.displayName : 
            fishingData.displayName;
        Debug.Log($"[CollectorDeployer] Deployed {displayName} at {deploymentPos}");
        return true;
    }
    
    /// <summary>
    /// Retrieve a deployed collector back to inventory
    /// </summary>
    public bool RetrieveCollector(CollectorInstance collector)
    {
        if (collector == null || !deployedCollectors.Contains(collector)) return false;
        
        // Add back to rig inventory
        var gearItem = new RigGearInventoryItem
        {
            data = collector.OriginalGearData,
            usesRemaining = collector.OriginalGearItem.usesRemaining,
            rotSteps = collector.OriginalGearItem.rotSteps,
            gridId = -1 // Will be assigned by inventory system
        };
        
        // Find a free grid position
        int freeGridId = FindFreeGridPosition();
        if (freeGridId >= 0)
        {
            gearItem.gridId = freeGridId;
            gearItem.cells.Add(Vector2Int.zero); // 1x1 item
            
            // Register in rig inventory
            RigGearInventoryManager.I?.RegisterFromGrid(gearItem.data, freeGridId, gearItem.cells, gearItem.rotSteps);
            
            // Remove from deployed list and destroy
            deployedCollectors.Remove(collector);
            
            // Clear GameManager reference before destroying
            if (GameManager.Instance != null && GameManager.Instance.currentCollector == collector)
            {
                GameManager.Instance.currentCollector = null;
                GameManager.Instance.HideSurveyButton();
            }
            
            Destroy(collector.gameObject);
            
            Debug.Log($"[CollectorDeployer] Retrieved collector back to inventory");
            return true;
        }
        
        Debug.LogWarning("[CollectorDeployer] No free space in rig inventory");
        return false;
    }
    
    private Vector3 CalculateDeploymentPosition(float distance)
    {
        if (boatTransform == null) return Vector3.zero;
        
        // Get a random direction around the boat
        Vector3 randomDirection = Random.insideUnitCircle.normalized;
        randomDirection.z = randomDirection.y;
        randomDirection.y = 0;
        
        Vector3 deploymentPos = boatTransform.position + randomDirection * distance;
        
        // Try to find the water level using raycast or use boat's Y position
        float waterLevel = boatTransform.position.y;
        
        // Option 1: Use boat's Y position (assuming boat floats on water)
        deploymentPos.y = waterLevel;
        
        // Option 2: Raycast down to find water surface (uncomment if needed)
        // RaycastHit hit;
        // if (Physics.Raycast(deploymentPos + Vector3.up * 10f, Vector3.down, out hit, 20f, waterLayerMask))
        // {
        //     deploymentPos.y = hit.point.y;
        // }
        // else
        // {
        //     deploymentPos.y = waterLevel; // fallback to boat level
        // }
        
        Debug.Log($"[CollectorDeployer] Calculated deployment position: {deploymentPos} (boat at {boatTransform.position})");
        
        return deploymentPos;
    }
    
    private TrashCollectorData FindTrashCollectorData(RigGearKind kind)
    {
        // Load from Resources
        var collectors = Resources.LoadAll<TrashCollectorData>("TrashCollectors");
        
        foreach (var collector in collectors)
        {
            if ((kind == RigGearKind.TrashCollectorV1 && collector.idKey.Contains("V1")) ||
                (kind == RigGearKind.TrashCollectorV2 && collector.idKey.Contains("V2")))
            {
                return collector;
            }
        }
        
        return null;
    }
    
    private OilCollectorData FindOilCollectorData(RigGearKind kind)
    {
        // Load from Resources
        var collectors = Resources.LoadAll<OilCollectorData>("OilCollectors");
        
        foreach (var collector in collectors)
        {
            if ((kind == RigGearKind.OilCollectorV1 && collector.idKey.Contains("V1")) ||
                (kind == RigGearKind.OilCollectorV2 && collector.idKey.Contains("V2")))
            {
                return collector;
            }
        }
        
        return null;
    }
    
    private FishingCollectorData FindFishingCollectorData(RigGearKind kind)
    {
        // Load from Resources
        var collectors = Resources.LoadAll<FishingCollectorData>("FishingCollectors");
        
        foreach (var collector in collectors)
        {
            if ((kind == RigGearKind.SmallBubo && collector.gearKind == RigGearKind.SmallBubo) ||
                (kind == RigGearKind.Bungsod && collector.gearKind == RigGearKind.Bungsod))
            {
                return collector;
            }
        }
        
        return null;
    }
    
    private int FindFreeGridPosition()
    {
        if (RigGearInventoryManager.I == null) return -1;
        
        // Simple implementation - find first free grid position
        // You might want to implement a more sophisticated grid search
        for (int i = 0; i < 100; i++) // Assuming max 100 grid positions
        {
            if (!RigGearInventoryManager.I.IsOccupied(i))
            {
                return i;
            }
        }
        
        return -1;
    }
    
    public List<CollectorInstance> GetDeployedCollectors()
    {
        return new List<CollectorInstance>(deployedCollectors);
    }
    
    /// <summary>
    /// Get deployed collectors of a specific type
    /// </summary>
    public List<CollectorInstance> GetDeployedCollectors(CollectorInstance.CollectorType type)
    {
        var result = new List<CollectorInstance>();
        foreach (var collector in deployedCollectors)
        {
            if (collector.collectorType == type)
                result.Add(collector);
        }
        return result;
    }

    /// <summary>
    /// Collect all deployed collector data for saving
    /// </summary>
    public List<SaveSystem.CollectorData> CollectDeployedCollectors()
    {
        var collectorDataList = new List<SaveSystem.CollectorData>();
        
        foreach (var collector in deployedCollectors)
        {
            if (collector == null) continue;
            
            var collectorData = new SaveSystem.CollectorData
            {
                collectorType = collector.collectorType.ToString(),
                position = SaveSystem.Float3.FromUnity(collector.transform.position),
                rotation = SaveSystem.Float4.FromUnity(collector.transform.rotation),
                currentItemCount = collector.currentItemCount,
                deploymentTime = collector.deploymentTime,
                deploymentDay = collector.deploymentDay,
                deploymentTimeOfDay = collector.deploymentTimeOfDay,
                originalGearIdKey = collector.OriginalGearData?.idKey ?? "",
                originalGearUsesRemaining = collector.OriginalGearItem?.usesRemaining ?? -1,
                originalGearRotSteps = collector.OriginalGearItem?.rotSteps ?? 0
            };
            
            // Get data ID key based on collector type
            if (collector.collectorType == CollectorInstance.CollectorType.Trash && collector.trashData != null)
                collectorData.dataIdKey = collector.trashData.idKey;
            else if (collector.collectorType == CollectorInstance.CollectorType.Oil && collector.oilData != null)
                collectorData.dataIdKey = collector.oilData.idKey;
            else if (collector.collectorType == CollectorInstance.CollectorType.Fishing && collector.fishingData != null)
                collectorData.dataIdKey = collector.fishingData.idKey;
            
            // Collect collected item data for all collector types
            collectorData.collectedItems = collector.SerializeCollectedItems();
            
            // Also populate the legacy collectedItemIds for backward compatibility
            collectorData.collectedItemIds = new List<string>();
            foreach (var item in collectorData.collectedItems)
            {
                if (!string.IsNullOrEmpty(item.fishName))
                {
                    collectorData.collectedItemIds.Add(item.fishName);
                }
            }
            
            collectorDataList.Add(collectorData);
        }
        
        Debug.Log($"[CollectorDeployer] Collected {collectorDataList.Count} deployed collectors for saving");
        return collectorDataList;
    }

    /// <summary>
    /// Clear all deployed collectors (used when switching save slots)
    /// </summary>
    public void ClearAllDeployedCollectors()
    {
        Debug.Log($"[CollectorDeployer] Clearing all {deployedCollectors.Count} deployed collectors");
        
        foreach (var collector in deployedCollectors)
        {
            if (collector != null)
                Destroy(collector.gameObject);
        }
        deployedCollectors.Clear();
        
        Debug.Log("[CollectorDeployer] All deployed collectors cleared");
    }

    /// <summary>
    /// Restore deployed collectors from save data
    /// </summary>
    public void RestoreDeployedCollectors(List<SaveSystem.CollectorData> collectorDataList)
    {
        if (collectorDataList == null || collectorDataList.Count == 0)
        {
            Debug.Log("[CollectorDeployer] No collector data to restore");
            return;
        }
        
        // Note: ClearAllDeployedCollectors() should be called before this method
        // to ensure proper save slot isolation
        
        // Safety check: ensure we're starting with a clean slate
        if (deployedCollectors.Count > 0)
        {
            Debug.LogWarning("[CollectorDeployer] RestoreDeployedCollectors called with existing collectors! This may cause cross-save-slot contamination. ClearAllDeployedCollectors() should be called first.");
        }
        
        foreach (var collectorData in collectorDataList)
        {
            // Determine collector type and data
            CollectorInstance.CollectorType collectorType;
            TrashCollectorData trashData = null;
            OilCollectorData oilData = null;
            FishingCollectorData fishingData = null;
            
            if (collectorData.collectorType == "Trash")
            {
                collectorType = CollectorInstance.CollectorType.Trash;
                trashData = FindTrashCollectorDataById(collectorData.dataIdKey);
            }
            else if (collectorData.collectorType == "Oil")
            {
                collectorType = CollectorInstance.CollectorType.Oil;
                oilData = FindOilCollectorDataById(collectorData.dataIdKey);
            }
            else if (collectorData.collectorType == "Fishing")
            {
                collectorType = CollectorInstance.CollectorType.Fishing;
                fishingData = FindFishingCollectorDataById(collectorData.dataIdKey);
            }
            else
            {
                Debug.LogWarning($"[CollectorDeployer] Unknown collector type: {collectorData.collectorType}");
                continue;
            }
            
            // Get the appropriate prefab
            GameObject collectorPrefab = null;
            if (collectorType == CollectorInstance.CollectorType.Trash && trashData != null)
                collectorPrefab = trashData.collectorPrefab;
            else if (collectorType == CollectorInstance.CollectorType.Oil && oilData != null)
                collectorPrefab = oilData.collectorPrefab;
            else if (collectorType == CollectorInstance.CollectorType.Fishing && fishingData != null)
                collectorPrefab = fishingData.collectorPrefab;
            
            if (collectorPrefab == null)
            {
                Debug.LogError($"[CollectorDeployer] No prefab found for collector type: {collectorData.collectorType}");
                continue;
            }
            
            // Spawn collector at saved position
            Vector3 position = collectorData.position.ToUnity();
            Quaternion rotation = collectorData.rotation.ToUnity();
            GameObject collectorObj = Instantiate(collectorPrefab, position, rotation, collectorsParent);
            CollectorInstance collectorInstance = collectorObj.GetComponent<CollectorInstance>();
            
            if (collectorInstance == null)
            {
                collectorInstance = collectorObj.AddComponent<CollectorInstance>();
            }
            
            // Create a mock gear item for initialization
            var mockGearItem = new RigGearInventoryItem
            {
                data = FindRigUsableDataById(collectorData.originalGearIdKey),
                usesRemaining = collectorData.originalGearUsesRemaining,
                rotSteps = collectorData.originalGearRotSteps,
                gridId = -1
            };
            
            // Initialize the collector
            collectorInstance.Initialize(collectorType, trashData, oilData, fishingData, mockGearItem);
            
            // Restore collector state
            collectorInstance.currentItemCount = collectorData.currentItemCount;
            collectorInstance.deploymentTime = collectorData.deploymentTime;
            collectorInstance.deploymentDay = collectorData.deploymentDay;
            collectorInstance.deploymentTimeOfDay = collectorData.deploymentTimeOfDay;
            
            // Restore collected items from save data
            collectorInstance.DeserializeCollectedItems(collectorData.collectedItems);
            
            deployedCollectors.Add(collectorInstance);
        }
        
        Debug.Log($"[CollectorDeployer] Restored {deployedCollectors.Count} deployed collectors from save data");
    }
    
    private TrashCollectorData FindTrashCollectorDataById(string idKey)
    {
        var collectors = Resources.LoadAll<TrashCollectorData>("TrashCollectors");
        foreach (var collector in collectors)
        {
            if (collector.idKey == idKey)
                return collector;
        }
        return null;
    }
    
    private OilCollectorData FindOilCollectorDataById(string idKey)
    {
        var collectors = Resources.LoadAll<OilCollectorData>("OilCollectors");
        foreach (var collector in collectors)
        {
            if (collector.idKey == idKey)
                return collector;
        }
        return null;
    }
    
    private FishingCollectorData FindFishingCollectorDataById(string idKey)
    {
        var collectors = Resources.LoadAll<FishingCollectorData>("FishingCollectors");
        foreach (var collector in collectors)
        {
            if (collector.idKey == idKey)
                return collector;
        }
        return null;
    }
    
    private RigUsableData FindRigUsableDataById(string idKey)
    {
        var gearData = Resources.LoadAll<RigUsableData>("RigGear");
        foreach (var gear in gearData)
        {
            if (gear.idKey == idKey)
                return gear;
        }
        return null;
    }
}
