using System.Collections.Generic;
using UnityEngine;

public class ShopBuyer : MonoBehaviour
{
    [Header("Rig UI in THIS shop prefab (no RigGearBridge needed here)")]
    public InventoryUI rigUI;                 // drag the shop's Rig InventoryUI
    public InventoryGrid rigGrid;             // drag the shop's Rig InventoryGrid

    [Header("Backends")]
    public GlobalInventoryManager global;     // optional; if null we'll use RigGearInventoryManager.I directly
    public RigGearInventoryManager gearManagerOverride; // optional explicit link

    [Header("UI feedback")]
    public NGOShopInventoryHydrator hydrator; // redraw this panel after success
    public ShopOneLinerUI oneLinerUI;         // optional one-liner box

    // internal
    RigUsableData pendingGear;
    EngineData pendingEngine;                 // NEW
    int pendingPrice;
    bool subscribed;

    PlayerCoinsManager Coins => PlayerCoinsManager.Instance;
    RigGearInventoryManager GearMgr =>
        gearManagerOverride ? gearManagerOverride :
        (global && global.gearManager ? global.gearManager : RigGearInventoryManager.I);

    void OnDisable()
    {
        Unsub();
        pendingGear = null;
        pendingEngine = null;                 // NEW
        pendingPrice = 0;
    }

    // ---------- GEar ----------
    public void BuyGear(RigUsableData data)
    {
        if (!data || !rigUI || !rigGrid)
        {
            Debug.LogWarning("[ShopBuyer] Missing data or rig references.");
            return;
        }

        int coins = Coins ? Coins.Coins : 0;
        if (coins < data.price) { oneLinerUI?.ShowKey("Buy_NotEnough"); return; }

        EnsureGridReady();
        SafeClearRigSelection();

        // Arm this purchase (clear any previous pending type)
        pendingEngine = null;
        pendingGear = data;
        pendingPrice = data.price;
        SubOnce();

        // show ghost
        rigUI.SelectShape(data.icon, data.GetBaseShape(), data.allowRotate);
    }

    // ---------- ENgine (NEW) ----------
    public void BuyEngine(EngineData data)
    {
        if (!data || !rigUI || !rigGrid)
        {
            Debug.LogWarning("[ShopBuyer] Missing engine data or rig references.");
            return;
        }

        int coins = Coins ? Coins.Coins : 0;
        if (coins < data.price) { oneLinerUI?.ShowKey("Buy_NotEnough"); return; }

        EnsureGridReady();
        SafeClearRigSelection();

        // Arm this purchase (clear any previous pending type)
        pendingGear = null;
        pendingEngine = data;
        pendingPrice = data.price;
        SubOnce();

        // show ghost using engine's icon/shape/rotate rules
        rigUI.SelectShape(data.icon, data.GetBaseShape(), data.allowRotate);
    }

    // ---------- internals ----------
    void EnsureGridReady()
    {
        rigGrid.SetSize(rigGrid.cols, rigGrid.rows);
        if (rigUI.cellsRoot && rigUI.cellsRoot.childCount == 0)
            rigUI.BuildGrid(); // creates clickable cells
    }

    void SafeClearRigSelection()
    {
        rigUI.ClearSelectionForPlacement();  // clear any previous ghost
        rigUI.ClearSelection();              // clear any selected existing item
    }

    void OnUIPlaced(int gridId, int rotSteps, bool[,] baseShape, Sprite icon)
    {
        // Compute footprint
        if (!rigGrid.TryGetFootprint(gridId, out var fp)) fp = new List<Vector2Int>();

        bool placedAnything = false;

        // 1) engine - use GlobalInventoryManager like boat inventory
        if (pendingEngine != null)
        {
            var global = GlobalInventoryManager.I;
            if (global != null)
            {
                global.RegisterEngineFromGrid(pendingEngine, gridId, fp, rotSteps);
                placedAnything = true;
            }
            else
            {
                var em = EngineInventoryManager.I; // fallback
                if (em != null)
                {
                    em.RegisterFromGrid(pendingEngine, gridId, fp, rotSteps);
                    placedAnything = true;
                }
                else Debug.LogWarning("[ShopBuyer] No GlobalInventoryManager or EngineInventoryManager available.");
            }
        }

        // 2) gear - use GlobalInventoryManager like boat inventory
        if (!placedAnything && pendingGear != null)
        {
            var global = GlobalInventoryManager.I;
            if (global != null)
            {
                global.RegisterGearFromGrid(pendingGear, gridId, fp, rotSteps);
                placedAnything = true;
            }
            else
            {
                var gm = GearMgr; // fallback
                if (gm != null)
                {
                    gm.RegisterFromGrid(pendingGear, gridId, fp, rotSteps);
                    placedAnything = true;
                }
                else Debug.LogWarning("[ShopBuyer] No GlobalInventoryManager or RigGearInventoryManager available.");
            }
        }

        if (!placedAnything) return;

        // Play rig placement sound effect
        if (SoundEffectsManager.Instance)
            SoundEffectsManager.Instance.PlaySoundEffect("PlaceOnRig");

        // Charge coins AFTER success
        if (Coins)
        {
            Coins.AddCoins(-pendingPrice);
            Coins.RefreshUI();
        }

        oneLinerUI?.ShowKey("Buy_Success");
        hydrator?.RefreshRig(); // show it immediately on this panel

        // Clean up
        pendingGear = null;
        pendingEngine = null;
        pendingPrice = 0;
        rigUI.ClearSelection(); // remove Throw/outline for safety
        Unsub();

        // Optional: InventoryChangeHub.Raise();
    }

    void SubOnce()
    {
        if (subscribed) return;
        rigUI.OnPlaced += OnUIPlaced;   // only placement
        subscribed = true;
    }

    void Unsub()
    {
        if (!subscribed) return;
        if (rigUI) rigUI.OnPlaced -= OnUIPlaced;
        subscribed = false;
    }
}
