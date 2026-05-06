using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Global holder for engines placed on the rig (1x1 each).</summary>
public class EngineInventoryManager : MonoBehaviour
{
    public static EngineInventoryManager I { get; private set; }

    void Awake()
    {
        if (I && I != this) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);
        // Note: Engines are now managed by the save system through InventoryDataBridge
        // No longer using PlayerPrefs for persistence to prevent slot contamination
    }

    public event Action onChanged;

    readonly List<EngineInventoryItem> items = new();
    readonly Dictionary<int, EngineInventoryItem> byGridId = new();

    public IReadOnlyList<EngineInventoryItem> All => items;

    /// <summary>Is a grid cell already claimed by an engine?</summary>
    public bool IsOccupied(int gridId) => byGridId.ContainsKey(gridId);

    /// <summary>
    /// Register a newly placed engine (1x1). 
    /// 🔒 Rejects if the cell is already occupied (never overwrites).
    /// </summary>
    public EngineInventoryItem RegisterFromGrid(EngineData data, int gridId, List<Vector2Int> cells, int rotSteps)
    {
        if (!data || gridId < 0) return null;

        if (byGridId.ContainsKey(gridId))
        {
            Debug.Log("[EngineInventoryManager] Cell occupied @ " + gridId + " — rejecting");
            return null; // 🔒 never overwrite
        }

        // 🔒 Also reject if any of the provided cells overlaps an existing engine footprint
        if (cells != null && cells.Count > 0)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var existing = items[i];
                if (existing == null || existing.cells == null) continue;
                for (int a = 0; a < existing.cells.Count; a++)
                {
                    var cA = existing.cells[a];
                    for (int b = 0; b < cells.Count; b++)
                    {
                        if (cA == cells[b])
                        {
                            Debug.Log("[EngineInventoryManager] Cell occupied @ " + cA + " — rejecting");
                            return null;
                        }
                    }
                }
            }
        }

        var it = new EngineInventoryItem
        {
            data = data,
            gridId = gridId,
            rotSteps = 0, // engines don’t rotate in your setup
            anchor = Vector2Int.zero,
            size = new Vector2Int(1, 1)
        };

        if (cells != null && cells.Count > 0) it.cells.AddRange(cells);
        else it.cells.Add(Vector2Int.zero); // 1x1

        items.Add(it);
        byGridId[gridId] = it;

        onChanged?.Invoke();
        // Note: Persistence now handled by save system through InventoryDataBridge
        
        // Notify boat controller of engine changes
        RefreshBoatEngineStats();
        
        return it;
    }

    public bool RemoveByGridId(int gridId)
    {
        if (!byGridId.TryGetValue(gridId, out var it)) return false;
        byGridId.Remove(gridId);
        items.Remove(it);
        onChanged?.Invoke();
        // Note: Persistence now handled by save system through InventoryDataBridge
        
        // Notify boat controller of engine changes
        RefreshBoatEngineStats();
        
        return true;
    }

    public EngineInventoryItem FindByGridId(int gridId)
        => byGridId.TryGetValue(gridId, out var it) ? it : null;

    // ===================== Persistence =====================
    // Note: Persistence is now handled by the save system through InventoryDataBridge
    // This prevents slot contamination and ensures proper slot-specific storage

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

    EngineData ResolveEngine(string idKey)
    {
        if (string.IsNullOrEmpty(idKey)) return null;
        // Adjust path if your assets live elsewhere.
        var all = Resources.LoadAll<EngineData>("Engines");
        foreach (var e in all) if (e && e.idKey == idKey) return e;
        Debug.LogWarning("[EngineInventoryManager] EngineData not found for idKey: " + idKey);
        return null;
    }
}


