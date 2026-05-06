using UnityEngine;
using UnityEngine.UI;

public class SellButtonVisibility : MonoBehaviour
{
    [Header("Refs")]
    public InventoryUI inventoryUI;          // the Boat InventoryUI on this prefab
    public GameObject sellButtonRoot;        // the GO you want to show/hide (can be the Button itself)
    public ShopSeller seller;                // same ShopSeller on this prefab (optional but recommended)

    [Header("Behavior")]
    public bool onlyShowWhenAllowed = true;  // if ON, hide when selected item can’t be sold here

    int lastSelected = -999;

    void OnEnable() { Refresh(true); }
    void Update() { Refresh(false); }

    void Refresh(bool force)
    {
        if (!inventoryUI || !sellButtonRoot) return;

        int sel = GetSelectedId();
        if (!force && sel == lastSelected) return;
        lastSelected = sel;

        bool visible = (sel >= 0);

        if (visible && onlyShowWhenAllowed && seller != null)
        {
            var it = InventoryManager.I?.FindByGridId(sel);
            if (it == null || it.data == null) visible = false;
            else
            {
                var eval = ShopSellService.Evaluate(it.data, it.juvenile, seller.shopType, seller.trashDatabase);
                visible = eval.allowed; // hide if this shop won’t buy it
            }
        }

        sellButtonRoot.SetActive(visible);
    }

    int GetSelectedId()
    {
        // Prefer the public accessor if you added it: public int SelectedId => selectedId;
        var p = typeof(InventoryUI).GetProperty("SelectedId",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
        if (p != null) return (int)p.GetValue(inventoryUI);

        // fallback to private field
        var f = typeof(InventoryUI).GetField("selectedId",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        return (f != null) ? (int)f.GetValue(inventoryUI) : -1;
    }
}
