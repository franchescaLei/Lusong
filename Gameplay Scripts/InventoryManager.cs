using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Authoritative inventory data (backend).
/// - Legacy path: 1x1 auto-drop via TryAddFish (kept for compatibility).
/// - New path: shape-aware placement coming from the visual grid:
///     RegisterFromGrid(...) when item is placed/rotated
///     RemoveByGridId(...)   when item is removed
/// </summary>
public class InventoryManager : MonoBehaviour
{
    public static InventoryManager I { get; private set; }

    [Header("Grid Size (boat hold)")]
    [Min(1)] public int columns = 6;
    [Min(1)] public int rows = 4;

    /// <summary> Fired whenever inventory changes (UI can listen). </summary>
    public Action onChanged;

    // ---- Internal state ----
    // Legacy occupancy only used by TryAddFish (1x1). Shape-aware items are tracked by 'items' + 'byGridId'.
    bool[,] cells; // true = occupied (legacy 1x1 path)
    public readonly List<InventoryItem> items = new List<InventoryItem>();

    // Fast lookup for items that came from the visual grid
    readonly Dictionary<int, InventoryItem> byGridId = new Dictionary<int, InventoryItem>();

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);
        EnsureCellsBuffer();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        columns = Mathf.Max(1, columns);
        rows = Mathf.Max(1, rows);
    }
#endif

    void EnsureCellsBuffer()
    {
        if (cells == null || cells.GetLength(0) != columns || cells.GetLength(1) != rows)
            cells = new bool[columns, rows];
    }

    // ------------------------------------------------------------------
    // Legacy API (kept so existing calls won't break)
    // ------------------------------------------------------------------

    /// <summary>
    /// Legacy 1x1 auto-drop. Returns false if no single free cell.
    /// Use RegisterFromGrid for DREDGE-style shapes.
    /// </summary>
    public bool TryAddFish(FishData fish, bool juvenile, out InventoryItem created)
    {
        created = null;
        if (!fish) return false;

        EnsureCellsBuffer();

        // basic 1x1
        Vector2Int size = new Vector2Int(1, 1);
        if (!FindFreeRect(size, out var anchor)) return false;

        // occupy
        cells[anchor.x, anchor.y] = true;

        var item = new InventoryItem
        {
            data = fish,
            juvenile = juvenile,
            size = size,
            anchor = anchor,
            gridId = -1, // not from shape-aware grid
            rotSteps = 0,
        };
        items.Add(item);

        onChanged?.Invoke();
        
        // Track fishdex for fish caught (but NOT achievement - only track when sold)
        if (fish != null)
        {
            // Track fishdex (mark fish as caught)
            FishdexTracker.MarkCaught(fish);
            Debug.Log($"[InventoryManager] Fish marked as caught in FishdexTracker: {fish.fishName}");
        }
        
        created = item;
        return true;
    }

    /// <summary>
    /// Removes the item. Frees legacy occupancy if it was placed via TryAddFish (gridId < 0).
    /// Shape-aware items should generally be removed through RemoveByGridId so UI & data stay in sync.
    /// </summary>
    public bool RemoveItem(InventoryItem item)
    {
        if (item == null) return false;

        // If this came from the visual grid, prefer RemoveByGridId so we keep both maps in sync.
        if (item.gridId >= 0)
            return RemoveByGridId(item.gridId);

        // Legacy (1x1)
        bool removed = items.Remove(item);
        if (!removed) return false;

        EnsureCellsBuffer();
        if (item.anchor.x >= 0 && item.anchor.x < columns &&
            item.anchor.y >= 0 && item.anchor.y < rows)
        {
            cells[item.anchor.x, item.anchor.y] = false;
        }

        onChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Computes total sell value, clears everything (legacy + shape-aware), and returns the coins.
    /// </summary>
    public int SellAllAndClear()
    {
        int total = 0;
        foreach (var it in items)
        {
            // mutant variant uses mutant price; else base
            int price = it.data.isMutant ? it.data.mutantSellPrice : it.data.baseSellPrice;
            if (it.juvenile) price = Mathf.RoundToInt(price * 0.5f); // simple juvenile rule
            total += Mathf.Max(0, price);
        }
        
        // Track achievement for coins earned from selling
        if (total > 0 && AchievementIntegration.Instance != null)
        {
            AchievementIntegration.Instance.OnCoinsEarnedFromSelling(total);
            Debug.Log($"[InventoryManager] Achievement tracked for coins earned: {total}");
        }
        
        ClearAll();
        return total;
    }

    /// <summary>
    /// Clears legacy occupancy, all items, and the gridId map. (UI should listen to onChanged and refresh.)
    /// </summary>
    public void ClearAll()
    {
        EnsureCellsBuffer();
        Array.Clear(cells, 0, cells.Length);
        items.Clear();
        byGridId.Clear();
        onChanged?.Invoke();
    }

    // ------------------------------------------------------------------
    // New shape-aware API (use these from your grid/bridge)
    // ------------------------------------------------------------------

    /// <summary>
    /// Register or update an item placed/rotated in the visual grid.
    /// - fish/juvenile: what was placed
    /// - gridId: id returned by the visual grid on Place(...)
    /// - footprint: exact occupied cells in grid coords
    /// - rotSteps: 0..3 (quarter turns) at placement time
    /// </summary>
    public InventoryItem RegisterFromGrid(
        FishData fish, bool juvenile, int gridId,
        List<Vector2Int> footprint, int rotSteps)
    {
        if (!fish || gridId < 0 || footprint == null || footprint.Count == 0)
            return null;

        // 🔒 Reject if any cell in the new footprint is already occupied by an existing item
        for (int i = 0; i < items.Count; i++)
        {
            var existingItem = items[i];
            if (existingItem == null || existingItem.cells == null) continue;
            for (int a = 0; a < existingItem.cells.Count; a++)
            {
                var cA = existingItem.cells[a];
                for (int b = 0; b < footprint.Count; b++)
                {
                    if (cA == footprint[b])
                    {
                        Debug.Log("[InventoryManager] Cell occupied @ " + cA + " — rejecting");
                        return null;
                    }
                }
            }
        }

        // Update existing
        if (byGridId.TryGetValue(gridId, out var existing))
        {
            existing.data = fish;
            existing.juvenile = juvenile;
            existing.rotSteps = rotSteps;
            existing.cells.Clear();
            existing.cells.AddRange(footprint);
            onChanged?.Invoke();
            return existing;
        }

        // Create new
        var it = new InventoryItem
        {
            data = fish,
            juvenile = juvenile,
            rotSteps = rotSteps,
            gridId = gridId
        };
        it.cells.AddRange(footprint);

        items.Add(it);
        byGridId[gridId] = it;

        onChanged?.Invoke();
        
        // Track fishdex for fish caught (but NOT achievement - only track when sold)
        if (fish != null)
        {
            // Track fishdex (mark fish as caught)
            FishdexTracker.MarkCaught(fish);
            Debug.Log($"[InventoryManager] Fish marked as caught in FishdexTracker: {fish.fishName}");
        }
        
        return it;
    }

    /// <summary>
    /// Remove an item that was placed via the visual grid (keeps maps in sync).
    /// </summary>
    public bool RemoveByGridId(int gridId)
    {
        if (!byGridId.TryGetValue(gridId, out var it)) return false;

        byGridId.Remove(gridId);
        items.Remove(it);

        onChanged?.Invoke();
        return true;
    }

    /// <summary> Optional helper if another system needs to query by grid id. </summary>
    public InventoryItem FindByGridId(int gridId)
    {
        return byGridId.TryGetValue(gridId, out var it) ? it : null;
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    /// <summary>
    /// Legacy helper: since size=1x1, return the first empty cell. (Kept for compatibility.)
    /// </summary>
    bool FindFreeRect(Vector2Int size, out Vector2Int anchor)
    {
        EnsureCellsBuffer();

        // since size = 1x1, this is just the first empty cell
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
                if (!cells[x, y])
                {
                    anchor = new Vector2Int(x, y);
                    return true;
                }

        anchor = default;
        return false;
    }
}
