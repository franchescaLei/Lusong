using UnityEngine;

[CreateAssetMenu(menuName = "Lusong/Engine Data", fileName = "EngineData")]
public class EngineData : ScriptableObject
{
    // ─────────────────────────────────────────────────────────────────────────────
    // Identity
    // ─────────────────────────────────────────────────────────────────────────────
    [Header("Identity")]
    public string idKey = "Engine_Default";
    public string displayName = "Default Engine";

    [Header("Icon")]
    public Sprite icon;

    // ─────────────────────────────────────────────────────────────────────────────
    // Legacy placement shims (kept to avoid breaking existing systems)
    // Engines are now always 1×1 and cannot rotate.
    // We keep the fields hidden + clamped so old UI/rig code still runs safely.
    // ─────────────────────────────────────────────────────────────────────────────
    [HideInInspector] public bool allowRotate = false;

    [HideInInspector, Min(1)] public int shapeW = 1;
    [HideInInspector, Min(1)] public int shapeH = 1;
    [HideInInspector, Tooltip("Rows separated by '/'. Always \"1\" for 1x1.")]
    public string shapeRows = "1";

    /// <summary>Legacy API: returns a fixed 1x1 shape = true.</summary>
    public bool[,] GetBaseShape()
    {
        // Always one cell occupied.
        return OneCellShapeCopy();
    }

    // A cached canonical 1x1 TRUE map (private to avoid external mutation).
    static readonly bool[,] OneCell = new bool[1, 1] { { true } };
    static bool[,] OneCellShapeCopy()
    {
        // Return a new array so callers can’t accidentally mutate the cached one.
        var s = new bool[1, 1];
        s[0, 0] = true;
        return s;
    }

    // Safety: if someone modifies the asset via inspector/scripts, clamp back.
    void OnValidate()
    {
        allowRotate = false;
        shapeW = 1;
        shapeH = 1;
        shapeRows = "1";
    }

    // ─────────────────────────────────────────────────────────────────────────────
    // Gameplay
    // ─────────────────────────────────────────────────────────────────────────────
    [Header("Gameplay")]
    [Tooltip("Engines are permanent hardware—no uses to consume.")]
    public bool permaRigged = true;

    [Tooltip("Multiply base boat speed (1.10 = +10%, 1.40 = +40%).")]
    public float speedMultiplier = 1.00f;

    [Header("Durability")]
    [Tooltip("Maximum distance the engine can travel before breaking. Set to 0 for infinite durability.")]
    public float maxDistance = 1000f;

    // ─────────────────────────────────────────────────────────────────────────────
    // Externalities (optional)
    // ─────────────────────────────────────────────────────────────────────────────
    [Header("Externalities (optional)")]
    [Tooltip("0–1 or any scale your game uses (purely informational unless you use it).")]
    public float noiseLevel = 0f;

    [Tooltip("If you simulate environmental harm over time. 0 if unused.")]
    public int pollutionPerHour = 0;

    // ─────────────────────────────────────────────────────────────────────────────
    // Economy
    // ─────────────────────────────────────────────────────────────────────────────
    [Header("Economy")]
    public int price = 0; // shop buy price
}
