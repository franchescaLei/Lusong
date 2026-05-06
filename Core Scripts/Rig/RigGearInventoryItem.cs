using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class RigGearInventoryItem
{
    public RigUsableData data;
    public int usesRemaining;      // -1 for infinite
    public int rotSteps;
    public int gridId = -1;
    public List<Vector2Int> cells = new List<Vector2Int>();
}
