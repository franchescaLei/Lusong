using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class InventoryItem
{
    // What was caught
    public FishData data;
    public bool juvenile;

    // DREDGE-style placement info
    public int rotSteps;                  // 0..3 quarter turns at placement time
    public int gridId = -1;               // id from InventoryGrid.Place(...)
    public List<Vector2Int> cells = new List<Vector2Int>(); // occupied grid coords

    // Legacy (keep for compatibility with your older code)
    public Vector2Int size = new Vector2Int(1, 1);
    [HideInInspector] public Vector2Int anchor;
}
