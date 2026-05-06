// RigInventoryBridge.cs
using System.Collections.Generic;
using UnityEngine;
using SaveSystem;

public class RigInventoryBridge : MonoBehaviour
{
    [Header("Panel Refs")]
    public InventoryUI ui;            // the InventoryUI on your Rig panel
    public InventoryGrid grid;        // the InventoryGrid on your Rig panel

    [Header("Backends")]
    public EngineInventoryManager manager;      // existing engine backend (optional if you use Global)
    public GlobalInventoryManager global;       // drag InventoryService (GlobalInventoryManager) here
    
    [Header("Collector Integration")]
    public CollectorRigBridge collectorBridge;  // optional: for deploy button functionality (unified for both trash and oil)

    // Cache while placing a NEW item (e.g., from a shop)
    EngineData pendingEngine;
    RigUsableData pendingGear;

    // Internal guard so rebuilds don't fire events into the backend
    bool _hydrating = false;

    void Awake()
    {
        // Ensure BridgeManager exists before self-repair
        EnsureBridgeManagerExists();
        SelfRepair();
    }
    
    /// <summary>
    /// Ensure BridgeManager exists, create it if it doesn't
    /// </summary>
    private void EnsureBridgeManagerExists()
    {
        if (SaveSystem.BridgeManager.Instance == null)
        {
            Debug.LogWarning("[RigInventoryBridge] BridgeManager.Instance is null, creating it now");
            var bridgeManagerGO = new GameObject("BridgeManager");
            bridgeManagerGO.AddComponent<SaveSystem.BridgeManager>();
        }
    }

    /// <summary>
    /// Self-repair method to fix broken references after scene transitions
    /// </summary>
    public void SelfRepair()
    {
        if (!ui) ui = GetComponent<InventoryUI>();
        if (!grid) grid = GetComponent<InventoryGrid>();
        if (!global) global = GlobalInventoryManager.I;
        if (!manager) manager = EngineInventoryManager.I;

        if (ui)
        {
            // Reconnect UI events (critical for scene transitions)
            ui.OnPlaced += HandlePlaced;
            ui.OnRemoved += HandleRemoved;
            ui.OnRotated += HandleRotatedOrMoved; // rotation AND moves share the same callback
            ui.OnItemSelected += HandleItemSelected; // NEW: handle item selection
            ui.OnItemDeselected += HandleItemDeselected; // NEW: handle item deselection
        }
    }
    
    /// <summary>
    /// Force complete bridge recreation and test - call this when bridge seems broken
    /// </summary>
    public void ForceRecreateAndTest()
    {
        Debug.Log("[RigInventoryBridge] Force recreating and testing bridge...");
        
        // Ensure BridgeManager exists
        EnsureBridgeManagerExists();
        
        // Self-repair first
        SelfRepair();
        
        // Force a complete rebuild to test if everything works
        if (ui != null && grid != null && global != null)
        {
            Debug.Log("[RigInventoryBridge] Bridge appears functional, forcing rebuild...");
            RebuildFromGlobal();
        }
        else
        {
            Debug.LogError($"[RigInventoryBridge] Bridge still broken - UI: {ui != null}, Grid: {grid != null}, Global: {global != null}");
            
            // AGGRESSIVE: Try to force bridge recreation through BridgeManager
            if (SaveSystem.BridgeManager.Instance != null)
            {
                Debug.Log("[RigInventoryBridge] Attempting to force bridge recreation through BridgeManager...");
                SaveSystem.BridgeManager.Instance.EnsureBridgesExist();
                SaveSystem.BridgeManager.Instance.RefreshAllBridges();
            }
        }
    }

    void OnEnable()
    {
        // Always hydrate this panel from the global state when it is shown
        RebuildFromGlobal();
        if (global != null) global.onChanged += RebuildFromGlobal;
        if (manager != null) manager.onChanged += RebuildFromGlobal; // safety if you fall back
        
        // Hook up engine stats refresh
        if (manager != null) manager.onChanged += RefreshBoatEngineStats;
        
        // Hook up gear manager changes
        if (global != null && global.gearManager != null) 
            global.gearManager.onChanged += RebuildFromGlobal;
            
        // Try to reconnect collectorBridge if it's null (for scene transitions)
        if (collectorBridge == null)
        {
            TryReconnectCollectorBridge();
        }
    }

    void OnDisable()
    {
        if (global != null) global.onChanged -= RebuildFromGlobal;
        if (manager != null) manager.onChanged -= RebuildFromGlobal;
        if (manager != null) manager.onChanged -= RefreshBoatEngineStats;
        
        // Unhook gear manager changes
        if (global != null && global.gearManager != null) 
            global.gearManager.onChanged -= RebuildFromGlobal;
    }

    void OnDestroy()
    {
        if (ui)
        {
            ui.OnPlaced -= HandlePlaced;
            ui.OnRemoved -= HandleRemoved;
            ui.OnRotated -= HandleRotatedOrMoved;
            ui.OnItemSelected -= HandleItemSelected; // NEW: unsubscribe from selection events
            ui.OnItemDeselected -= HandleItemDeselected; // NEW: unsubscribe from deselection events
        }
    }

    // ---------- NEW: make sure grid & cell-buttons exist before placement ----------
    void EnsureGridReady()
    {
        if (!ui || !grid) return;

        // ensure grid knows its size (no-op if already set)
        grid.SetSize(grid.cols, grid.rows);

        // build clickable cell-buttons if none exist yet
        var cellsRootField = typeof(InventoryUI).GetField("cellsRoot",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        var cellsRoot = cellsRootField != null ? (RectTransform)cellsRootField.GetValue(ui) : null;
        if (cellsRoot && cellsRoot.childCount == 0)
            ui.BuildGrid();

        // Clear any stale selection/ghost
        ui.ForceExitMoveModeAndClear();
    }
    // ------------------------------------------------------------------------------

    // -------------------- Public API --------------------

    /// <summary>
    /// Call this when you want to add a NEW engine via the UI (e.g., from a shop).
    /// It "arms" the InventoryUI so the next tap places the engine.
    /// </summary>
    public void BeginAddEngine(EngineData engine)
    {
        if (!ui || engine == null) return;

        EnsureGridReady(); // <-- important: fixes the "first buy can't place" issue
        ui.ForceExitMoveModeAndClear();
        pendingEngine = engine;
        pendingGear = null; // Clear any pending gear

        // Provide the base (unrotated) shape + icon for the placement ghost
        bool[,] baseShape = engine.GetBaseShape();   // base footprint (unrotated)
        Sprite icon = engine.icon;             // overlay sprite
        bool allowRotate = engine.allowRotate;

        ui.SelectShape(icon, baseShape, allowRotate);
    }

    /// <summary>
    /// Call this when you want to add a NEW gear via the UI (e.g., from a shop).
    /// It "arms" the InventoryUI so the next tap places the gear.
    /// </summary>
    public void BeginAddGear(RigUsableData gear)
    {
        if (!ui || gear == null) return;

        EnsureGridReady(); // <-- important: fixes the "first buy can't place" issue
        ui.ForceExitMoveModeAndClear();
        pendingGear = gear;
        pendingEngine = null; // Clear any pending engine

        // Provide the base (unrotated) shape + icon for the placement ghost
        bool[,] baseShape = gear.GetBaseShape();   // base footprint (unrotated)
        Sprite icon = gear.icon;             // overlay sprite
        bool allowRotate = gear.allowRotate;

        ui.SelectShape(icon, baseShape, allowRotate);
    }

    /// <summary>
    /// Rebuild this panel from whatever is in the global rig inventory right now.
    /// Safe to call anytime (e.g., when switching tabs to Rig).
    /// </summary>
    public void RebuildFromGlobal()
    {
        if (!ui || !grid) return;

        _hydrating = true;
        EnsureGridReady(); // Ensure grid is ready before rebuilding (like boat inventory)

        // 1) Clear visuals + grid occupancy
        ui.ClearAllOverlaysAndCaches();   // InventoryUI helper you already have
        grid.ClearAllOccupancy();         // InventoryGrid helper you already have

        // 2) Rebuild engines from global or fallback manager
        IReadOnlyList<EngineInventoryItem> engines = null;
        if (global && global.rigManager) engines = global.rigManager.All;
        else if (manager) engines = manager.All;

        if (engines != null)
        {
            foreach (var it in engines)
            {
                if (it == null || it.gridId < 0 || it.cells == null || it.cells.Count == 0) continue;
                RebuildItem(it.gridId, it.cells, it.rotSteps, it.data?.icon);
            }
        }

        // 3) Rebuild gears from global gear manager
        if (global && global.gearManager)
        {
            var gears = global.gearManager.All;
            foreach (var it in gears)
            {
                if (it == null || it.gridId < 0 || it.cells == null || it.cells.Count == 0) continue;
                RebuildItem(it.gridId, it.cells, it.rotSteps, it.data?.icon);
            }
        }

        _hydrating = false;
    }

    /// <summary>
    /// Helper method to rebuild a single item in the UI
    /// </summary>
    void RebuildItem(int gridId, List<Vector2Int> cells, int rotSteps, Sprite icon)
    {
        if (cells == null || cells.Count == 0) return;

        // Compute top-left origin and a BASE (unrotated) shape that fits the footprint
        int minx = int.MaxValue, miny = int.MaxValue, maxx = int.MinValue, maxy = int.MinValue;
        foreach (var c in cells)
        {
            if (c.x < minx) minx = c.x; if (c.y < miny) miny = c.y;
            if (c.x > maxx) maxx = c.x; if (c.y > maxy) maxy = c.y;
        }
        int w = (maxx - minx + 1);
        int h = (maxy - miny + 1);

        var baseShape = new bool[w, h];
        foreach (var c in cells) baseShape[c.x - minx, c.y - miny] = true;

        // Put the item into THIS panel's grid using the same id and occupied cells
        grid.AdoptByCells(gridId, cells);

        // Draw the overlay in THIS panel (no events fired)
        ui.AddOverlayForExisting(gridId, baseShape, rotSteps, minx, miny, icon);
    }

    // -------------------- UI event handlers --------------------

    // Called when user finishes placing a NEW item (after BeginAddEngine or BeginAddGear)
    void HandlePlaced(int gridId, int rotSteps, bool[,] baseShape, Sprite icon)
    {
        if (_hydrating) return;              // ignore synthetic changes during rebuild
        if (!grid) return;

        // Get the actual footprint just placed
        if (!grid.TryGetFootprint(gridId, out var fp)) fp = new List<Vector2Int>();

        // Handle engine placement
        if (pendingEngine != null)
        {
            // Persist to the global backend (or fallback manager)
            if (global && global.rigManager)
                global.RegisterEngineFromGrid(pendingEngine, gridId, fp, rotSteps);
            else if (manager)
                manager.RegisterFromGrid(pendingEngine, gridId, fp, rotSteps);

            // Clear the pending state + UI selection
            pendingEngine = null;
            ui.ClearSelection();
            
            // Refresh boat engine stats when engine is placed
            RefreshBoatEngineStats();
        }
        // Handle gear placement
        else if (pendingGear != null)
        {
            // Persist to the global gear backend
            if (global && global.gearManager)
                global.RegisterGearFromGrid(pendingGear, gridId, fp, rotSteps);

            // Clear the pending state + UI selection
            pendingGear = null;
            ui.ClearSelection();
        }
    }

    // Called when user rotates in place OR moves an existing item
    void HandleRotatedOrMoved(int gridId, int rotSteps, bool[,] baseShape)
    {
        if (_hydrating) return;
        if (!grid) return;
        if (!grid.TryGetFootprint(gridId, out var fp)) return;

        // Try to find in engines first
        if (global && global.rigManager)
        {
            var existing = global.FindEngineByGridId(gridId);
            if (existing != null)
            {
                existing.rotSteps = rotSteps;
                existing.cells = new List<Vector2Int>(fp);
                global.onChanged?.Invoke();
                
                // Force UI refresh after move operation (like boat inventory)
                Debug.Log("[RigInventoryBridge] Calling RebuildFromGlobal after move operation");
                
                // Check if bridge is properly connected, force recreation if broken
                if (ui == null || grid == null || global == null)
                {
                    Debug.LogWarning("[RigInventoryBridge] Bridge appears broken after move, forcing recreation...");
                    ForceRecreateAndTest();
                    return;
                }
                
                // Ensure UI is fully ready before rebuilding (especially after scene transitions)
                EnsureGridReady();
                
                // Force immediate rebuild
                RebuildFromGlobal();
                
                // Additional safety: Force UI refresh if we're in a scene transition state
                if (gameObject.activeInHierarchy)
                {
                    StartCoroutine(ForceUIRefreshAfterMove());
                }
                return;
            }
        }
        else if (manager)
        {
            var existing = manager.FindByGridId(gridId);
            if (existing != null)
            {
                existing.rotSteps = rotSteps;
                existing.cells.Clear();
                existing.cells.AddRange(fp);
                
                // Force UI refresh after move operation
                Debug.Log("[RigInventoryBridge] Calling RebuildFromGlobal after move operation (manager)");
                RebuildFromGlobal();
                return;
            }
        }

        // Try to find in gears
        if (global && global.gearManager)
        {
            var existing = global.FindGearByGridId(gridId);
            if (existing != null)
            {
                existing.rotSteps = rotSteps;
                existing.cells.Clear();
                existing.cells.AddRange(fp);
                global.onChanged?.Invoke();
                
                // Force UI refresh after move operation (like boat inventory)
                Debug.Log("[RigInventoryBridge] Calling RebuildFromGlobal after gear move operation");
                
                // Check if bridge is properly connected, force recreation if broken
                if (ui == null || grid == null || global == null)
                {
                    Debug.LogWarning("[RigInventoryBridge] Bridge appears broken after gear move, forcing recreation...");
                    ForceRecreateAndTest();
                    return;
                }
                
                // Ensure UI is fully ready before rebuilding (especially after scene transitions)
                EnsureGridReady();
                
                // Force immediate rebuild
                RebuildFromGlobal();
                
                // Additional safety: Force UI refresh if we're in a scene transition state
                if (gameObject.activeInHierarchy)
                {
                    StartCoroutine(ForceUIRefreshAfterMove());
                }
            }
        }
    }
    
    /// <summary>
    /// Force UI refresh after move operation, especially useful after scene transitions
    /// </summary>
    private System.Collections.IEnumerator ForceUIRefreshAfterMove()
    {
        // Wait a frame to ensure all UI updates are processed
        yield return null;
        
        // Force another rebuild to ensure UI is properly updated
        if (ui != null && grid != null && global != null)
        {
            Debug.Log("[RigInventoryBridge] ForceUIRefreshAfterMove: Performing additional UI refresh");
            RebuildFromGlobal();
        }
    }

    // Called when user presses Throw on a selected item
    void HandleRemoved(int gridId)
    {
        if (_hydrating) return;

        // Use the unified removal method from GlobalInventoryManager
        if (global)
            global.RemoveRigThingByGridId(gridId);
        else if (manager)
            manager.RemoveByGridId(gridId);
    }

    // ===================== Item Selection Integration =====================
    
    /// <summary>Handle when an item is selected in the rig inventory</summary>
    void HandleItemSelected(int gridId)
    {
        Debug.Log($"[RigInventoryBridge] HandleItemSelected called for gridId: {gridId}, collectorBridge: {collectorBridge != null}");
        
        // Try to find collectorBridge if it's null (fallback for scene transitions)
        if (collectorBridge == null) 
        {
            Debug.LogWarning("[RigInventoryBridge] collectorBridge is null, attempting to find it...");
            
            // Try to find it through BridgeManager first
            if (BridgeManager.Instance != null && BridgeManager.Instance.persistentCollectorBridge != null)
            {
                collectorBridge = BridgeManager.Instance.persistentCollectorBridge;
                Debug.Log("[RigInventoryBridge] Found collectorBridge through BridgeManager");
            }
            else
            {
                // Fallback: find any CollectorRigBridge in the scene
                var foundBridge = FindObjectOfType<CollectorRigBridge>();
                if (foundBridge != null)
                {
                    collectorBridge = foundBridge;
                    Debug.Log("[RigInventoryBridge] Found collectorBridge through FindObjectOfType");
                }
                else
                {
                    Debug.LogWarning("[RigInventoryBridge] No CollectorRigBridge found, cannot handle selection");
                    return;
                }
            }
        }
        
        // Try to find the item in gear inventory first
        if (global != null && global.gearManager != null)
        {
            var gearItem = global.FindGearByGridId(gridId);
            Debug.Log($"[RigInventoryBridge] Found gear item: {gearItem != null}");
            if (gearItem != null)
            {
                Debug.Log($"[RigInventoryBridge] Calling collectorBridge.OnCollectorSelected with gear item");
                collectorBridge.OnCollectorSelected(gearItem);
                return;
            }
        }
        
        // Try to find the item in engine inventory
        if (global != null && global.rigManager != null)
        {
            var engineItem = global.FindEngineByGridId(gridId);
            Debug.Log($"[RigInventoryBridge] Found engine item: {engineItem != null}");
            if (engineItem != null)
            {
                // Engines are not collectors, so hide deploy button
                Debug.Log("[RigInventoryBridge] Engine item selected, hiding deploy button");
                collectorBridge.OnNoCollectorSelected();
                return;
            }
        }
        
        // If we can't find the item, hide deploy button
        Debug.Log("[RigInventoryBridge] No item found, hiding deploy button");
        collectorBridge.OnNoCollectorSelected();
    }
    
    /// <summary>Handle when no item is selected in the rig inventory</summary>
    void HandleItemDeselected()
    {
        // Try to find collectorBridge if it's null (fallback for scene transitions)
        if (collectorBridge == null) 
        {
            // Try to find it through BridgeManager first
            if (BridgeManager.Instance != null && BridgeManager.Instance.persistentCollectorBridge != null)
            {
                collectorBridge = BridgeManager.Instance.persistentCollectorBridge;
            }
            else
            {
                // Fallback: find any CollectorRigBridge in the scene
                var foundBridge = FindObjectOfType<CollectorRigBridge>();
                if (foundBridge != null)
                {
                    collectorBridge = foundBridge;
                }
            }
        }
        
        if (collectorBridge != null)
        {
            collectorBridge.OnNoCollectorSelected();
        }
    }

    // ===================== Collector Bridge Reconnection =====================
    
    /// <summary>Try to reconnect the collectorBridge if it's null</summary>
    private void TryReconnectCollectorBridge()
    {
        Debug.Log("[RigInventoryBridge] Attempting to reconnect collectorBridge...");
        
        // Try to find it through BridgeManager first
        if (BridgeManager.Instance != null && BridgeManager.Instance.persistentCollectorBridge != null)
        {
            collectorBridge = BridgeManager.Instance.persistentCollectorBridge;
            Debug.Log("[RigInventoryBridge] Successfully reconnected collectorBridge through BridgeManager");
        }
        else
        {
            // Fallback: find any CollectorRigBridge in the scene
            var foundBridge = FindObjectOfType<CollectorRigBridge>();
            if (foundBridge != null)
            {
                collectorBridge = foundBridge;
                Debug.Log("[RigInventoryBridge] Successfully reconnected collectorBridge through FindObjectOfType");
            }
            else
            {
                Debug.LogWarning("[RigInventoryBridge] Could not find any CollectorRigBridge to reconnect");
            }
        }
    }

    // ===================== Engine Stats Integration =====================
    
    /// <summary>Refresh boat engine stats when rig inventory changes</summary>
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
