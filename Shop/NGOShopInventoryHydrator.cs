using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// READ-ONLY mirroring of global inventories into a local Boat/Rig grid UI.
/// - Boat: InventoryManager.I.items (fish/trash)
/// - Rig:  EngineInventoryManager.I.All (engines) + RigGearInventoryManager.I.All (gear)
/// - Rebuilds cells if needed; draws overlay sprites at saved footprints
/// - No dragging/throwing here; display-only
/// </summary>
public class NGOShopInventoryHydrator : MonoBehaviour
{
    [Header("Boat (fish/trash)")]
    public InventoryUI boatUI;
    public InventoryGrid boatGrid;

    [Header("Rig (engines + gear)")]
    public InventoryUI rigUI;
    public InventoryGrid rigGrid;

    [Header("Options")]
    public bool rebuildCells = true;

    void OnEnable()
    {
        HydrateBoat();
        HydrateRig();   // now draws engines AND gear
        
        // Subscribe to global inventory changes to keep shop displays in sync
        if (GlobalInventoryManager.I != null)
        {
            GlobalInventoryManager.I.onChanged += RefreshAll;
        }
        
        // Subscribe to individual manager changes for more granular updates
        if (EngineInventoryManager.I != null)
        {
            EngineInventoryManager.I.onChanged += RefreshRig;
        }
        
        if (RigGearInventoryManager.I != null)
        {
            RigGearInventoryManager.I.onChanged += RefreshRig;
        }
    }

    void OnDisable()
    {
        // Unsubscribe from global inventory changes
        if (GlobalInventoryManager.I != null)
        {
            GlobalInventoryManager.I.onChanged -= RefreshAll;
        }
        
        // Unsubscribe from individual manager changes
        if (EngineInventoryManager.I != null)
        {
            EngineInventoryManager.I.onChanged -= RefreshRig;
        }
        
        if (RigGearInventoryManager.I != null)
        {
            RigGearInventoryManager.I.onChanged -= RefreshRig;
        }
    }

    // Public helpers if you want to force redraw while panel is open
    public void RefreshAll() { HydrateBoat(); HydrateRig(); }
    public void RefreshRig() { HydrateRig(); }

    // ----------------- BOAT -----------------
    void HydrateBoat()
    {
        if (!boatUI || !boatGrid || InventoryManager.I == null) return;

        boatGrid.SetSize(boatGrid.cols, boatGrid.rows);

        // Make overlays ACTIVE (managed by InventoryUI) instead of raw images
        boatUI.ClearAllOverlaysAndCaches();
        boatGrid.ClearAllOccupancy();

        if (rebuildCells && boatUI.cellsRoot && boatUI.cellsRoot.childCount == 0)
            boatUI.BuildGrid();

        foreach (var it in InventoryManager.I.items)
        {
            if (it == null || it.data == null) continue;

            int ox, oy, w, h;
            bool[,] baseShape;

            if (it.cells != null && it.cells.Count > 0)
            {
                GetBoundsFromFootprint(it.cells, out ox, out oy, out w, out h);
                baseShape = ShapeFromFootprint(it.cells, ox, oy, w, h);

                // Keep SAME id & footprint in this UI grid
                boatGrid.AdoptByCells(it.gridId, it.cells);

                // Draw managed overlay so moves/throws update immediately
                boatUI.AddOverlayForExisting(it.gridId, baseShape, it.rotSteps, ox, oy, it.data.fishSprite);
            }
            else
            {
                // Legacy 1x1 fallback
                ox = Mathf.Max(0, it.anchor.x);
                oy = Mathf.Max(0, it.anchor.y);
                w = Mathf.Max(1, it.size.x); h = Mathf.Max(1, it.size.y);
                baseShape = FullRect(w, h);

                int id = boatGrid.Place(baseShape, ox, oy);
                if (id >= 0)
                    boatUI.AddOverlayForExisting(id, baseShape, 0, ox, oy, it.data.fishSprite);
            }
        }
    }

    // ----------------- RIG (engines + gear) -----------------
    void HydrateRig()
    {
        if (!rigUI || !rigGrid) return;

        rigGrid.SetSize(rigGrid.cols, rigGrid.rows);
        rigUI.ClearAllOverlaysAndCaches();

        if (rebuildCells && rigUI.cellsRoot && rigUI.cellsRoot.childCount == 0)
            rigUI.BuildGrid();

        // NEW: reset occupancy so we can ADOPT exact ids/footprints
        rigGrid.ClearAllOccupancy();

        // ---- Engines ----
        if (EngineInventoryManager.I != null)
        {
            foreach (var it in EngineInventoryManager.I.All)
            {
                if (it == null || it.data == null) continue;

                int ox, oy, w, h;
                bool[,] baseShape;

                if (it.cells != null && it.cells.Count > 0)
                {
                    GetBoundsFromFootprint(it.cells, out ox, out oy, out w, out h);
                    baseShape = ShapeFromFootprint(it.cells, ox, oy, w, h);

                    // KEY FIX: keep the SAME gridId in the UI
                    rigGrid.AdoptByCells(it.gridId, it.cells);
                }
                else
                {
                    // fallback for legacy items w/o saved cells
                    ox = 0; oy = 0;
                    w = Mathf.Max(1, it.data.shapeW);
                    h = Mathf.Max(1, it.data.shapeH);
                    baseShape = FullRect(w, h);
                    int id = rigGrid.Place(baseShape, ox, oy);
                    it.gridId = (id >= 0 ? id : it.gridId);
                }

                // Use managed overlays so first actions update correctly
                rigUI.AddOverlayForExisting(it.gridId, baseShape, it.rotSteps, ox, oy, it.data.icon);
            }
        }

        // ---- Gear ----
        if (RigGearInventoryManager.I != null)
        {
            foreach (var it in RigGearInventoryManager.I.All)
            {
                if (it == null || it.data == null) continue;

                int ox, oy, w, h;
                bool[,] baseShape;

                if (it.cells != null && it.cells.Count > 0)
                {
                    GetBoundsFromFootprint(it.cells, out ox, out oy, out w, out h);
                    baseShape = ShapeFromFootprint(it.cells, ox, oy, w, h);

                    // KEY FIX: keep the SAME gridId in the UI
                    rigGrid.AdoptByCells(it.gridId, it.cells);
                }
                else
                {
                    ox = 0; oy = 0;
                    w = Mathf.Max(1, it.data.shapeW);
                    h = Mathf.Max(1, it.data.shapeH);
                    baseShape = FullRect(w, h);
                    int id = rigGrid.Place(baseShape, ox, oy);
                    it.gridId = (id >= 0 ? id : it.gridId);
                }

                rigUI.AddOverlayForExisting(it.gridId, baseShape, it.rotSteps, ox, oy, it.data.icon);
            }
        }
    }


    // ----------------- helpers -----------------
    static void GetBoundsFromFootprint(List<Vector2Int> cells, out int ox, out int oy, out int w, out int h)
    {
        int minx = int.MaxValue, miny = int.MaxValue, maxx = int.MinValue, maxy = int.MinValue;
        foreach (var c in cells)
        {
            if (c.x < minx) minx = c.x; if (c.y < miny) miny = c.y;
            if (c.x > maxx) maxx = c.x; if (c.y > maxy) maxy = c.y;
        }
        ox = minx; oy = miny;
        w = maxx - minx + 1; h = maxy - miny + 1;
    }

    static bool[,] ShapeFromFootprint(List<Vector2Int> cells, int ox, int oy, int w, int h)
    {
        var s = new bool[w, h];
        foreach (var c in cells) s[c.x - ox, c.y - oy] = true;
        return s;
    }

    static bool[,] FullRect(int w, int h)
    {
        var s = new bool[w, h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) s[x, y] = true;
        return s;
    }

    static void ClearChildren(RectTransform t)
    {
        if (!t) return;
        for (int i = t.childCount - 1; i >= 0; i--)
            Object.Destroy(t.GetChild(i).gameObject);
    }

    // Removed raw MakeOverlay; use InventoryUI.AddOverlayForExisting for active behavior
}
