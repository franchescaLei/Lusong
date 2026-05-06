using System.Collections.Generic;
using UnityEngine;

public class GlobalInventoryManager : MonoBehaviour
{
    public static GlobalInventoryManager I { get; private set; }

    [Header("Backends")]
    public InventoryManager boatManager;          // fish inventory
    public EngineInventoryManager rigManager;     // engines (rig)
    public RigGearInventoryManager gearManager;   // NEW: gear (rig)

    public System.Action onChanged;

    [Header("Consequences when discarding (fish inventory)")]
    public float karmaDeltaOnDiscard = -1f;
    public float pollutionDeltaOnDiscard = 1f;

    void Awake()
    {
        if (I && I != this) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);

        if (!boatManager) boatManager = FindFirstObjectByType<InventoryManager>(FindObjectsInactive.Include);
        if (!rigManager) rigManager = FindFirstObjectByType<EngineInventoryManager>(FindObjectsInactive.Include);
        if (!gearManager) gearManager = FindFirstObjectByType<RigGearInventoryManager>(FindObjectsInactive.Include); // NEW
    }
    
    void Start()
    {
        // Ensure gearManager is connected after all persistent objects are initialized
        if (!gearManager && RigGearInventoryManager.I != null)
        {
            gearManager = RigGearInventoryManager.I;
            Debug.Log("[GlobalInventoryManager] Connected to RigGearInventoryManager.I");
        }
    }

    // --------- Fish (Boat) ---------
    public InventoryItem RegisterFishFromGrid(FishData fish, bool juvenile, int gridId, List<Vector2Int> footprint, int rotSteps)
    {
        if (boatManager == null) return null;

        // Ensure unique gridId to avoid overwriting previous items
        if (boatManager.FindByGridId(gridId) != null)
        {
            gridId = GenerateUniqueGridId();
        }

        var it = boatManager.RegisterFromGrid(fish, juvenile, gridId, footprint, rotSteps);
        onChanged?.Invoke();
        return it;
    }
    public bool RemoveFishByGridId(int gridId, bool withConsequences = true)
    {
        if (!boatManager) return false;
        
        // Get fish data before removing to check type
        var fishItem = boatManager.FindByGridId(gridId);
        FishData fishData = fishItem?.data;
        bool isJuvenile = fishItem?.juvenile ?? false;
        
        bool ok = boatManager.RemoveByGridId(gridId);
        if (ok && withConsequences)
        {
            var gm = GameManager.Instance;
            if (gm)
            {
                // Apply fish-type specific karma changes when discarding
                float karmaChange = GetKarmaChangeForDiscarding(fishData, isJuvenile);
                if (karmaChange != 0) gm.ChangeKarma(karmaChange);
                
                // Apply pollution changes based on item type
                ApplyPollutionChangeForDiscarding(fishData, gm);
            }
        }
        if (ok) onChanged?.Invoke();
        return ok;
    }
    
    /// <summary>
    /// Calculate karma change when discarding fish based on fish type
    /// </summary>
    private float GetKarmaChangeForDiscarding(FishData fishData, bool isJuvenile)
    {
        if (fishData == null) return karmaDeltaOnDiscard; // fallback to default
        
        // Mutant fish: neutral or slightly positive karma (removing harmful fish)
        if (fishData.isMutant)
        {
            return 0f; // No karma change for discarding mutant fish
        }
        
        // Juvenile fish: negative karma (waste of young fish)
        if (isJuvenile)
        {
            return -2f; // Decrease karma for discarding juvenile fish
        }
        
        // Endangered fish: negative karma (waste of rare fish)
        if (fishData.isEndangered)
        {
            return -3f; // Decrease karma for discarding endangered fish
        }
        
        // Normal fish: no karma change (neutral)
        return 0f;
    }
    
    /// <summary>
    /// Apply pollution changes when discarding items based on item type
    /// </summary>
    private void ApplyPollutionChangeForDiscarding(FishData fishData, GameManager gm)
    {
        if (fishData == null) return;
        
        // Check if it's trash
        bool isTrash = ShopSellService.IsTrash(fishData, FindObjectOfType<TrashDatabase>());
        
        // Check if it's oil
        bool isOil = ShopSellService.IsOil(fishData);
        
        // Apply pollution changes
        if (isTrash || isOil)
        {
            // Trash and oil increase pollution when discarded
            if (pollutionDeltaOnDiscard != 0)
            {
                gm.IncreasePollution(pollutionDeltaOnDiscard);
                string itemType = isTrash ? "trash" : "oil";
                Debug.Log($"[GlobalInventoryManager] {itemType} discarded - pollution increased by {pollutionDeltaOnDiscard}");
            }
        }
        // Fish (normal, mutant, juvenile, endangered) do NOT increase pollution when discarded
    }
    
    public InventoryItem FindFishByGridId(int gridId) => boatManager ? boatManager.FindByGridId(gridId) : null;

    // --------- Rig (Engines) ---------
    public EngineInventoryItem RegisterEngineFromGrid(EngineData engine, int gridId, List<Vector2Int> footprint, int rotSteps)
    {
        if (rigManager == null) return null;
        if (rigManager.FindByGridId(gridId) != null)
        {
            gridId = GenerateUniqueGridId();
        }
        var it = rigManager.RegisterFromGrid(engine, gridId, footprint, rotSteps);
        onChanged?.Invoke();
        
        // Notify boat controller of engine changes
        RefreshBoatEngineStats();
        
        return it;
    }
    public bool RemoveEngineByGridId(int gridId)
    {
        if (!rigManager) return false;
        bool ok = rigManager.RemoveByGridId(gridId);
        if (ok) 
        {
            // Increase pollution when discarding engines
            var gm = GameManager.Instance;
            if (gm && pollutionDeltaOnDiscard != 0)
            {
                gm.IncreasePollution(pollutionDeltaOnDiscard);
                Debug.Log($"[GlobalInventoryManager] Engine discarded - pollution increased by {pollutionDeltaOnDiscard}");
            }
            
            onChanged?.Invoke();
            // Notify boat controller of engine changes
            RefreshBoatEngineStats();
        }
        return ok;
    }
    public EngineInventoryItem FindEngineByGridId(int gridId) => rigManager ? rigManager.FindByGridId(gridId) : null;

    // --------- Rig (Gear)  [NEW] ---------
    public RigGearInventoryItem RegisterGearFromGrid(RigUsableData gear, int gridId, List<Vector2Int> footprint, int rotSteps)
    {
        if (gearManager == null) return null;
        if (gearManager.FindByGridId(gridId) != null)
        {
            gridId = GenerateUniqueGridId();
        }
        var it = gearManager.RegisterFromGrid(gear, gridId, footprint, rotSteps);
        onChanged?.Invoke();
        return it;
    }
    public bool RemoveGearByGridId(int gridId)
    {
        if (!gearManager) return false;
        bool ok = gearManager.RemoveByGridId(gridId);
        if (ok) 
        {
            // Increase pollution when discarding gear
            var gm = GameManager.Instance;
            if (gm && pollutionDeltaOnDiscard != 0)
            {
                gm.IncreasePollution(pollutionDeltaOnDiscard);
                Debug.Log($"[GlobalInventoryManager] Gear discarded - pollution increased by {pollutionDeltaOnDiscard}");
            }
            
            onChanged?.Invoke();
        }
        return ok;
    }
    public RigGearInventoryItem FindGearByGridId(int gridId) 
    {
        // Try the assigned gearManager first
        if (gearManager != null)
            return gearManager.FindByGridId(gridId);
            
        // Fallback to static instance if gearManager is null
        if (RigGearInventoryManager.I != null)
        {
            Debug.LogWarning("[GlobalInventoryManager] gearManager is null, using RigGearInventoryManager.I fallback");
            return RigGearInventoryManager.I.FindByGridId(gridId);
        }
        
        Debug.LogError("[GlobalInventoryManager] No RigGearInventoryManager available!");
        return null;
    }

    // --------- Rig (Unified helpers)  [NEW, optional] ---------
    public bool IsEngineGridId(int gridId) => rigManager && rigManager.FindByGridId(gridId) != null;
    public bool IsGearGridId(int gridId) 
    {
        if (gearManager != null)
            return gearManager.FindByGridId(gridId) != null;
        if (RigGearInventoryManager.I != null)
            return RigGearInventoryManager.I.FindByGridId(gridId) != null;
        return false;
    }

    /// Removes either a gear item or an engine from the rig, whichever owns this gridId.
    public bool RemoveRigThingByGridId(int gridId)
    {
        if (IsGearGridId(gridId)) return RemoveGearByGridId(gridId);
        if (IsEngineGridId(gridId)) return RemoveEngineByGridId(gridId);
        return false;
    }

    int GenerateUniqueGridId()
    {
        int maxId = 0;
        if (boatManager != null)
        {
            foreach (var it in boatManager.items)
                if (it != null && it.gridId > maxId) maxId = it.gridId;
        }
        if (rigManager != null)
        {
            var list = rigManager.All;
            if (list != null)
                foreach (var it in list)
                    if (it != null && it.gridId > maxId) maxId = it.gridId;
        }
        if (gearManager != null)
        {
            var list = gearManager.All;
            if (list != null)
                foreach (var it in list)
                    if (it != null && it.gridId > maxId) maxId = it.gridId;
        }
        return maxId + 1;
    }

    // --------- Quest System Helpers ---------
    
    /// <summary>
    /// Gets the count of a specific FishData item in the boat inventory
    /// </summary>
    public int GetItemCount(FishData fishData)
    {
        if (!boatManager || !fishData) return 0;
        
        int count = 0;
        foreach (var item in boatManager.items)
        {
            if (item != null && item.data == fishData)
                count++;
        }
        return count;
    }

    /// <summary>
    /// Removes a specific number of FishData items from the boat inventory
    /// </summary>
    public bool RemoveItem(FishData fishData, int count)
    {
        if (!boatManager || !fishData || count <= 0) return false;
        
        int removed = 0;
        var itemsToRemove = new List<InventoryItem>();
        
        // Find items to remove
        foreach (var item in boatManager.items)
        {
            if (item != null && item.data == fishData && removed < count)
            {
                itemsToRemove.Add(item);
                removed++;
            }
        }
        
        // Remove the items
        foreach (var item in itemsToRemove)
        {
            boatManager.RemoveItem(item);
        }
        
        if (removed > 0) onChanged?.Invoke();
        return removed > 0;
    }

    /// <summary>
    /// Gets the total count of all items in the boat inventory
    /// </summary>
    public int GetTotalItemCount()
    {
        return boatManager ? boatManager.items.Count : 0;
    }

    // ===================== Engine Stats Integration =====================
    
    /// <summary>Refresh boat engine stats when engines are added/removed</summary>
    void RefreshBoatEngineStats()
    {
        // Find the boat controller and refresh its engine stats
        var boatController = FindObjectOfType<BoatControllerSimple>();
        if (boatController != null)
        {
            boatController.RefreshEngineStats();
        }
    }
}
