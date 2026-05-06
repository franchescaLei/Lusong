using UnityEngine;

[CreateAssetMenu(fileName = "FishData", menuName = "Fishing/Fish Data", order = 1)]
public class FishData : ScriptableObject
{
    [Header("Basic Info")]
    [Tooltip("Stable identifier for save/load. Set a unique value per fish.")]
    public string idKey;
    public string fishName;
    public Sprite fishSprite;

    [Header("Catch Settings")]
    public bool availableDay = true;
    public bool availableNight = true;

    [Range(0.01f, 1f)]
    public float rarity = 1f;   // 1 = common, lower = rarer

    [Header("Economy")]
    public int baseSellPrice = 10;     // for normal fish
    public int mutantSellPrice = 30;   // for mutant fish

    [Header("Description")]
    [TextArea] public string shortDescription;
    [Tooltip("Which island or location this fish is found in")]
    public string location;

    [Header("Variants")]
    public bool isMutant = false;
    public FishData mutantVariant;

    [Header("Special Flags")]
    public bool isEndangered = false;

    // --- Add under your existing fields ---
    [Header("Inventory Packing (DREDGE-style)")]
    [Tooltip("Each string is a row; use '1' for occupied, '0' for empty. Bottom row first.")]
    public string[] packingShapeRows = new[] { "1" };  // default 1x1
    [Tooltip("Allow 90° step rotation in the grid UI.")]
    public bool allowRotate = true;

    // --- Add at the bottom of the class (helpers) ---
    public bool[,] GetBaseShape()
    {
        // Expect bottom row first (e.g., { "11", "01" } makes an L)
        if (packingShapeRows == null || packingShapeRows.Length == 0)
            packingShapeRows = new[] { "1" };

        int rows = packingShapeRows.Length;
        int cols = 0;
        foreach (var r in packingShapeRows)
            if (r != null) cols = Mathf.Max(cols, r.Length);

        var shape = new bool[cols, rows];
        for (int y = 0; y < rows; y++)
        {
            var row = packingShapeRows[y] ?? "";
            for (int x = 0; x < row.Length; x++)
                shape[x, y] = row[x] == '1';
        }
        return shape;
    }

    public static bool[,] Rotate90(bool[,] src)
    {
        int w = src.GetLength(0);
        int h = src.GetLength(1);
        var dst = new bool[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                dst[y, w - 1 - x] = src[x, y];
        return dst;
    }

}
