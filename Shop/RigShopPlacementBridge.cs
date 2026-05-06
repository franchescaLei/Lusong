using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// FishCatch-style hand placement for BOTH gear and engines on a rig panel.
/// - 1x1 only, no rotation
/// - Reject clicks on occupied cells (UI + manager level)
/// - Coins deducted per successful placement
/// - Rebuilds from global on open
/// - Includes optional debug: show per-cell gridId and logs
/// </summary>
public class RigShopPlacementBridge : MonoBehaviour
{
    [Header("Refs (same panel where your Rig grid is)")]
    public InventoryUI ui;                 // the clickable rig UI in the shop panel
    public InventoryGrid grid;             // the grid backing that UI
    public GlobalInventoryManager global;  // optional - will auto-detect if not assigned

    bool _hydrating = false;

    [Header("Behavior")]
    [Tooltip("If ON, after each placement we keep the ghost armed so player can place more copies. Coins are deducted per placement.")]
    public bool stayArmedForMultiple = false;

    [Tooltip("Show a one-liner after success (optional).")]
    public ShopOneLinerUI oneLinerUI;

    [Header("Debug")]
    [Tooltip("Draw small TMP labels on each cell with its gridId to catch duplicates quickly.")]
    public bool showCellIds = false;
    [Tooltip("Parent transform that holds the clickable cell buttons/objects (usually InventoryUI.cellsRoot). Optional.")]
    public Transform cellsRoot;
    [Tooltip("TMP text prefab for id labels (optional). If null, simple labels are created at runtime.")]
    public TMP_Text idLabelPrefab;

    // --- internal state ---
    EngineData pendingEngine;
    RigUsableData pendingGear;
    Sprite pendingIcon;
    int pendingPrice;

    static readonly bool[,] ONE_CELL = new bool[1, 1] { { true } };
    static readonly List<Vector2Int> ONE_CELL_FP = new() { Vector2Int.zero };

    PlayerCoinsManager Coins => PlayerCoinsManager.Instance;

    void Awake()
    {
        if (!ui) ui = GetComponent<InventoryUI>();
        if (!grid) grid = GetComponent<InventoryGrid>();
        
        // Auto-detect GlobalInventoryManager if not assigned (like BoatInventoryBridge does)
        if (!global) global = GlobalInventoryManager.I;

        if (ui)
        {
            ui.OnPlaced += HandlePlaced;
            ui.OnRemoved += HandleRemoved; // optional
        }
    }

    void Start()
    {
        // Ensure we have GlobalInventoryManager and rebuild when prefab starts
        if (!global) global = GlobalInventoryManager.I;
        if (global != null)
        {
            RebuildFromGlobal();
        }
    }

    // ====== ENTRY POINTS (called by Buy buttons) ======
    public void BeginAddGear(RigUsableData data)
    {
        if (!data) return;
        EnsureGridReady();

        pendingGear = data;
        pendingEngine = null;
        pendingPrice = Mathf.Max(0, data.price);
        pendingIcon = data.icon;

        ui.SelectShape(pendingIcon, ONE_CELL, false);
    }

    public void BeginAddEngine(EngineData data)
    {
        if (!data) return;
        EnsureGridReady();

        pendingEngine = data;
        pendingGear = null;
        pendingPrice = Mathf.Max(0, data.price);
        pendingIcon = data.icon;

        ui.SelectShape(pendingIcon, ONE_CELL, false);
    }

    // ====== UI Callbacks ======
    void HandlePlaced(int gridItemId, int rotSteps, bool[,] baseShape, Sprite icon)
    {
        if (!grid) return;

        // 1) Footprint (fallback to 1x1)
        List<Vector2Int> fp;
        if (!grid.TryGetFootprint(gridItemId, out fp) || fp == null || fp.Count == 0)
            fp = new List<Vector2Int> { Vector2Int.zero };

        // 2) Get origin of this placed item (ox,oy) from the grid
        int ox = 0, oy = 0;
        grid.TryGetOrigin(gridItemId, out ox, out oy);

        // 3) Convert to ANCHOR CELL id (unique per cell)
        int anchorId = oy * grid.cols + ox;
        int total = grid.cols * grid.rows;
        if (anchorId < 0 || anchorId >= total)
        {
            Debug.LogWarning($"[RigShopPlacementBridge] Invalid anchorId={anchorId} (total={total})");
            return;
        }

        // 4) Reject if that cell already has an engine or gear
        if ((EngineInventoryManager.I && EngineInventoryManager.I.IsOccupied(anchorId)) ||
            (RigGearInventoryManager.I && RigGearInventoryManager.I.IsOccupied(anchorId)))
        {
            Debug.Log($"[RigShopPlacementBridge] Cell OCCUPIED @ id={anchorId}");
            oneLinerUI?.ShowKey("Cell_Occupied");
            return; // keep ghost; do NOT charge
        }

        // 5) Register using the ANCHOR id (not gridItemId) - ALWAYS use GlobalInventoryManager
        bool success = false;
        if (pendingEngine)
        {
            // Always try GlobalInventoryManager first
            if (global != null) 
                success = global.RegisterEngineFromGrid(pendingEngine, anchorId, fp, 0) != null;
            else
            {
                // Fallback to individual manager
                var m = EngineInventoryManager.I;
                if (m != null) success = m.RegisterFromGrid(pendingEngine, anchorId, fp, 0) != null;
            }
        }
        else if (pendingGear)
        {
            // Always try GlobalInventoryManager first
            if (global != null) 
                success = global.RegisterGearFromGrid(pendingGear, anchorId, fp, 0) != null;
            else
            {
                // Fallback to individual manager
                var g = RigGearInventoryManager.I;
                if (g != null) success = g.RegisterFromGrid(pendingGear, anchorId, fp, 0) != null;
            }
        }

        if (!success)
        {
            oneLinerUI?.ShowKey("Cell_Occupied");
            return;
        }

        // Play rig placement sound effect
        if (SoundEffectsManager.Instance)
            SoundEffectsManager.Instance.PlaySoundEffect("PlaceOnRig");

        // 6) Charge coins on success
        var coins = PlayerCoinsManager.Instance;
        if (coins) { coins.AddCoins(-pendingPrice); coins.RefreshUI(); }

        // 7) Re-arm or clear ghost
        if (stayArmedForMultiple)
            ui.SelectShape(pendingIcon, new bool[1, 1] { { true } }, false);
        else
        {
            ui.ClearSelection();
            pendingEngine = null;
            pendingGear = null;
            pendingIcon = null;
            pendingPrice = 0;
        }

        oneLinerUI?.ShowKey("Buy_Success");
    }


    void HandleRemoved(int gridId)
    {
        // Optional: mirror removals if this panel allows removing existing overlays
        // RigGearInventoryManager.I?.RemoveByGridId(gridId);
        // EngineInventoryManager.I?.RemoveByGridId(gridId);
    }

    // ====== Rebuild (when panel opens) ======
    /// <summary>
    /// Call this when the rig panel is shown to ensure items are displayed
    /// </summary>
    public void ShowRigPanel()
    {
        // Ensure we have GlobalInventoryManager reference
        if (!global) global = GlobalInventoryManager.I;
        
        // Rebuild when panel is actually shown
        RebuildFromGlobal();
    }

    public void RebuildFromGlobal()
    {
        if (!global || !ui || !grid) return;

        Debug.Log($"[RigShopPlacementBridge] RebuildFromGlobal called on {gameObject.name}");
        Debug.Log($"[RigShopPlacementBridge] GlobalInventoryManager found: {global != null}");
        Debug.Log($"[RigShopPlacementBridge] RigManager found: {global.rigManager != null}");
        Debug.Log($"[RigShopPlacementBridge] GearManager found: {global.gearManager != null}");

        _hydrating = true;
        EnsureGridReady();

        // clear visuals & occupancy
        ui.ClearAllOverlaysAndCaches();
        grid.ClearAllOccupancy();

        // iterate all rig items stored globally - engines first
        if (global.rigManager != null)
        {
            var engines = global.rigManager.All;
            Debug.Log($"[RigShopPlacementBridge] Found {engines.Count} engines to rebuild");
            foreach (var it in engines)
            {
                if (it == null || it.gridId < 0 || it.cells == null || it.cells.Count == 0) continue;

                // compute origin (top-left) and base shape from footprint
                int minx = int.MaxValue, miny = int.MaxValue, maxx = int.MinValue, maxy = int.MinValue;
                foreach (var c in it.cells)
                {
                    if (c.x < minx) minx = c.x; if (c.y < miny) miny = c.y;
                    if (c.x > maxx) maxx = c.x; if (c.y > maxy) maxy = c.y;
                }
                int w = (maxx - minx + 1);
                int h = (maxy - miny + 1);

                // build base (unrotated) mask directly from the footprint
                var baseShape = new bool[w, h];
                foreach (var c in it.cells) baseShape[c.x - minx, c.y - miny] = true;

                // adopt in THIS panel's grid using the same id + exact cells
                grid.AdoptByCells(it.gridId, it.cells);

                // draw overlay in THIS panel
                var icon = it.data ? it.data.icon : null;
                ui.AddOverlayForExisting(it.gridId, baseShape, 0 /* treat current as base */, minx, miny, icon);
            }
        }

        // iterate all rig items stored globally - gears second
        if (global.gearManager != null)
        {
            var gears = global.gearManager.All;
            Debug.Log($"[RigShopPlacementBridge] Found {gears.Count} gears to rebuild");
            foreach (var it in gears)
            {
                if (it == null || it.gridId < 0 || it.cells == null || it.cells.Count == 0) continue;

                // compute origin (top-left) and base shape from footprint
                int minx = int.MaxValue, miny = int.MaxValue, maxx = int.MinValue, maxy = int.MinValue;
                foreach (var c in it.cells)
                {
                    if (c.x < minx) minx = c.x; if (c.y < miny) miny = c.y;
                    if (c.x > maxx) maxx = c.x; if (c.y > maxy) maxy = c.y;
                }
                int w = (maxx - minx + 1);
                int h = (maxy - miny + 1);

                // build base (unrotated) mask directly from the footprint
                var baseShape = new bool[w, h];
                foreach (var c in it.cells) baseShape[c.x - minx, c.y - miny] = true;

                // adopt in THIS panel's grid using the same id + exact cells
                grid.AdoptByCells(it.gridId, it.cells);

                // draw overlay in THIS panel
                var icon = it.data ? it.data.icon : null;
                ui.AddOverlayForExisting(it.gridId, baseShape, 0 /* treat current as base */, minx, miny, icon);
            }
        }

        // Optional: draw debug labels
        if (showCellIds) DrawIdLabels();
        
        _hydrating = false;
    }

    // --- Helpers ---
    void EnsureGridReady()
    {
        if (!grid || !ui) return;

        // If your InventoryGrid exposes SetSize/cols/rows, this forces a rebuild to cover all slots.
        // (These methods/fields exist in your project based on earlier scripts.)
        try
        {
            grid.SetSize(grid.cols, grid.rows);
        }
        catch { /* ignore if not available */ }

        if (ui.cellsRoot && ui.cellsRoot.childCount == 0)
        {
            ui.BuildGrid(); // creates clickable cells
        }

        // default the cellsRoot ref for debug overlay
        if (!cellsRoot) cellsRoot = ui.cellsRoot;
    }

    (bool[,] baseShape, int minx, int miny) BuildBaseFromCells(List<Vector2Int> cells)
    {
        int minx = int.MaxValue, miny = int.MaxValue, maxx = int.MinValue, maxy = int.MinValue;
        foreach (var c in cells)
        {
            if (c.x < minx) minx = c.x;
            if (c.y < miny) miny = c.y;
            if (c.x > maxx) maxx = c.x;
            if (c.y > maxy) maxy = c.y;
        }
        int w = (maxx - minx + 1);
        int h = (maxy - miny + 1);

        var baseShape = new bool[w, h];
        foreach (var c in cells) baseShape[c.x - minx, c.y - miny] = true;

        return (baseShape, minx, miny);
    }

    void DrawIdLabels()
    {
        if (!cellsRoot) return;

        // Clear previous labels
        for (int i = 0; i < cellsRoot.childCount; i++)
        {
            var cell = cellsRoot.GetChild(i);
            var old = cell.GetComponentInChildren<TMP_Text>(true);
            if (old && old.gameObject.name.StartsWith("cellId_", System.StringComparison.Ordinal))
                Destroy(old.gameObject);
        }

        // Add a tiny label to each cell with its index (assumes child index == gridId in your setup)
        for (int i = 0; i < cellsRoot.childCount; i++)
        {
            var cell = cellsRoot.GetChild(i) as RectTransform;
            if (!cell) continue;

            TMP_Text label = idLabelPrefab;
            if (!label)
            {
                var go = new GameObject("cellId_" + i, typeof(RectTransform));
                go.transform.SetParent(cell, false);
                label = go.AddComponent<TextMeshProUGUI>();
                label.fontSize = 14;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                var rt = (RectTransform)label.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(1, 0);
                rt.pivot = new Vector2(1, 0);
                rt.anchoredPosition = new Vector2(-4, 4);
            }
            else
            {
                label = Instantiate(label, cell);
                label.gameObject.name = "cellId_" + i;
            }

            label.text = i.ToString();
        }
    }

    void OnEnable()
    {
        // Ensure we have GlobalInventoryManager reference
        if (!global) global = GlobalInventoryManager.I;
        
        // Rebuild when panel is enabled (like when switching tabs)
        if (global != null)
        {
            RebuildFromGlobal();
        }
    }

    void OnDisable()
    {
        if (global != null) global.onChanged -= RebuildFromGlobal;
    }
}
