// EngineInventoryItem.cs
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class EngineInventoryItem
{
    public EngineData data;

    // Expected by hydrators
    public List<Vector2Int> cells = new();  // footprint (1 cell)
    public Vector2Int anchor;               // fallback top-left
    public Vector2Int size = new(1, 1);     // fallback size

    public int gridId;                      // anchor cell id
    public int rotSteps;                    // kept for parity

    // Durability tracking
    [Tooltip("Distance traveled by this engine. Engine breaks when this reaches maxDistance.")]
    public float distanceTraveled = 0f;

    /// <summary>Check if engine is broken (durability exhausted)</summary>
    public bool IsBroken()
    {
        if (data == null) return false;
        // If maxDistance is 0 or negative, engine has infinite durability
        if (data.maxDistance <= 0f) return false;
        return distanceTraveled >= data.maxDistance;
    }
}

