using System.Collections.Generic;
using UnityEngine;

public class InventoryGrid : MonoBehaviour
{
    [Min(1)] public int cols = 6;
    [Min(1)] public int rows = 4;

    int[,] owner; // -1 empty, otherwise gridId
    int nextId = 0;

    readonly Dictionary<int, List<Vector2Int>> idToCells = new();

    void Awake() => EnsureBuffers();

    public void SetSize(int c, int r) { cols = Mathf.Max(1, c); rows = Mathf.Max(1, r); EnsureBuffers(); }

    void EnsureBuffers()
    {
		// Only rebuild buffers if dimensions changed or not initialized
		if (owner != null && owner.GetLength(0) == cols && owner.GetLength(1) == rows)
			return;

		owner = new int[cols, rows];
		for (int y = 0; y < rows; y++) for (int x = 0; x < cols; x++) owner[x, y] = -1;
		idToCells.Clear();
		nextId = 0;
    }

    public bool InBounds(int x, int y) => x >= 0 && x < cols && y >= 0 && y < rows;

    public int GetIdAt(int x, int y) => InBounds(x, y) ? owner[x, y] : -1;

    public bool CanPlace(bool[,] shape, int ox, int oy)
    {
        if (shape == null) return false;
        int w = shape.GetLength(0), h = shape.GetLength(1);
        for (int sy = 0; sy < h; sy++)
            for (int sx = 0; sx < w; sx++)
            {
                if (!shape[sx, sy]) continue;
                int gx = ox + sx, gy = oy + sy;
                if (!InBounds(gx, gy)) return false;
                if (owner[gx, gy] != -1) return false;
            }
        return true;
    }

    public int Place(bool[,] shape, int ox, int oy)
    {
        if (!CanPlace(shape, ox, oy)) return -1;
        int id = nextId++;
        var list = new List<Vector2Int>();
        int w = shape.GetLength(0), h = shape.GetLength(1);
        for (int sy = 0; sy < h; sy++)
            for (int sx = 0; sx < w; sx++)
            {
                if (!shape[sx, sy]) continue;
                int gx = ox + sx, gy = oy + sy;
                owner[gx, gy] = id;
                list.Add(new Vector2Int(gx, gy));
            }
        idToCells[id] = list;
        return id;
    }

    public bool RemoveAt(int x, int y, out int removedId)
    {
        removedId = GetIdAt(x, y);
        if (removedId < 0) return false;
        return RemoveId(removedId);
    }

    public bool RemoveId(int id)
    {
        if (!idToCells.TryGetValue(id, out var cells)) return false;
        foreach (var c in cells) if (InBounds(c.x, c.y)) owner[c.x, c.y] = -1;
        idToCells.Remove(id);
        return true;
    }
    // INVENTORYGRID.cs � add anywhere inside the class
    // InventoryGrid.cs � ADD
    public bool CanPlaceForId(bool[,] shape, int ox, int oy, int ignoreId)
    {
        if (shape == null) return false;
        int w = shape.GetLength(0), h = shape.GetLength(1);
        for (int sy = 0; sy < h; sy++)
            for (int sx = 0; sx < w; sx++)
            {
                if (!shape[sx, sy]) continue;
                int gx = ox + sx, gy = oy + sy;
                if (!InBounds(gx, gy)) return false;
                int occ = owner[gx, gy];
                if (occ != -1 && occ != ignoreId) return false;
            }
        return true;
    }

    public bool MoveId(int id, bool[,] shape, int ox, int oy)
    {
        if (id < 0 || shape == null) return false;
        if (!CanPlaceForId(shape, ox, oy, id)) return false;

        if (idToCells.TryGetValue(id, out var oldCells))
            foreach (var c in oldCells)
                if (InBounds(c.x, c.y) && owner[c.x, c.y] == id)
                    owner[c.x, c.y] = -1;

        var list = new List<Vector2Int>();
        int w = shape.GetLength(0), h = shape.GetLength(1);
        for (int sy = 0; sy < h; sy++)
            for (int sx = 0; sx < w; sx++)
            {
                if (!shape[sx, sy]) continue;
                int gx = ox + sx, gy = oy + sy;
                owner[gx, gy] = id;
                list.Add(new Vector2Int(gx, gy));
            }
        idToCells[id] = list;
        return true;
    }

    public bool TryGetOrigin(int id, out int ox, out int oy)
    {
        ox = oy = 0;
        if (!idToCells.TryGetValue(id, out var fp) || fp.Count == 0) return false;
        int minx = int.MaxValue, miny = int.MaxValue;
        foreach (var c in fp) { if (c.x < minx) minx = c.x; if (c.y < miny) miny = c.y; }
        ox = minx; oy = miny;
        return true;
    }
    // Put inside InventoryGrid.cs
    // Clears only the grid occupancy & footprints (no UI)
    public void ClearAllOccupancy()
    {
        EnsureBuffers();
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
                owner[x, y] = -1;
        idToCells.Clear();
        // keep nextId as-is so new Place() won't clash with adopted ids
    }

    // Adopt an existing item by its exact occupied cells (keeps the SAME id)
    public bool AdoptByCells(int id, List<Vector2Int> cells)
    {
        if (id < 0 || cells == null || cells.Count == 0) return false;

        // validate
        foreach (var c in cells)
        {
            if (!InBounds(c.x, c.y)) return false;
            int occ = owner[c.x, c.y];
            if (occ != -1 && occ != id) return false;
        }

        // clear previous footprint for this id (if any)
        if (idToCells.TryGetValue(id, out var old))
            foreach (var p in old)
                if (InBounds(p.x, p.y) && owner[p.x, p.y] == id)
                    owner[p.x, p.y] = -1;

        // stamp new cells
        foreach (var p in cells) owner[p.x, p.y] = id;
        idToCells[id] = new List<Vector2Int>(cells);

        // ensure future new ids don't collide
        if (id >= nextId) nextId = id + 1;

        return true;
    }
    public bool TryGetFootprint(int id, out List<Vector2Int> footprint)
        => idToCells.TryGetValue(id, out footprint);
}
