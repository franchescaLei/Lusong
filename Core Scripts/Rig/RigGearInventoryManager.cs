using System;
using System.Collections.Generic;
using UnityEngine;

public class RigGearInventoryManager : MonoBehaviour
{
    public static RigGearInventoryManager I { get; private set; }

    void Awake()
    {
        if (I && I != this) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);
        // Note: Gear is now managed by the save system through InventoryDataBridge
        // No longer using PlayerPrefs for persistence to prevent slot contamination
    }

    public event Action onChanged;

    readonly List<RigGearInventoryItem> items = new();
    readonly Dictionary<int, RigGearInventoryItem> byGridId = new();

    public IReadOnlyList<RigGearInventoryItem> All => items;

    /// <summary>Is a grid cell already claimed by a gear?</summary>
    public bool IsOccupied(int gridId) => byGridId.ContainsKey(gridId);

    /// <summary>
    /// Register a newly placed gear (1x1). 
    /// 🔒 Rejects if the cell is already occupied (never overwrites).
    /// </summary>
    public RigGearInventoryItem RegisterFromGrid(RigUsableData gear, int gridId, List<Vector2Int> fp, int rotSteps)
    {
        if (!gear || gridId < 0) return null;

        // Footprint fallback (some UIs report none for 1x1)
        if (fp == null || fp.Count == 0) fp = new List<Vector2Int> { Vector2Int.zero };

        // 🔒 Do NOT overwrite existing items
        if (byGridId.ContainsKey(gridId))
        {
            Debug.Log("[RigGearInventoryManager] Cell occupied @ " + gridId + " — rejecting");
            return null;
        }

        // 🔒 Reject if any cell in the provided footprint overlaps an existing gear footprint
        for (int i = 0; i < items.Count; i++)
        {
            var existing = items[i];
            if (existing == null || existing.cells == null) continue;
            for (int a = 0; a < existing.cells.Count; a++)
            {
                var cA = existing.cells[a];
                for (int b = 0; b < fp.Count; b++)
                {
                    if (cA == fp[b])
                    {
                        Debug.Log("[RigGearInventoryManager] Cell occupied @ " + cA + " — rejecting");
                        return null;
                    }
                }
            }
        }

        var it = new RigGearInventoryItem
        {
            data = gear,
            usesRemaining = (gear.maxUses > 0 ? gear.maxUses : -1),
            rotSteps = rotSteps,
            gridId = gridId
        };
        it.cells.AddRange(fp);

        items.Add(it);
        byGridId[gridId] = it;

        onChanged?.Invoke();
        // Note: Persistence now handled by save system through InventoryDataBridge
        return it;
    }

    public bool RemoveByGridId(int gridId)
    {
        if (!byGridId.TryGetValue(gridId, out var it)) return false;
        byGridId.Remove(gridId);
        items.Remove(it);
        onChanged?.Invoke();
        // Note: Persistence now handled by save system through InventoryDataBridge
        return true;
    }

    public RigGearInventoryItem FindByGridId(int gridId)
        => byGridId.TryGetValue(gridId, out var it) ? it : null;

    // ===================== Persistence =====================
    // Note: Persistence is now handled by the save system through InventoryDataBridge
    // This prevents slot contamination and ensures proper slot-specific storage

    RigUsableData ResolveGear(string idKey)
    {
        if (string.IsNullOrEmpty(idKey)) return null;
        // Adjust path if your assets live elsewhere.
        var all = Resources.LoadAll<RigUsableData>("Gear");
        foreach (var g in all) if (g && g.idKey == idKey) return g;
        Debug.LogWarning("[RigGearInventoryManager] Gear not found for idKey: " + idKey);
        return null;
    }
}
