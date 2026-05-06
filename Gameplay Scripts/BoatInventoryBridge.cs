using System.Collections.Generic;
using UnityEngine;

public class BoatInventoryBridge : MonoBehaviour
{
    [Header("Refs")]
    public GlobalInventoryManager global;  // OPTIONAL � drag in Inspector; falls back if null
    public InventoryUI ui;
    public InventoryGrid grid; // drag InventoryService here
    bool _hydrating = false;
    bool _placingNewItem = false;  // NEW: prevent rebuilds during placement

    FishData pendingFish;
    bool pendingJuvenile;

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
            Debug.LogWarning("[BoatInventoryBridge] BridgeManager.Instance is null, creating it now");
            var bridgeManagerGO = new GameObject("BridgeManager");
            bridgeManagerGO.AddComponent<SaveSystem.BridgeManager>();
        }
    }

    /// <summary>
    /// Self-repair method to fix broken references after scene transitions
    /// </summary>
    public void SelfRepair()
    {
        if (!global) global = GlobalInventoryManager.I;
        if (!ui) ui = GetComponent<InventoryUI>();
        if (!grid && ui) grid = ui.GetComponent<InventoryGrid>();
        
        if (ui)
        {
            ui.OnPlaced += HandlePlaced;
            ui.OnRemoved += HandleRemoved;
            ui.OnRotated += HandleRotated; // optional persistence
			ui.OnShowInfoRequested += HandleShowInfo; // NEW
        }
    }

    /// <summary>
    /// Force complete bridge recreation and test - call this when bridge seems broken
    /// </summary>
    public void ForceRecreateAndTest()
    {
        Debug.Log("[BoatInventoryBridge] Force recreating and testing bridge...");
        
        // Ensure BridgeManager exists
        EnsureBridgeManagerExists();
        
        // Self-repair first
        SelfRepair();
        
        // Force a complete rebuild to test if everything works
        if (ui != null && grid != null && global != null)
        {
            Debug.Log("[BoatInventoryBridge] Bridge appears functional, forcing rebuild...");
            RebuildFromGlobal();
        }
        else
        {
            Debug.LogError($"[BoatInventoryBridge] Bridge still broken - UI: {ui != null}, Grid: {grid != null}, Global: {global != null}");
            
            // AGGRESSIVE: Try to force bridge recreation through BridgeManager
            if (SaveSystem.BridgeManager.Instance != null)
            {
                Debug.Log("[BoatInventoryBridge] Attempting to force bridge recreation through BridgeManager...");
                SaveSystem.BridgeManager.Instance.EnsureBridgesExist();
                SaveSystem.BridgeManager.Instance.RefreshAllBridges();
            }
        }
    }

    // ---------- Ensure grid & UI are ready before any placement/rebuild ----------
    void EnsureGridReady()
    {
        if (!ui || !grid) return;

        // Make sure grid knows its size (no-op if already set)
        grid.SetSize(grid.cols, grid.rows);

        // Build clickable cell-buttons if none exist yet
        var cellsRootField = typeof(InventoryUI).GetField("cellsRoot",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        var cellsRoot = cellsRootField != null ? (RectTransform)cellsRootField.GetValue(ui) : null;
        if (cellsRoot && cellsRoot.childCount == 0)
            ui.BuildGrid();

        // Clear any stale selection/ghost
        ui.ForceExitMoveModeAndClear();
    }

    // Called by your caught panel�s Keep button
    public bool BeginAddCatch(FishData fish, bool juvenile)
    {
        if (!ui || fish == null) return false;

        Debug.Log($"[BoatInventoryBridge] BeginAddCatch called for {fish.fishName}, juvenile: {juvenile}");
        
        // Clear any existing placement flag first
        if (_placingNewItem)
        {
            Debug.LogWarning("[BoatInventoryBridge] Clearing existing placement flag before starting new placement");
            _placingNewItem = false;
            pendingFish = null;
            pendingJuvenile = false;
        }
        
        // Ensure the grid and UI are constructed and not in a stale state
        EnsureGridReady();
        
        _placingNewItem = true;  // Flag that we're starting placement - prevent rebuilds
        
        // Auto-trigger placement safeguard after 10 seconds if manual placement fails
        if (gameObject.activeInHierarchy)
        {
            StartCoroutine(TriggerPlacementSafeguardAfterDelay(10f));
        }
        
        pendingFish = fish;
        pendingJuvenile = juvenile;

        // Force all fish to be 1x1 (like oil/trash) - NO ROTATION, NO COMPLEX SHAPES
        bool[,] baseShape = new bool[1, 1] { { true } };
        Sprite icon = fish.fishSprite;

        Debug.Log($"[BoatInventoryBridge] Calling ui.SelectShape with forced 1x1 shape for {fish.fishName} - NO ROTATION");
        ui.SelectShape(icon, baseShape, false); // disable rotation completely
        
        Debug.Log($"[BoatInventoryBridge] BeginAddCatch completed, ready for manual placement");
        return true;
    }

    /// <summary>
    /// Add item directly to backend and UI grid at earliest free cell (top-left scan)
    /// Uses the same simple approach as trash/oil minigames
    /// </summary>
    private bool AddDirectToBoatGrid(FishData fish, bool juvenile)
    {
        if (fish == null) return false;
        // 1x1 base shape - all fish are 1x1 like trash/oil
        bool[,] baseShape = new bool[1, 1] { { true } };

        // Use our own UI and grid references
        var uiRef = ui;
        var gridRef = grid;
        if (uiRef == null || gridRef == null)
        {
            // Fallback to legacy backend add
            InventoryItem created;
            return InventoryManager.I != null && InventoryManager.I.TryAddFish(fish, juvenile, out created);
        }

        // Ensure grid sized
        gridRef.SetSize(gridRef.cols, gridRef.rows);

        // Find earliest free origin scanning rows (y) then columns (x)
        for (int y = 0; y < gridRef.rows; y++)
        {
            for (int x = 0; x < gridRef.cols; x++)
            {
                if (!gridRef.CanPlace(baseShape, x, y)) continue;
                int newId = gridRef.Place(baseShape, x, y);
                if (newId < 0) continue;

                // Draw overlay immediately
                var icon = fish.fishSprite;
                uiRef.AddOverlayForExisting(newId, baseShape, 0, x, y, icon);

                // Persist to backend using the same id/footprint
                var fpOk = gridRef.TryGetFootprint(newId, out var fp);
                if (!fpOk) fp = new System.Collections.Generic.List<Vector2Int> { new Vector2Int(x, y) };

                if (global && global.boatManager)
                {
                    // Register with the global boat manager using the same logic as HandlePlaced
                    var item = global.RegisterFishFromGrid(fish, juvenile, newId, fp, 0);
                    Debug.Log($"[BoatInventoryBridge] Global registration result: {item != null}");
                    return item != null;
                }
                else if (InventoryManager.I)
                {
                    var item = InventoryManager.I.RegisterFromGrid(fish, juvenile, newId, fp, 0);
                    Debug.Log($"[BoatInventoryBridge] InventoryManager registration result: {item != null}");
                    return item != null;
                }
                Debug.LogError("[BoatInventoryBridge] No valid registration target found in AddDirectToBoatGrid!");
                return false;
            }
        }
        return false; // no space
    }
    
    /// <summary>
    /// Public method to cancel ongoing placement and clear the flag
    /// </summary>
    public void CancelPlacement()
    {
        if (_placingNewItem)
        {
            Debug.Log("[BoatInventoryBridge] Canceling ongoing placement");
            _placingNewItem = false;
            pendingFish = null;
            pendingJuvenile = false;
            ui.ClearSelection();
        }
    }

    /// <summary>
    /// Safety method to clear placement flag if it gets stuck
    /// </summary>
    public void ForceClearPlacementFlag()
    {
        if (_placingNewItem)
        {
            Debug.LogWarning("[BoatInventoryBridge] Force clearing stuck placement flag");
            _placingNewItem = false;
            pendingFish = null;
            pendingJuvenile = false;
        }
    }

    /// <summary>
    /// Automatic placement safeguard - places pending item automatically if manual placement failed
    /// Uses the same logic as DynamiteFishing for consistent behavior
    /// </summary>
    public bool TryAutomaticPlacement()
    {
        if (!_placingNewItem || pendingFish == null)
        {
            Debug.Log("[BoatInventoryBridge] No pending item for automatic placement");
            return false;
        }

        Debug.Log($"[BoatInventoryBridge] Attempting automatic placement for {pendingFish.fishName}");
        
        // Use the same automatic placement logic as DynamiteFishing
        bool success = AddDirectToBoatGrid(pendingFish, pendingJuvenile);
        
        if (success)
        {
            Debug.Log($"[BoatInventoryBridge] Automatic placement successful for {pendingFish.fishName}");
            
            // Apply the same side effects as manual placement (karma, fishdex, achievements)
            ApplyPlacementSideEffects(pendingFish, pendingJuvenile);
            
            // CRITICAL: Rebuild UI to make items immediately active/movable
            Debug.Log("[BoatInventoryBridge] Rebuilding UI after automatic placement to activate items");
            RebuildFromGlobal();
            
            // Clear placement state
            _placingNewItem = false;
            pendingFish = null;
            pendingJuvenile = false;
            
            // SFX: placed fish into boat inventory
            if (SoundEffectsManager.Instance != null)
            {
                SoundEffectsManager.Instance.PlaySoundEffect("PlaceFish");
            }
        }
        else
        {
            Debug.LogWarning($"[BoatInventoryBridge] Automatic placement failed for {pendingFish.fishName} - no space available");
        }
        
        return success;
    }

    /// <summary>
    /// Public method to trigger automatic placement safeguard from external scripts
    /// Useful when starting new fishing/collecting activities
    /// </summary>
    public void TriggerPlacementSafeguard()
    {
        if (_placingNewItem)
        {
            Debug.Log("[BoatInventoryBridge] External trigger for placement safeguard");
            TryAutomaticPlacement();
        }
    }

    /// <summary>
    /// Checks if there's a pending placement that hasn't been completed
    /// Used by FishCatchUI to verify placement success
    /// </summary>
    public bool IsPlacementPending()
    {
        return _placingNewItem && pendingFish != null;
    }

    /// <summary>
    /// Checks if a specific fish was successfully placed in the inventory
    /// Used for verification after placement attempts
    /// </summary>
    public bool WasFishPlaced(FishData fish, bool juvenile)
    {
        if (fish == null) return false;
        
        // Check if the fish exists in the current inventory
        if (InventoryManager.I != null)
        {
            foreach (var item in InventoryManager.I.items)
            {
                if (item != null && item.data == fish && item.juvenile == juvenile)
                {
                    Debug.Log($"[BoatInventoryBridge] Fish found in inventory: {fish.fishName}, juvenile: {juvenile}");
                    return true;
                }
            }
        }
        
        // Also check if there's a visual representation in the grid
        if (ui != null && grid != null)
        {
            // Check if any grid cell has the fish sprite by checking grid IDs
            for (int y = 0; y < grid.rows; y++)
            {
                for (int x = 0; x < grid.cols; x++)
                {
                    int gridId = grid.GetIdAt(x, y);
                    if (gridId >= 0)
                    {
                        // Find the item with this grid ID
                        if (InventoryManager.I != null)
                        {
                            foreach (var item in InventoryManager.I.items)
                            {
                                if (item != null && item.gridId == gridId && item.data == fish && item.juvenile == juvenile)
                                {
                                    Debug.Log($"[BoatInventoryBridge] Fish found in grid at ({x}, {y}): {fish.fishName}, juvenile: {juvenile}");
                                    return true;
                                }
                            }
                        }
                    }
                }
            }
        }
        
        Debug.LogWarning($"[BoatInventoryBridge] Fish not found in inventory or grid: {fish.fishName}, juvenile: {juvenile}");
        return false;
    }

    /// <summary>
    /// Apply the same side effects as manual placement (karma, fishdex, achievements)
    /// </summary>
    private void ApplyPlacementSideEffects(FishData fish, bool juvenile)
    {
        if (fish == null) return;

        // Apply karma consequences (same as HandlePlaced)
        if (juvenile)
        {
            // Player catches and keeps juvenile fish - karma plus 2
            GameManager.Instance?.ChangeKarma(2);
            Debug.Log($"[BoatInventoryBridge] Juvenile fish auto-placed - karma +2");
        }
        else if (fish.isEndangered)
        {
            // Player catches and keeps endangered species - karma plus 5
            GameManager.Instance?.ChangeKarma(5);
            Debug.Log($"[BoatInventoryBridge] Endangered fish auto-placed - karma +5");
        }
        
        // Mark fish as caught in FishdexTracker
        FishdexTracker.MarkCaught(fish);
        Debug.Log($"[BoatInventoryBridge] Fish marked as caught in FishdexTracker: {fish.fishName}");
        
        // Track achievement for fish caught
        if (AchievementIntegration.Instance != null)
        {
            AchievementIntegration.Instance.OnFishCaught(fish);
            Debug.Log($"[BoatInventoryBridge] Achievement tracked for fish: {fish.fishName}");
        }
    }


    void HandlePlaced(int gridId, int rotSteps, bool[,] baseShape, Sprite icon)
    {
        if (_hydrating) return;
        if (!grid) return;
        if (!grid.TryGetFootprint(gridId, out var fp)) fp = new List<Vector2Int>();

        Debug.Log($"[BoatInventoryBridge] HandlePlaced called for gridId: {gridId}, fish: {pendingFish?.fishName}, juvenile: {pendingJuvenile}");

        bool registered = false;
        if (global && global.boatManager)
        {
            var item = global.RegisterFishFromGrid(pendingFish, pendingJuvenile, gridId, fp, rotSteps);
            registered = item != null;
            Debug.Log($"[BoatInventoryBridge] Global registration result: {registered}");
        }
        else if (InventoryManager.I)
        {
            var item = InventoryManager.I.RegisterFromGrid(pendingFish, pendingJuvenile, gridId, fp, rotSteps);
            registered = item != null;
            Debug.Log($"[BoatInventoryBridge] InventoryManager registration result: {registered}");
        }
        else
        {
            Debug.LogError("[BoatInventoryBridge] No valid registration target found!");
        }

        // Apply karma consequences and FishdexTracker ONLY when fish is actually placed
        if (pendingFish != null)
        {
            if (pendingJuvenile)
            {
                // Player catches and keeps juvenile fish - karma plus 2
                GameManager.Instance?.ChangeKarma(2);
                Debug.Log($"[BoatInventoryBridge] Juvenile fish placed - karma +2");
            }
            else if (pendingFish.isEndangered)
            {
                // Player catches and keeps endangered species - karma plus 5
                GameManager.Instance?.ChangeKarma(5);
                Debug.Log($"[BoatInventoryBridge] Endangered fish placed - karma +5");
            }
            
            // Mark fish as caught in FishdexTracker
            FishdexTracker.MarkCaught(pendingFish);
            Debug.Log($"[BoatInventoryBridge] Fish marked as caught in FishdexTracker: {pendingFish.fishName}");
            
            // NOTE: Achievement tracking removed - only track fish when sold, not when caught
        }

        // Verify registration was successful
        if (registered)
        {
            Debug.Log($"[BoatInventoryBridge] Registration successful for {pendingFish?.fishName} at gridId: {gridId}");
        }
        else
        {
            Debug.LogError($"[BoatInventoryBridge] Registration FAILED for {pendingFish?.fishName} at gridId: {gridId}");
        }

        // Clear placement state
        pendingFish = null;
        pendingJuvenile = false;
        _placingNewItem = false;  // Clear placement flag
        ui.ClearSelection();
        
        // SFX: placed fish into boat inventory
        if (SoundEffectsManager.Instance != null)
        {
            SoundEffectsManager.Instance.PlaySoundEffect("PlaceFish");
        }
        
        Debug.Log($"[BoatInventoryBridge] HandlePlaced completed, item placed at gridId: {gridId}");
        
        // Item is already placed and visible, no need to rebuild
    }
    void HandleRemoved(int gridId)
    {
        if (_hydrating) return;
        Debug.Log($"[BoatInventoryBridge] HandleRemoved called for gridId: {gridId}");
        
        // Try multiple ways to find the item BEFORE removal (item should still exist in backend)
        InventoryItem removedItem = null;
        if (global != null)
        {
            removedItem = global.FindFishByGridId(gridId);
            Debug.Log($"[BoatInventoryBridge] Lookup via global: {(removedItem != null ? "FOUND" : "NOT FOUND")}");
        }
        
        if (removedItem == null && InventoryManager.I != null)
        {
            removedItem = InventoryManager.I.FindByGridId(gridId);
            Debug.Log($"[BoatInventoryBridge] Lookup via InventoryManager.I: {(removedItem != null ? "FOUND" : "NOT FOUND")}");
        }
        
        bool isTrash = false;
        bool isOil = false;
        
        if (removedItem != null && removedItem.data != null)
        {
            Debug.Log($"[BoatInventoryBridge] Found item: {removedItem.data.fishName}, gridId: {gridId}");
            
            // Get TrashDatabase (ScriptableObject) - use Resources.FindObjectsOfTypeAll for ScriptableObjects
            TrashDatabase trashDB = null;
            var allTrashDBs = Resources.FindObjectsOfTypeAll<TrashDatabase>();
            if (allTrashDBs != null && allTrashDBs.Length > 0)
            {
                trashDB = allTrashDBs[0];
                Debug.Log($"[BoatInventoryBridge] Found TrashDatabase: {(trashDB != null ? "YES" : "NO")}");
            }
            else
            {
                Debug.LogWarning("[BoatInventoryBridge] TrashDatabase not found via Resources.FindObjectsOfTypeAll");
            }
            
            // Check if item is trash or oil (same logic as GlobalInventoryManager and ShopSeller)
            isTrash = ShopSellService.IsTrash(removedItem.data, trashDB);
            isOil = ShopSellService.IsOil(removedItem.data);
            
            Debug.Log($"[BoatInventoryBridge] Item type check - isTrash: {isTrash}, isOil: {isOil}, trashDB: {(trashDB != null ? "found" : "null")}");
            
            if (isTrash || isOil)
            {
                // Show warning notification BEFORE applying pollution effects
                if (NotificationManager.Instance != null)
                {
                    NotificationManager.Instance.ShowNotification(NotificationManager.NotificationType.Warning_ThrowTrash, 
                                                                 "warning_throwtrash_first");
                    Debug.Log("[BoatInventoryBridge] Showing throw trash warning notification");
                }
                
                // Increase pollution by 1 when throwing trash/oil from inventory (throw button)
                // Note: We apply pollution here explicitly to ensure it happens, then pass withConsequences=false
                // to GlobalInventoryManager to prevent double-counting
                if (GameManager.Instance != null)
                {
                    float pollutionBefore = GameManager.Instance.pollutionLevel;
                    GameManager.Instance.IncreasePollution(1);
                    float pollutionAfter = GameManager.Instance.pollutionLevel;
                    string itemType = isTrash ? "trash" : "oil";
                    Debug.Log($"[BoatInventoryBridge] {itemType} thrown from inventory (throw button) - pollution increased from {pollutionBefore} to {pollutionAfter}");
                }
                else
                {
                    Debug.LogError("[BoatInventoryBridge] GameManager.Instance is null! Cannot increase pollution.");
                }
                
                // Remove from inventory with consequences=false to prevent double pollution increase
                // (we already increased pollution above)
                if (global != null)
                {
                    global.RemoveFishByGridId(gridId, false);
                }
                else if (InventoryManager.I != null)
                {
                    InventoryManager.I.RemoveByGridId(gridId);
                }
            }
            else
            {
                // For non-trash/oil items, use normal removal with consequences (for karma changes)
                if (global != null)
                {
                    global.RemoveFishByGridId(gridId, true);
                }
                else if (InventoryManager.I != null)
                {
                    InventoryManager.I.RemoveByGridId(gridId);
                }
            }
        }
        else
        {
            Debug.LogWarning($"[BoatInventoryBridge] Item not found for gridId {gridId} - cannot check if trash/oil. Removing anyway.");
            // Item not found, just remove it
            if (global != null)
            {
                global.RemoveFishByGridId(gridId, true);
            }
            else if (InventoryManager.I != null)
            {
                InventoryManager.I.RemoveByGridId(gridId);
            }
        }
        
        // Immediate rebuild like FishCatchUI does - no coroutines!
        // BUT don't rebuild if we're in the middle of placing a new item
        if (!_placingNewItem)
        {
            Debug.Log("[BoatInventoryBridge] Calling RebuildFromGlobal immediately");
            RebuildFromGlobal();
        }
        else
        {
            Debug.Log("[BoatInventoryBridge] Skipping rebuild during new item placement");
        }
    }

    private System.Collections.IEnumerator DelayedRebuild()
    {
        yield return new WaitForEndOfFrame();
        RebuildFromGlobal();
    }
    
    private System.Collections.IEnumerator TriggerPlacementSafeguardAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (_placingNewItem)
        {
            Debug.LogWarning($"[BoatInventoryBridge] Manual placement timeout after {delay} seconds - triggering automatic placement safeguard");
            TryAutomaticPlacement();
        }
    }

    private System.Collections.IEnumerator ClearPlacementFlagAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (_placingNewItem)
        {
            Debug.LogWarning($"[BoatInventoryBridge] Auto-clearing placement flag after {delay} seconds timeout");
            _placingNewItem = false;
            pendingFish = null;
            pendingJuvenile = false;
        }
    }

    void HandleRotated(int gridId, int rotSteps, bool[,] baseShape)
    {
        if (_hydrating) return;
        if (!grid) return;
        if (!grid.TryGetFootprint(gridId, out var fp)) return;

        // This is a MOVE operation (no rotation functionality in UI)
        var g = global;
        if (g != null)
        {
            var it = g.FindFishByGridId(gridId);
            if (it != null) 
            { 
                it.rotSteps = rotSteps; 
                it.cells = new List<Vector2Int>(fp); 
                // Don't trigger full rebuild for move operations - just update the data
                // g.onChanged?.Invoke(); 
            }
        }
        else
        {
            var it = InventoryManager.I?.FindByGridId(gridId);
            if (it != null) 
            { 
                it.rotSteps = rotSteps; 
                it.cells.Clear(); 
                it.cells.AddRange(fp); 
                // Don't trigger full rebuild for move operations - just update the data
                // InventoryManager.I.onChanged?.Invoke(); 
            }
        }
        
        // Force immediate complete rebuild to prevent ghost sprites
        // BUT don't rebuild if we're in the middle of placing a new item
        if (!_placingNewItem)
        {
            Debug.Log("[BoatInventoryBridge] Calling RebuildFromGlobal after move operation");
            
            // Check if bridge is properly connected, force recreation if broken
            if (ui == null || grid == null || global == null)
            {
                Debug.LogWarning("[BoatInventoryBridge] Bridge appears broken after move, forcing recreation...");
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
        else
        {
            Debug.Log("[BoatInventoryBridge] Skipping rebuild during new item placement (move)");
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
        if (ui != null && grid != null && global != null && global.boatManager != null)
        {
            Debug.Log("[BoatInventoryBridge] ForceUIRefreshAfterMove: Performing additional UI refresh");
            RebuildFromGlobal();
        }
    }

    public void RebuildFromGlobal()
    {
        if (!global || !global.boatManager || !ui || !grid) return;

        // CRITICAL: Don't rebuild if we're in the middle of placing a new item
        if (_placingNewItem)
        {
            Debug.Log("[BoatInventoryBridge] Skipping rebuild during placement to preserve placement ghost");
            return;
        }

        _hydrating = true;
        EnsureGridReady();

        Debug.Log($"[BoatInventoryBridge] RebuildFromGlobal starting, backend has {global.boatManager.items.Count} items");

        // clear visuals & occupancy
        ui.ClearAllOverlaysAndCaches();
        grid.ClearAllOccupancy();

        // iterate all fish items stored globally
        var list = global.boatManager.items;   // existing backend list
        foreach (var it in list)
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
            var icon = it.data ? it.data.fishSprite : null;
            ui.AddOverlayForExisting(it.gridId, baseShape, 0 /* treat current as base */, minx, miny, icon);
        }

        Debug.Log($"[BoatInventoryBridge] RebuildFromGlobal finished rebuilding from {list.Count} backend items, UI now shows {ui.OverlayCount} overlays");
        _hydrating = false;
    }

    void OnEnable()
    {
        // Don't auto-rebuild on enable (like oil/trash) - only rebuild when explicitly needed
        // Don't subscribe to global.onChanged to avoid overlay destruction during fish placement
        // Oil/trash don't have this subscription and work fine
    }
    
    private System.Collections.IEnumerator DelayedRefresh()
    {
        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame(); // Wait 2 frames to ensure everything is ready
        RebuildFromGlobal();
    }
    void OnDisable()
    {
        if (global != null) global.onChanged -= RebuildFromGlobal;
    }

	// NEW: Show info popup for selected fish item
	void HandleShowInfo(int gridId)
	{
		if (global == null || global.boatManager == null) return;
		var it = global.boatManager.FindByGridId(gridId);
		if (it == null || it.data == null) return;

		var gm = GameManager.Instance;
		bool isTrash = (gm != null && System.Array.IndexOf(gm.possibleTrash, it.data) >= 0);
		bool isOil = false;
		if (gm != null && gm.possibleOil != null)
		{
			for (int i = 0; i < gm.possibleOil.Length; i++) if (gm.possibleOil[i] == it.data) { isOil = true; break; }
		}

		// Reuse prefabs from minigame UIs
		var fishingUI = FindObjectOfType<FishingMinigameUI>(true);
		var oilUI = FindObjectOfType<OilCollectionMinigameUI>(true);
		var canvas = GetComponentInParent<Canvas>();
		if (!canvas) return;

		if (isTrash)
		{
			if (fishingUI == null) return;
			var trashPrefabField = typeof(FishingMinigameUI).GetField("trashPanelPrefab",
				System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
			var trashPrefab = trashPrefabField != null ? (GameObject)trashPrefabField.GetValue(fishingUI) : null;
			if (!trashPrefab) return;
			var panel = Instantiate(trashPrefab);
			var rt = panel.transform as RectTransform;
			rt.SetParent(canvas.transform, false);
			rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
			var t = panel.GetComponent<TrashCatchUI>();
			if (t)
			{
				t.boatInventoryPanel = null;
				t.bridge = this;
				t.SetupInfoOnly(it.data);
			}
			panel.SetActive(true);
			panel.transform.SetAsLastSibling();
		}
		else if (isOil)
		{
			if (fishingUI == null) return;
			var trashPrefabField = typeof(FishingMinigameUI).GetField("trashPanelPrefab",
				System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
			var trashPrefab = trashPrefabField != null ? (GameObject)trashPrefabField.GetValue(fishingUI) : null;
			if (!trashPrefab) return;
			var panel = Instantiate(trashPrefab);
			var rt = panel.transform as RectTransform;
			rt.SetParent(canvas.transform, false);
			rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
			var t = panel.GetComponent<TrashCatchUI>();
			if (t)
			{
				t.boatInventoryPanel = null;
				t.bridge = this;
				t.SetupInfoOnly(it.data);
			}
			panel.SetActive(true);
			panel.transform.SetAsLastSibling();
		}
		else
		{
			if (fishingUI == null) return;
			var fishPrefabField = typeof(FishingMinigameUI).GetField("fishPanelPrefab",
				System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
			var fishPrefab = fishPrefabField != null ? (GameObject)fishPrefabField.GetValue(fishingUI) : null;
			if (!fishPrefab) return;
			var panel = Instantiate(fishPrefab);
			var rt = panel.transform as RectTransform;
			rt.SetParent(canvas.transform, false);
			rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
			var uiComp = panel.GetComponent<FishCatchUI>();
			if (uiComp)
			{
				uiComp.boatInventoryPanel = null;
				uiComp.bridge = this;
				uiComp.SetupInfoOnly(it.data, it.juvenile);
			}
			panel.SetActive(true);
			panel.transform.SetAsLastSibling();
		}
	}


}
