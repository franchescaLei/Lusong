using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Visual controller for a DREDGE-style grid inventory.
/// - Place new items: call SelectShape(icon, baseShape, allowRotate) then tap an empty spot.
/// - Select existing item: tap the occupied cell (enables Throw button).
/// - Rearrange: long-press on an occupied cell → drag → drop (keeps same gridId; no data loss).
/// - Throw: press the Throw button when an item is selected.
/// 
/// Events:
///   OnPlaced (gridId, rotSteps, baseShape, icon)   -> used by BoatInventoryBridge for NEW catches
///   OnRemoved (gridId)                              -> remove from backend
///   OnRotated (gridId, rotSteps, baseShape)        -> also fired on MOVE to persist footprint
/// 
/// NOTE: Requires InventoryGrid helpers:
///   bool  CanPlaceForId(bool[,] shape, int ox, int oy, int ignoreId)
///   bool  MoveId(int id, bool[,] shape, int ox, int oy)
///   bool  TryGetOrigin(int id, out int ox, out int oy)
/// </summary>
public class InventoryUI : MonoBehaviour
{
    [Header("Refs")]
    public InventoryGrid grid;
    public RectTransform cellsRoot;   // parent for cell buttons (with GridCell)
    public RectTransform itemsRoot;   // parent for item overlays
    public RectTransform cellPrefab;  // prefab with Image + GridCell (raycast on)

    [Header("Layout")]
    public Vector2 cellSize = new Vector2(96, 96);
    public Vector2 spacing = new Vector2(8, 8);
    public Vector2 padding = new Vector2(8, 8);

    [Header("Selection / Throw")]
    public Button throwButton;        // assign in Inspector (leave disabled in prefab)
    public Button moveButton;          // NEW: assign in Inspector
    public bool useLongPressToMove = false;  // NEW: default OFF (button-driven move)
	public Button showInfoButton;     // NEW: optional "Show Info" button
    
    [Header("Bridge Reference (for real-time updates)")]
    public BoatInventoryBridge bridgeReference;  // DIRECT reference to avoid GetComponent issues

    bool moveClickMode = false;
	// --------- PUBLIC EVENTS (Bridge subscribes here) ---------
    public event Action<int, int, bool[,], Sprite> OnPlaced;     // (gridId, rotSteps, baseShape, icon)
    public event Action<int> OnRemoved;                           // (gridId)
    public event Action<int, int, bool[,]> OnRotated;             // (gridId, rotSteps, baseShape)  // also used for MOVE
	public event Action<int> OnShowInfoRequested;                 // NEW: (gridId)
    public event Action<int> OnItemSelected;                      // NEW: (gridId) - when an item is selected
    public event Action OnItemDeselected;                         // NEW: when no item is selected

    // --------- INTERNAL STATE ---------
    // For “placing a new item” (after Keep)
    bool[,] selectedBaseShape;     // what to place (null = not placing)
    Sprite selectedIcon;
    int selectedRotSteps = 0;
    bool selectedAllowRotate = true;

    // Mappings for existing grid overlays
    readonly Dictionary<int, RectTransform> idToOverlay = new();
    readonly Dictionary<int, Sprite> idToSprite = new();
    readonly Dictionary<int, bool[,]> idToBase = new();
    readonly Dictionary<int, int> idToRot = new();

    // Grid selection (for Throw)
    int selectedId = -1;
    Outline selectedOutline;

    // Dragging state
    bool isDragging = false;
    int draggingId = -1;
    RectTransform draggingRT;
    bool[,] draggingBase;
    int draggingRot;
    int dragStartOx, dragStartOy;
    int dragCandidateOx, dragCandidateOy;
    bool dragCandidateValid = false;
    public int SelectedId => selectedId;   // read-only accessor
    public int OverlayCount => idToOverlay.Count;   // read-only accessor for debugging
    Camera uiCam;

    // ---------- Unity ----------
    void Awake()
    {
        var cv = GetComponentInParent<Canvas>();
        uiCam = (cv && cv.renderMode == RenderMode.ScreenSpaceCamera) ? cv.worldCamera : null;

        if (throwButton)
        {
            throwButton.onClick.AddListener(ThrowSelected);
            throwButton.interactable = false;
        }

		// NEW: wire Show Info button if assigned
		if (showInfoButton)
		{
			showInfoButton.onClick.AddListener(() =>
			{
				// SFX: show info button
				if (SoundEffectsManager.Instance != null)
					SoundEffectsManager.Instance.PlaySoundEffect("MenuButton");
				
				if (selectedId >= 0) OnShowInfoRequested?.Invoke(selectedId);
			});
			showInfoButton.interactable = false;
		}

        // InventoryUI.cs  (inside Awake, where you wire throwButton)
        if (moveButton)
        {
            moveButton.onClick.AddListener(() =>
            {
                if (selectedId >= 0) moveClickMode = true;   // arm relocation mode
            });
            moveButton.interactable = false;
        }

    }

    void OnEnable()
    {
        // Rebuild cells if needed when the panel is shown
        if (cellsRoot && cellsRoot.childCount == 0) BuildGrid();
    }

    void Update()
    {
        if (!isDragging || draggingRT == null) return;

        // current rotated shape for the item being dragged
        bool[,] shape = draggingBase;
        for (int i = 0; i < draggingRot; i++) shape = Rotate90(shape);
        int w = shape.GetLength(0), h = shape.GetLength(1);

        if (!ScreenToItemsLocal(Input.mousePosition, out var local)) return;
        LocalToGridOrigin(local, w, h, out dragCandidateOx, out dragCandidateOy);

        // Valid if we can place, ignoring the same id we’re dragging
        dragCandidateValid = grid.CanPlaceForId(shape, dragCandidateOx, dragCandidateOy, draggingId);

        // Move the overlay with the pointer
        draggingRT.anchoredPosition = CellPos(dragCandidateOx, dragCandidateOy);

        // Visual feedback
        var img = draggingRT.GetComponent<Image>();
        img.color = dragCandidateValid
            ? new Color(1f, 1f, 1f, 0.85f)
            : new Color(1f, 0.6f, 0.6f, 0.85f);

        // Drop
        if (Input.GetMouseButtonUp(0))
        {
            bool committed = false;
            if (dragCandidateValid)
            {
                // Move in the grid while keeping the SAME id
                committed = grid.MoveId(draggingId, shape, dragCandidateOx, dragCandidateOy);
                if (committed)
                {
                    // Persist footprint/rotSteps to backend
                    OnRotated?.Invoke(draggingId, draggingRot, draggingBase);

                    // SFX: item moved
                    if (SoundEffectsManager.Instance != null)
                        SoundEffectsManager.Instance.PlaySoundEffect("MoveItem");
                }
            }
            EndDragging(committed);
        }
    }

    // ---------- Public API ----------
    /// <summary>Called by BoatInventoryBridge when player pressed Keep in the catch UI.</summary>
    public void SelectShape(Sprite icon, bool[,] baseShape, bool allowRotate = true)
    {
        selectedIcon = icon;
        selectedBaseShape = baseShape;
        selectedAllowRotate = allowRotate;
        selectedRotSteps = 0;
        // Optional: show a small “place this” ghost, but not required
    }
    // Call this before starting any new placement to ensure we are NOT moving an old item.
    public void ForceExitMoveModeAndClear()
    {
        // kill any pending "move by button" state
        // (this field exists in your class, leave name as-is)
        var field = typeof(InventoryUI).GetField("moveClickMode",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (field != null) field.SetValue(this, false);

        // fully clear both selections
        ClearSelection();               // clears selectedId, outline, throw/move button state
        ClearSelectionForPlacement();   // clears placement ghost (selectedBaseShape etc.)
    }
    /// <summary>Fully reset interaction so the next action is "place new", not move.</summary>
    public void ResetInteractionState()
    {
        // Exit any move-by-button mode
        // (this field exists in the class)
        var field = typeof(InventoryUI).GetField("moveClickMode",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (field != null) field.SetValue(this, false);

        // Clear both selection types
        ClearSelectionForPlacement();  // clears placing ghost (selectedBaseShape, etc.)
        ClearSelection();              // clears selectedId/highlight and disables buttons
    }

    public void ClearSelectionForPlacement()
    {
        selectedBaseShape = null;
        selectedIcon = null;
        selectedRotSteps = 0;
        selectedAllowRotate = true;
    }

    /// <summary>Clears current grid selection (for Throw/highlight).</summary>
    public void ClearSelection()
    {
        selectedId = -1;
        if (selectedOutline) Destroy(selectedOutline);
        selectedOutline = null;
        if (throwButton) throwButton.interactable = false;
        if (moveButton) moveButton.interactable = false;  // NEW
		if (showInfoButton) showInfoButton.interactable = false; // NEW
        
        // Fire deselection event
        OnItemDeselected?.Invoke();
    }

    /// <summary>Rebuild all cell buttons for the current grid size.</summary>
    public void BuildGrid()
    {
        if (!grid || !cellsRoot || !cellPrefab) return;

        // Clean
        for (int i = cellsRoot.childCount - 1; i >= 0; i--)
            Destroy(cellsRoot.GetChild(i).gameObject);

        // Size the itemsRoot to the total pixel size of the grid (for hit tests)
        var totalW = grid.cols * cellSize.x + (grid.cols - 1) * spacing.x + 2 * padding.x;
        var totalH = grid.rows * cellSize.y + (grid.rows - 1) * spacing.y + 2 * padding.y;
        if (itemsRoot) itemsRoot.sizeDelta = new Vector2(totalW, totalH);
        if (cellsRoot) cellsRoot.sizeDelta = new Vector2(totalW, totalH);

        // Build cell buttons
        for (int y = 0; y < grid.rows; y++)
        {
            for (int x = 0; x < grid.cols; x++)
            {
                var cell = Instantiate(cellPrefab, cellsRoot);
                var rt = cell;
                rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
                rt.sizeDelta = cellSize;
                rt.anchoredPosition = CellPos(x, y);

                var gc = cell.GetComponent<GridCell>();
                if (!gc) gc = cell.gameObject.AddComponent<GridCell>();
                gc.Init(x, y, this);
            }
        }

        // Keep existing overlays (if any) as-is
    }

    // ---------- GridCell callbacks ----------
    /// <summary>Short tap on a cell.</summary>
    public void OnCellTapped(int gx, int gy)
    {
        int idAtCell = grid.GetIdAt(gx, gy);

        // If placing a new item (from Keep)
        if (selectedBaseShape != null)
        {
            var shape = GetRotated(selectedBaseShape, selectedRotSteps);
            int w = shape.GetLength(0), h = shape.GetLength(1);

            if (!grid.CanPlace(shape, gx, gy)) return;

            int newId = grid.Place(shape, gx, gy);
            if (newId < 0) return;

            // Make overlay
            var rt = MakeOverlayRect(gx, gy, w, h);
            var img = rt.GetComponent<Image>();
            img.sprite = selectedIcon; img.preserveAspect = true;

            idToOverlay[newId] = rt;
            idToSprite[newId] = selectedIcon;
            idToBase[newId] = selectedBaseShape;
            idToRot[newId] = selectedRotSteps;

            OnPlaced?.Invoke(newId, selectedRotSteps, selectedBaseShape, selectedIcon);

            // Done placing one item
            ClearSelectionForPlacement();
            ClearSelection(); // also clear Throw selection state
            return;
        }
        // InventoryUI.cs — OnCellTapped(int gx, int gy)  (at method start)
        if (moveClickMode && selectedId >= 0)
        {
            // Use the item's current rotation and base shape
            if (!idToBase.TryGetValue(selectedId, out var baseShape)) { moveClickMode = false; return; }
            int rot = idToRot.TryGetValue(selectedId, out var r) ? r : 0;
            var rotated = GetRotated(baseShape, rot);
            int w = rotated.GetLength(0), h = rotated.GetLength(1);

            // Try to place at (gx, gy) ignoring our own current footprint
            if (grid.CanPlaceForId(rotated, gx, gy, selectedId))
            {
                if (grid.MoveId(selectedId, rotated, gx, gy))
                {
                    // DON'T update UI position here - let bridge rebuild handle it
                    // This prevents desync between UI and backend state
                    
                    // Update rotation tracking
                    idToRot[selectedId] = rot;

                    // Notify backend of the move (this will trigger proper rebuild)
                    OnRotated?.Invoke(selectedId, rot, baseShape);
                }
            }

            moveClickMode = false;    // exit move mode regardless of success
            return;                   // consume this tap
        }


        // Not placing → act as SELECT if occupied, else clear selection
        if (idAtCell >= 0)
        {
            SelectGridId(idAtCell);
        }
        else
        {
            ClearSelection();
        }
    }

    /// <summary>Long-press on a cell → start dragging the item at that cell (if any).</summary>
    // InventoryUI.cs
    public void OnCellLongPressed(int gx, int gy)
    {
        if (!useLongPressToMove) return;   // NEW: ignore long-press if disabled
        int id = grid.GetIdAt(gx, gy);
        if (id < 0) return;
        StartDragging(id);
    }


    // ---------- Throw ----------
    public void ThrowSelected()
    {
        if (selectedId < 0) return;

        if (grid.RemoveId(selectedId))
        {
            if (idToOverlay.TryGetValue(selectedId, out var rt)) Destroy(rt.gameObject);
            idToOverlay.Remove(selectedId);
            idToSprite.Remove(selectedId);
            idToBase.Remove(selectedId);
            idToRot.Remove(selectedId);

            OnRemoved?.Invoke(selectedId);
        }
        ClearSelection();
    }

    // ---------- Dragging core ----------
    void StartDragging(int id)
    {
        if (!idToOverlay.TryGetValue(id, out var rt)) return;
        draggingId = id;
        isDragging = true;
        draggingRT = rt;
        draggingBase = idToBase[id];
        draggingRot = idToRot.TryGetValue(id, out var r) ? r : 0;

        // remember original origin
        grid.TryGetOrigin(id, out dragStartOx, out dragStartOy);

        // visual: float the overlay (semi-transparent + ignore raycasts)
        var img = draggingRT.GetComponent<Image>();
        img.raycastTarget = false;
        img.color = new Color(img.color.r, img.color.g, img.color.b, 0.7f);

        // keep selected while dragging (Throw stays enabled)
        SelectGridId(id);
    }
    public void OnCellDoubleTapped(int gx, int gy)
    {
        int id = grid.GetIdAt(gx, gy);
        if (id < 0) return;

        if (!idToBase.TryGetValue(id, out var baseShape)) return;

        // current -> next rotation
        int oldRot = idToRot.TryGetValue(id, out var r) ? r : 0;
        int newRot = (oldRot + 1) % 4;

        // rotate the shape
        bool[,] rotated = GetRotated(baseShape, newRot);

        // keep the same origin (only rotate if it still fits there)
        if (!grid.TryGetOrigin(id, out int ox, out int oy)) return;
        if (!grid.MoveId(id, rotated, ox, oy)) return; // bail if it can’t fit in-place

        // update overlay size & position
        if (!idToOverlay.TryGetValue(id, out var rt)) return;
        int w = rotated.GetLength(0), h = rotated.GetLength(1);
        rt.sizeDelta = new Vector2(
            w * cellSize.x + (w - 1) * spacing.x,
            h * cellSize.y + (h - 1) * spacing.y);
        rt.anchoredPosition = CellPos(ox, oy);

        // persist rotation and notify backend
        idToRot[id] = newRot;
        OnRotated?.Invoke(id, newRot, baseShape);
    }

    void EndDragging(bool committed)
    {
        if (!isDragging) return;

        var img = draggingRT.GetComponent<Image>();
        img.raycastTarget = true;
        img.color = new Color(img.color.r, img.color.g, img.color.b, 1f);

        if (!committed)
        {
            // snap back
            draggingRT.anchoredPosition = CellPos(dragStartOx, dragStartOy);
        }

        // selection stays on this item
        isDragging = false;
        draggingId = -1;
        draggingRT = null;
    }

    // ---------- Helpers ----------
    // InventoryUI.cs
    void SelectGridId(int id)
    {
        selectedId = id;
        if (throwButton) throwButton.interactable = true;
        if (moveButton) moveButton.interactable = true;   // NEW
		if (showInfoButton) showInfoButton.interactable = true; // NEW
        
        // Fire selection event
        OnItemSelected?.Invoke(id);
                                                          // ... existing outline code
    }


    // Put inside InventoryUI.cs
    // Draw an overlay for an EXISTING item (no events fired)
    public void AddOverlayForExisting(int id, bool[,] baseShape, int rotSteps, int ox, int oy, Sprite icon)
    {
        idToBase[id] = baseShape;
        idToRot[id] = rotSteps;
        idToSprite[id] = icon;

        var shape = GetRotated(baseShape, rotSteps);
        int w = shape.GetLength(0), h = shape.GetLength(1);

        var rt = MakeOverlayRect(ox, oy, w, h);
        var img = rt.GetComponent<Image>();
        img.sprite = icon;
        img.preserveAspect = true;
        img.raycastTarget = false;

        idToOverlay[id] = rt;
    }

    // Remove ALL overlays & caches on this UI (no backend effect)
    public void ClearAllOverlaysAndCaches()
    {
        Debug.Log($"[InventoryUI] ClearAllOverlaysAndCaches clearing {idToOverlay.Count} overlays");
        foreach (var kv in idToOverlay)
            if (kv.Value) 
            {
                Debug.Log($"[InventoryUI] Destroying overlay for gridId: {kv.Key}");
                // Use DestroyImmediate to prevent ghost sprites
                if (Application.isPlaying)
                    DestroyImmediate(kv.Value.gameObject);
                else
                    Destroy(kv.Value.gameObject);
            }
        idToOverlay.Clear();
        idToSprite.Clear();
        idToBase.Clear();
        idToRot.Clear();
        ClearSelection();
        ClearSelectionForPlacement();
        
        // Force Canvas to rebuild immediately to clear ghost sprites
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(canvas.GetComponent<RectTransform>());
        }
    }




    RectTransform MakeOverlayRect(int ox, int oy, int w, int h)
    {
        var go = new GameObject("ItemOverlay", typeof(RectTransform), typeof(Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(itemsRoot, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;

        rt.sizeDelta = new Vector2(
            w * cellSize.x + (w - 1) * spacing.x,
            h * cellSize.y + (h - 1) * spacing.y);

        rt.anchoredPosition = CellPos(ox, oy);

        // 🔴 IMPORTANT: overlays should NOT receive raycasts
        var img = rt.GetComponent<Image>();
        img.raycastTarget = false;

        return rt;
    }


    Vector2 CellPos(int gx, int gy)
    {
        float x = padding.x + gx * (cellSize.x + spacing.x);
        float y = padding.y + gy * (cellSize.y + spacing.y);
        return new Vector2(x, y);
    }

    bool ScreenToItemsLocal(Vector2 screen, out Vector2 local)
        => RectTransformUtility.ScreenPointToLocalPointInRectangle(itemsRoot, screen, uiCam, out local);

    void LocalToGridOrigin(Vector2 local, int w, int h, out int gx, out int gy)
    {
        gx = Mathf.FloorToInt((local.x - padding.x) / (cellSize.x + spacing.x));
        gy = Mathf.FloorToInt((local.y - padding.y) / (cellSize.y + spacing.y));
        gx = Mathf.Clamp(gx, 0, grid.cols - w);
        gy = Mathf.Clamp(gy, 0, grid.rows - h);
    }

    static bool[,] Rotate90(bool[,] src)
    {
        int w = src.GetLength(0), h = src.GetLength(1);
        var dst = new bool[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                dst[y, w - 1 - x] = src[x, y];
        return dst;
    }

    bool[,] GetRotated(bool[,] baseShape, int rotSteps)
    {
        bool[,] s = baseShape;
        for (int i = 0; i < rotSteps; i++) s = Rotate90(s);
        return s;
    }

    // ---------- OPTIONAL: expose a rotate button for the "placing" flow ----------
    public void RotateSelectionCW()
    {
        if (selectedBaseShape == null || !selectedAllowRotate) return;
        selectedRotSteps = (selectedRotSteps + 1) % 4;
    }


}
