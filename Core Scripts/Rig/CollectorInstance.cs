using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Unified collector system for both trash and oil collectors
/// </summary>
public class CollectorInstance : MonoBehaviour
{
    public enum CollectorType { Trash, Oil, Fishing }
    
    [Header("Collector Settings")]
    public CollectorType collectorType;
    public TrashCollectorData trashData;
    public OilCollectorData oilData;
    public FishingCollectorData fishingData;
    public RigGearInventoryItem originalGearItem;
    public RigUsableData originalGearData;
    
    // Public properties for access
    public RigGearInventoryItem OriginalGearItem => originalGearItem;
    public RigUsableData OriginalGearData => originalGearData;
    
    [Header("State")]
    public int currentItemCount = 0;
    public bool isDeployed = false;
    public float deploymentTime;
    public int deploymentDay;           // Day when deployed
    public float deploymentTimeOfDay;  // Time of day when deployed (0-1)
    
    // Public property for UI access
    public float DeploymentTime => deploymentTime;
    
    [Header("Visuals")]
    public GameObject interactionPrompt;
    public Transform playerCheckTransform;
    
    private List<FishData> collectedItems = new List<FishData>();
    private float lastCollectionTime;
    private int lastCollectionDay;           // Day when last item was collected
    private float lastCollectionTimeOfDay;  // Time of day when last item was collected (0-1)
    private bool playerInRange = false;
    
    // Public properties
    public int CurrentItemCount => currentItemCount;
    public int MaxCapacity => GetMaxCapacity();
    public bool IsFull => currentItemCount >= MaxCapacity;
    public float FillPercentage => (float)currentItemCount / MaxCapacity;
    
    /// <summary>
    /// Get max capacity based on collector type
    /// </summary>
    private int GetMaxCapacity()
    {
        if (collectorType == CollectorType.Trash && trashData != null)
            return trashData.maxCapacity;
        else if (collectorType == CollectorType.Oil && oilData != null)
            return oilData.maxCapacity;
        else if (collectorType == CollectorType.Fishing && fishingData != null)
            return fishingData.maxCapacity;
        return 12; // default
    }
    
    /// <summary>
    /// Get deployed time in game hours (not real hours)
    /// </summary>
    public float GetDeployedGameHours()
    {
        if (GameManager.Instance == null) return 0f;
        
        // Calculate game time elapsed since deployment
        int daysElapsed = GameManager.Instance.currentDay - deploymentDay;
        float timeOfDayElapsed = GameManager.Instance.timeOfDay - deploymentTimeOfDay;
        
        // If we've gone past midnight, adjust
        if (timeOfDayElapsed < 0f)
        {
            daysElapsed--;
            timeOfDayElapsed += 1f;
        }
        
        // Convert to hours: days * 24 + hours from time of day
        float totalGameHours = (daysElapsed * 24f) + (timeOfDayElapsed * 24f);
        
        Debug.Log($"[CollectorInstance] Game hours calculation: Days={daysElapsed}, TimeElapsed={timeOfDayElapsed:F2}, TotalHours={totalGameHours:F2}");
        
        return totalGameHours;
    }
    
    /// <summary>
    /// Get game hours elapsed since last collection
    /// </summary>
    private float GetGameHoursSinceLastCollection()
    {
        if (GameManager.Instance == null) return 0f;
        
        // Calculate game time elapsed since last collection
        int daysElapsed = GameManager.Instance.currentDay - lastCollectionDay;
        float timeOfDayElapsed = GameManager.Instance.timeOfDay - lastCollectionTimeOfDay;
        
        // If we've gone past midnight, adjust
        if (timeOfDayElapsed < 0f)
        {
            daysElapsed--;
            timeOfDayElapsed += 1f;
        }
        
        // Convert to hours: days * 24 + hours from time of day
        float totalGameHours = (daysElapsed * 24f) + (timeOfDayElapsed * 24f);
        
        return totalGameHours;
    }
    
    /// <summary>
    /// Get the list of collected items for UI display
    /// </summary>
    public List<FishData> GetCollectedItems()
    {
        return new List<FishData>(collectedItems);
    }
    
    /// <summary>
    /// Serialize collected items to save data format
    /// </summary>
    public List<SaveSystem.CollectedItemData> SerializeCollectedItems()
    {
        var serializedItems = new List<SaveSystem.CollectedItemData>();
        
        foreach (var item in collectedItems)
        {
            if (item != null)
            {
                serializedItems.Add(new SaveSystem.CollectedItemData
                {
                    fishName = item.fishName,
                    fishIdKey = item.idKey,
                    isJuvenile = false, // FishData doesn't have juvenile property - this is handled at InventoryItem level
                    isMutant = item.isMutant,
                    spriteName = item.fishSprite != null ? item.fishSprite.name : ""
                });
            }
        }
        
        return serializedItems;
    }
    
    /// <summary>
    /// Deserialize collected items from save data format
    /// </summary>
    public void DeserializeCollectedItems(List<SaveSystem.CollectedItemData> serializedItems)
    {
        collectedItems.Clear();
        
        if (serializedItems == null || serializedItems.Count == 0)
        {
            currentItemCount = 0;
            return;
        }
        
        foreach (var serializedItem in serializedItems)
        {
            if (string.IsNullOrEmpty(serializedItem.fishName)) continue;
            
            // Try to find the FishData by name first, then by idKey
            FishData fishData = FindFishDataByName(serializedItem.fishName) ?? 
                               FindFishDataByIdKey(serializedItem.fishIdKey);
            
            if (fishData != null)
            {
                // Create a copy with the saved properties
                var restoredFish = ScriptableObject.CreateInstance<FishData>();
                restoredFish.fishName = serializedItem.fishName;
                restoredFish.idKey = serializedItem.fishIdKey;
                // Note: juvenile flag is handled at InventoryItem level, not FishData level
                restoredFish.isMutant = serializedItem.isMutant;
                restoredFish.fishSprite = fishData.fishSprite; // Use the original sprite
                
                collectedItems.Add(restoredFish);
            }
            else
            {
                Debug.LogWarning($"[CollectorInstance] Could not find FishData for {serializedItem.fishName} (idKey: {serializedItem.fishIdKey})");
            }
        }
        
        currentItemCount = collectedItems.Count;
        Debug.Log($"[CollectorInstance] Restored {collectedItems.Count} collected items from save data");
    }
    
    private FishData FindFishDataByName(string fishName)
    {
        // Search in GameManager's fish pools
        if (GameManager.Instance?.possibleFish != null)
        {
            foreach (var fish in GameManager.Instance.possibleFish)
            {
                if (fish != null && fish.fishName == fishName)
                    return fish;
            }
        }
        
        if (GameManager.Instance?.possibleTrash != null)
        {
            foreach (var trash in GameManager.Instance.possibleTrash)
            {
                if (trash != null && trash.fishName == fishName)
                    return trash;
            }
        }
        
        if (GameManager.Instance?.possibleOil != null)
        {
            foreach (var oil in GameManager.Instance.possibleOil)
            {
                if (oil != null && oil.fishName == fishName)
                    return oil;
            }
        }
        
        return null;
    }
    
    private FishData FindFishDataByIdKey(string idKey)
    {
        if (string.IsNullOrEmpty(idKey)) return null;
        
        // Search in GameManager's fish pools
        if (GameManager.Instance?.possibleFish != null)
        {
            foreach (var fish in GameManager.Instance.possibleFish)
            {
                if (fish != null && fish.idKey == idKey)
                    return fish;
            }
        }
        
        if (GameManager.Instance?.possibleTrash != null)
        {
            foreach (var trash in GameManager.Instance.possibleTrash)
            {
                if (trash != null && trash.idKey == idKey)
                    return trash;
            }
        }
        
        if (GameManager.Instance?.possibleOil != null)
        {
            foreach (var oil in GameManager.Instance.possibleOil)
            {
                if (oil != null && oil.idKey == idKey)
                    return oil;
            }
        }
        
        return null;
    }
    
    void Start()
    {
        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);
    }
    
    void Update()
    {
        if (!isDeployed) return;
        
        // Check for player proximity
        CheckPlayerProximity();
        
        // Auto-collect items over time
        AutoCollectItems();
    }
    
    public void Initialize(CollectorType type, TrashCollectorData trashData, OilCollectorData oilData, FishingCollectorData fishingData, RigGearInventoryItem gearItem)
    {
        collectorType = type;
        this.trashData = trashData;
        this.oilData = oilData;
        this.fishingData = fishingData;
        originalGearItem = gearItem;
        originalGearData = gearItem.data;
        isDeployed = true;
        
        // Store both real time (for compatibility) and game time
        deploymentTime = Time.time;
        if (GameManager.Instance != null)
        {
            deploymentDay = GameManager.Instance.currentDay;
            deploymentTimeOfDay = GameManager.Instance.timeOfDay;
            
            // Initialize last collection time to deployment time
            lastCollectionDay = deploymentDay;
            lastCollectionTimeOfDay = deploymentTimeOfDay;
        }
        
        currentItemCount = 0;
        collectedItems.Clear();
        
        string displayName = collectorType == CollectorType.Trash ? trashData?.displayName : 
                            collectorType == CollectorType.Oil ? oilData?.displayName :
                            collectorType == CollectorType.Fishing ? fishingData?.displayName : "Unknown";
        Debug.Log($"[CollectorInstance] Initialized {displayName} (Type: {collectorType}) at Day {deploymentDay}, Time {deploymentTimeOfDay:F2}");
    }
    
    private void CheckPlayerProximity()
    {
        if (GameManager.Instance?.player == null) 
        {
            Debug.LogWarning("[CollectorInstance] GameManager.Instance or player is null!");
            return;
        }
        
        float interactionRange = GetInteractionRange();
        float distance = Vector3.Distance(transform.position, GameManager.Instance.player.transform.position);
        bool wasInRange = playerInRange;
        playerInRange = distance <= interactionRange;
        
        // Debug logging
        if (playerInRange && !wasInRange)
        {
            Debug.Log($"[CollectorInstance] Player entered range! Distance: {distance:F2}, Range: {interactionRange}");
        }
        
        // Show/hide interaction prompt
        if (interactionPrompt != null)
            interactionPrompt.SetActive(playerInRange);
        
        // Use GameManager's survey button system instead of automatic UI
        if (playerInRange && !wasInRange)
        {
            OnPlayerEnterRange();
        }
        else if (!playerInRange && wasInRange)
        {
            OnPlayerExitRange();
        }
    }
    
    private float GetInteractionRange()
    {
        if (collectorType == CollectorType.Trash && trashData != null)
            return trashData.interactionRange;
        else if (collectorType == CollectorType.Oil && oilData != null)
            return oilData.interactionRange;
        else if (collectorType == CollectorType.Fishing && fishingData != null)
            return fishingData.interactionRange;
        else if (collectorType == CollectorType.Fishing)
            return 6f; // Special default for fishing collectors (larger range)
        return 5f; // default (increased from 3f for better fishing collector interaction)
    }
    
    private void AutoCollectItems()
    {
        if (IsFull) return;
        if (GameManager.Instance == null) return;
        
        // Calculate game hours since last collection
        float gameHoursSinceLastCollection = GetGameHoursSinceLastCollection();
        
        // Collection interval: collect 1 item every (fillTimeHours / maxCapacity) hours
        float fillTimeHours = GetFillTimeHours();
        float collectionIntervalHours = fillTimeHours / MaxCapacity;
        
        if (gameHoursSinceLastCollection >= collectionIntervalHours)
        {
            Debug.Log($"[CollectorInstance] Collecting item! Hours since last: {gameHoursSinceLastCollection:F2}, Interval: {collectionIntervalHours:F2}");
            CollectItem();
            
            // Update last collection time to current game time
            lastCollectionDay = GameManager.Instance.currentDay;
            lastCollectionTimeOfDay = GameManager.Instance.timeOfDay;
        }
    }
    
    private float GetFillTimeHours()
    {
        if (collectorType == CollectorType.Trash && trashData != null)
            return trashData.fillTimeHours;
        else if (collectorType == CollectorType.Oil && oilData != null)
            return oilData.fillTimeHours;
        else if (collectorType == CollectorType.Fishing && fishingData != null)
            return fishingData.fillTimeHours;
        return 24f; // default
    }
    
    private void CollectItem()
    {
        if (IsFull) return;
        
        FishData itemToCollect = null;
        
        if (collectorType == CollectorType.Trash)
        {
            // Get random trash from GameManager's trash pool
            if (GameManager.Instance?.possibleTrash != null && GameManager.Instance.possibleTrash.Length > 0)
            {
                int randomIndex = Random.Range(0, GameManager.Instance.possibleTrash.Length);
                itemToCollect = GameManager.Instance.possibleTrash[randomIndex];
            }
        }
        else if (collectorType == CollectorType.Oil)
        {
            // Get single oil item from GameManager's oil pool
            if (GameManager.Instance?.possibleOil != null && GameManager.Instance.possibleOil.Length > 0)
            {
                int randomIndex = Random.Range(0, GameManager.Instance.possibleOil.Length);
                itemToCollect = GameManager.Instance.possibleOil[randomIndex];
            }
        }
        else if (collectorType == CollectorType.Fishing)
        {
            // Get random fish from GameManager's fish pool (adults only)
            if (GameManager.Instance?.possibleFish != null && GameManager.Instance.possibleFish.Length > 0)
            {
                // Filter for adult fish only (no juveniles)
                var adultFish = new List<FishData>();
                foreach (var fish in GameManager.Instance.possibleFish)
                {
                    if (fish != null && !fish.isMutant) // Only normal adult fish
                    {
                        adultFish.Add(fish);
                    }
                }
                
                if (adultFish.Count > 0)
                {
                    int randomIndex = Random.Range(0, adultFish.Count);
                    itemToCollect = adultFish[randomIndex];
                }
            }
        }
        
        if (itemToCollect != null)
        {
            collectedItems.Add(itemToCollect);
            currentItemCount++;
            
            string itemType = collectorType == CollectorType.Trash ? "trash" : 
                              collectorType == CollectorType.Oil ? "oil" : "fish";
            Debug.Log($"[CollectorInstance] Collected {itemType} item: {itemToCollect.name} ({currentItemCount}/{MaxCapacity})");
        }
    }
    
    private void OnPlayerEnterRange()
    {
        Debug.Log($"[CollectorInstance] Player entered range - showing survey button for {collectorType} collector");
        
        // Use GameManager's survey button system
        if (GameManager.Instance != null)
        {
            if (collectorType == CollectorType.Trash)
            {
                Debug.Log("[CollectorInstance] Calling ShowSurveyButton for Trash collector");
                GameManager.Instance.ShowSurveyButton(this);
            }
            else if (collectorType == CollectorType.Oil)
            {
                Debug.Log("[CollectorInstance] Calling ShowSurveyButton for Oil collector");
                GameManager.Instance.ShowSurveyButton(this);
            }
            else if (collectorType == CollectorType.Fishing)
            {
                Debug.Log("[CollectorInstance] Calling ShowSurveyButton for Fishing collector (Bubo/Bungsod)");
                GameManager.Instance.ShowSurveyButton(this);
            }
            else
            {
                Debug.LogWarning($"[CollectorInstance] Unknown collector type: {collectorType}");
            }
        }
        else
        {
            Debug.LogError("[CollectorInstance] GameManager.Instance is null!");
        }
    }
    
    private void OnPlayerExitRange()
    {
        Debug.Log("[CollectorInstance] Player exited range - hiding survey button");
        
        // Hide survey button
        if (GameManager.Instance != null)
        {
            GameManager.Instance.HideSurveyButton();
        }
    }
    
    /// <summary>
    /// Manual interaction method - can be called from UI button or key press
    /// </summary>
    public void OnInteract()
    {
        Debug.Log("[CollectorInstance] Manual interaction triggered");
        OnPlayerEnterRange();
    }
    
    /// <summary>
    /// Transfer all collected items to player's inventory (like cyanide/dynamite/lambats)
    /// </summary>
    public void TransferItemsToPlayer()
    {
        if (collectedItems.Count == 0) return;
        
        int transferredCount = 0;
        var inventoryManager = InventoryManager.I;
        
        if (inventoryManager != null)
        {
            // Create a snapshot to avoid modifying collection while iterating
            var itemsSnapshot = new List<FishData>(collectedItems);
            
            foreach (var item in itemsSnapshot)
            {
                // Use the same approach as fishing tools - try visual grid first, fallback to TryAddFish
                if (AddItemToInventory(item))
                {
                    transferredCount++;
                    
                    // Record fish in fishdex (only for fishing collectors)
                    if (collectorType == CollectorType.Fishing && item != null)
                    {
                        FishdexTracker.MarkCaught(item);
                        Debug.Log($"[CollectorInstance] Recorded {item.fishName} in fishdex from {collectorType} collector");
                        
                        // NOTE: Achievement tracking removed - only track fish when sold, not when caught
                    }
                    
                    // Remove from collected items
                    collectedItems.Remove(item);
                }
            }
            
            // Update count
            currentItemCount = collectedItems.Count;
        }
        
        // Handle pollution/karma changes based on collector type
        if (GameManager.Instance != null && transferredCount > 0)
        {
            if (collectorType == CollectorType.Fishing && fishingData != null)
            {
                // Fishing collectors affect karma, not pollution
                int karmaChange = fishingData.karmaDeltaPerFish * transferredCount;
                if (karmaChange != 0)
                {
                    GameManager.Instance.ChangeKarma(karmaChange);
                }
            }
            else
            {
                // Trash and oil collectors reduce pollution
                float pollutionReduction = GetPollutionReductionPerItem() * transferredCount;
                GameManager.Instance.DecreasePollution(pollutionReduction);
            }
        }
        
        // Refresh UI immediately (like cyanide/dynamite/lambats do)
        if (transferredCount > 0)
        {
            RefreshInventoryUI();
        }
        
        string itemType = collectorType == CollectorType.Trash ? "trash" : 
                         collectorType == CollectorType.Oil ? "oil" : "fish";
        Debug.Log($"[CollectorInstance] Transferred {transferredCount} {itemType} items to player inventory");
    }
    
    private float GetPollutionReductionPerItem()
    {
        if (collectorType == CollectorType.Trash && trashData != null)
            return trashData.pollutionReductionPerTrash;
        else if (collectorType == CollectorType.Oil && oilData != null)
            return oilData.pollutionReductionPerOil;
        else if (collectorType == CollectorType.Fishing && fishingData != null)
            return fishingData.pollutionDeltaPerFish; // Fishing collectors can reduce pollution
        return 1f; // default
    }
    
    /// <summary>
    /// Add item to inventory using the same approach as fishing tools
    /// </summary>
    private bool AddItemToInventory(FishData item)
    {
        if (item == null) return false;
        
        Debug.Log($"[CollectorInstance] Adding {collectorType.ToString().ToLower()} item to inventory: {item.fishName}");
        
        // Use the same approach as FishingMinigameUI.AddDirectToBoatGrid
        bool[,] baseShape = new bool[1, 1] { { true } };
        
        // Try to find a boat inventory bridge first (like fishing tools do)
        var boatBridge = FindObjectOfType<BoatInventoryBridge>(true);
        var uiRef = boatBridge != null ? boatBridge.ui : null;
        var grid = boatBridge != null ? boatBridge.grid : null;
        
        Debug.Log($"[CollectorInstance] BoatBridge found: {boatBridge != null}, UI: {uiRef != null}, Grid: {grid != null}");
        
        if (uiRef == null || grid == null)
        {
            // Fallback to legacy backend add (like fishing tools)
            Debug.Log("[CollectorInstance] Using fallback TryAddFish method");
            InventoryItem created;
            bool success = InventoryManager.I != null && InventoryManager.I.TryAddFish(item, false, out created);
            Debug.Log($"[CollectorInstance] TryAddFish result: {success}");
            return success;
        }
        
        // Ensure grid is sized
        grid.SetSize(grid.cols, grid.rows);
        
        // Find earliest free origin scanning rows (y) then columns (x) - same as fishing tools
        for (int y = 0; y < grid.rows; y++)
        {
            for (int x = 0; x < grid.cols; x++)
            {
                if (!grid.CanPlace(baseShape, x, y)) continue;
                int newId = grid.Place(baseShape, x, y);
                if (newId < 0) continue;
                
                // Draw overlay immediately
                var icon = item.fishSprite;
                uiRef.AddOverlayForExisting(newId, baseShape, 0, x, y, icon);
                
                // Persist to backend using the same id/footprint
                var fpOk = grid.TryGetFootprint(newId, out var fp);
                if (!fpOk) fp = new System.Collections.Generic.List<Vector2Int> { new Vector2Int(x, y) };
                
                if (GlobalInventoryManager.I && GlobalInventoryManager.I.boatManager)
                {
                    // Register with the boat manager keeping the same id by adopting footprint
                    var inventoryItem = InventoryManager.I.RegisterFromGrid(item, false, newId, fp, 0);
                    return inventoryItem != null;
                }
                else if (InventoryManager.I)
                {
                    var inventoryItem = InventoryManager.I.RegisterFromGrid(item, false, newId, fp, 0);
                    return inventoryItem != null;
                }
                return false;
            }
        }
        return false; // no space
    }
    
    /// <summary>
    /// Refresh inventory UI immediately (same pattern as cyanide/dynamite/lambats)
    /// </summary>
    private void RefreshInventoryUI()
    {
        // Refresh boat grid UI immediately (same as FishingMinigameUI)
        var hydrator = FindObjectOfType<NGOShopInventoryHydrator>(true);
        if (hydrator != null) 
        {
            hydrator.RefreshAll();
            Debug.Log("[CollectorInstance] Refreshed NGOShopInventoryHydrator");
        }
        
        // Also rebuild the boat inventory bridge if present
        var boatBridge = FindObjectOfType<BoatInventoryBridge>(true);
        if (boatBridge != null)
        {
            boatBridge.RebuildFromGlobal();
            Debug.Log("[CollectorInstance] Refreshed BoatInventoryBridge");
        }
        
        // Trigger global inventory change event
        var globalInventory = GlobalInventoryManager.I;
        if (globalInventory != null)
        {
            globalInventory.onChanged?.Invoke();
            Debug.Log("[CollectorInstance] Triggered GlobalInventoryManager.onChanged");
        }
    }
    
    /// <summary>
    /// Return collector to rig inventory
    /// </summary>
    public void ReturnToInventory()
    {
        if (CollectorDeployer.Instance != null)
        {
            CollectorDeployer.Instance.RetrieveCollector(this);
        }
    }
    
    void OnDrawGizmosSelected()
    {
        float interactionRange = GetInteractionRange();
        float deploymentDistance = GetDeploymentDistance();
        
        // Draw interaction range
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionRange);
        
        // Draw deployment distance
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, deploymentDistance);
    }
    
    private float GetDeploymentDistance()
    {
        if (collectorType == CollectorType.Trash && trashData != null)
            return trashData.deploymentDistance;
        else if (collectorType == CollectorType.Oil && oilData != null)
            return oilData.deploymentDistance;
        else if (collectorType == CollectorType.Fishing && fishingData != null)
            return fishingData.deploymentDistance;
        return 5f; // default
    }
}
