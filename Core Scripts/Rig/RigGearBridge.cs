using System.Collections.Generic;
using UnityEngine;

/// Attach to the Rig panel (same object that has InventoryUI + InventoryGrid).
/// Coexists with RigInventoryBridge (engines).
public class RigGearBridge : MonoBehaviour
{
    [Header("Panel Refs")]
    public InventoryUI ui;
    public InventoryGrid grid;

    [Header("Backends")]
    public RigGearInventoryManager manager;   // global backend instance (auto-grab if null)
    public GlobalInventoryManager global;     // optional (if you prefer routing via Global)

    RigUsableData pendingGear;
    bool _hydrating = false;

    void Awake()
    {
        if (!ui) ui = GetComponent<InventoryUI>();
        if (!grid) grid = GetComponent<InventoryGrid>();
        if (!manager) manager = RigGearInventoryManager.I;

        if (ui)
        {
            ui.OnPlaced += HandlePlaced;
            ui.OnRemoved += HandleRemoved;
            ui.OnRotated += HandleRotatedOrMoved;
            ui.OnShowInfoRequested += HandleShowInfo; // NEW
        }
    }

    void OnEnable()
    {
        RebuildFromGlobal();
        if (global && global.gearManager) global.onChanged += RebuildFromGlobal;
        if (manager) manager.onChanged += RebuildFromGlobal;
    }
    void OnDisable()
    {
        if (global && global.gearManager) global.onChanged -= RebuildFromGlobal;
        if (manager) manager.onChanged -= RebuildFromGlobal;
    }
    void OnDestroy()
    {
        if (ui)
        {
            ui.OnPlaced -= HandlePlaced;
            ui.OnRemoved -= HandleRemoved;
            ui.OnRotated -= HandleRotatedOrMoved;
            ui.OnShowInfoRequested -= HandleShowInfo; // NEW
        }
    }

    // --- ensure the grid is clickable BEFORE arming placement ---
    void EnsureGridReady()
    {
        if (!ui || !grid) return;
        grid.SetSize(grid.cols, grid.rows);
        if (ui.cellsRoot && ui.cellsRoot.childCount == 0) ui.BuildGrid();
    }

    // -------------------- Public API --------------------
    public void BeginAddGear(RigUsableData gear)
    {
        if (!gear || ui == null || grid == null) return;

        EnsureGridReady();              // fixes �first buy can�t place�
        ui.ResetInteractionState();     // guarantees this becomes "place new", not move

        pendingGear = gear;
        ui.SelectShape(gear.icon, gear.GetBaseShape(), gear.allowRotate);
    }

    public void RebuildFromGlobal()
    {
        if (!ui || !grid) return;

        var src = (global && global.gearManager) ? global.gearManager.All : (manager ? manager.All : null);
        if (src == null) return;

        _hydrating = true;

        ui.ClearAllOverlaysAndCaches();
        grid.ClearAllOccupancy();

        foreach (var it in src)
        {
            if (it == null || it.gridId < 0 || it.cells == null || it.cells.Count == 0) continue;

            int minx = int.MaxValue, miny = int.MaxValue, maxx = int.MinValue, maxy = int.MinValue;
            foreach (var c in it.cells) { if (c.x < minx) minx = c.x; if (c.y < miny) miny = c.y; if (c.x > maxx) maxx = c.x; if (c.y > maxy) maxy = c.y; }
            int w = maxx - minx + 1, h = maxy - miny + 1;

            var baseShape = new bool[w, h];
            foreach (var c in it.cells) baseShape[c.x - minx, c.y - miny] = true;

            grid.AdoptByCells(it.gridId, it.cells);
            ui.AddOverlayForExisting(it.gridId, baseShape, it.rotSteps, minx, miny, it.data ? it.data.icon : null);
        }

        _hydrating = false;
    }

    // -------------------- UI event handlers --------------------
    void HandlePlaced(int gridId, int rotSteps, bool[,] baseShape, Sprite icon)
    {
        if (_hydrating) return;

        // Only treat as NEW placement if we are in a purchase flow
        if (pendingGear == null) return;

        if (!grid || !grid.TryGetFootprint(gridId, out var fp)) fp = new List<Vector2Int>();

        // Persist to backend
        if (global && global.gearManager)
            global.RegisterGearFromGrid(pendingGear, gridId, fp, rotSteps);
        else if (manager)
            manager.RegisterFromGrid(pendingGear, gridId, fp, rotSteps);

        pendingGear = null;          // this purchase is done
        ui.ClearSelection();         // clear Throw/highlight state (placement ghost already cleared by UI)
    }

    void HandleRotatedOrMoved(int gridId, int rotSteps, bool[,] baseShape)
    {
        if (_hydrating) return;
        if (!grid) return;
        if (!grid.TryGetFootprint(gridId, out var fp)) return;

        // Moves/rotates update existing only (no new registrations)
        if (global && global.gearManager)
        {
            var existing = global.FindGearByGridId(gridId);
            if (existing != null)
            {
                existing.rotSteps = rotSteps;
                existing.cells = new List<Vector2Int>(fp);
                global.onChanged?.Invoke();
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
            }
        }
    }

    void HandleRemoved(int gridId)
    {
        if (_hydrating) return;

        if (global && global.gearManager) global.RemoveGearByGridId(gridId);
        else if (manager) manager.RemoveByGridId(gridId);
    }

    // NEW: Show gear info popup with uses left
    void HandleShowInfo(int gridId)
    {
        if (!manager) manager = RigGearInventoryManager.I;
        if (!manager) return;
        var it = manager.FindByGridId(gridId);
        if (it == null || it.data == null) return;

        var canvas = GetComponentInParent<Canvas>(); if (!canvas) return;

        // Build lightweight panel at runtime
        var panel = new GameObject("GearInfoPanel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var rt = panel.GetComponent<RectTransform>();
        rt.SetParent(canvas.transform, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(460, 320);
        rt.anchoredPosition = Vector2.zero;
        var bg = panel.GetComponent<UnityEngine.UI.Image>();
        bg.color = new Color(0f, 0f, 0f, 0.8f);

        TMPro.TMP_Text AddText(string name, Vector2 anchored, Vector2 size, int fontSize, TMPro.TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TMPro.TMP_Text));
            var tr = go.GetComponent<RectTransform>();
            tr.SetParent(rt, false);
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
            tr.sizeDelta = size; tr.anchoredPosition = anchored;
            var txt = go.GetComponent<TMPro.TMP_Text>();
            txt.fontSize = fontSize; txt.alignment = align; return txt;
        }

        var title = AddText("Title", new Vector2(0, 120), new Vector2(420, 40), 28, TMPro.TextAlignmentOptions.Center);
        title.text = it.data.displayName;

        string usesText = it.usesRemaining < 0 ? "∞" : it.usesRemaining.ToString();
        var body = AddText("Body", new Vector2(0, 20), new Vector2(420, 180), 22, TMPro.TextAlignmentOptions.TopLeft);
        body.text = $"Kind: {it.data.kind}\nUses Left: {usesText}\nContext: {it.data.useContext}\nCatch%: {it.data.catchPercent}\nJuveniles: {it.data.includeJuveniles}\nAdults: {it.data.includeAdults}";

        var btnGo = new GameObject("Close", typeof(RectTransform), typeof(UnityEngine.UI.Button), typeof(UnityEngine.UI.Image));
        var br = btnGo.GetComponent<RectTransform>();
        br.SetParent(rt, false);
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.0f);
        br.sizeDelta = new Vector2(120, 44); br.anchoredPosition = new Vector2(0, 26);
        var bimg = btnGo.GetComponent<UnityEngine.UI.Image>(); bimg.color = new Color(1f, 1f, 1f, 0.15f);
        var lbl = new GameObject("Label", typeof(RectTransform), typeof(TMPro.TMP_Text));
        var lrt = lbl.GetComponent<RectTransform>(); lrt.SetParent(br, false); lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
        lrt.sizeDelta = new Vector2(100, 30);
        var ltxt = lbl.GetComponent<TMPro.TMP_Text>(); ltxt.text = "Close"; ltxt.fontSize = 22; ltxt.alignment = TMPro.TextAlignmentOptions.Center;
        var btn = btnGo.GetComponent<UnityEngine.UI.Button>();
        btn.onClick.AddListener(() => Destroy(panel));
    }
}
