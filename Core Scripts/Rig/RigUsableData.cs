using UnityEngine;

public enum RigGearKind
{
    SmallBubo, Bungsod,
    CyanideBottle, Dynamite,
    LambatLegal, LambatIllegal,
    TrashCollectorV1, TrashCollectorV2,
    OilCollectorV1, OilCollectorV2
}

public enum UseContext { PlaceAnywhere, FishingSpotInstant, OilSpotOnly }

[CreateAssetMenu(menuName = "Lusong/Rig Usable Data", fileName = "RigUsableData")]
public class RigUsableData : ScriptableObject
{
    [Header("Identity")]
    public string idKey = "SmallBubo";
    public string displayName = "Small Bubo";
    public RigGearKind kind;

    [Header("Visual / Placement")]
    public Sprite icon;
    public bool allowRotate = true;

    [Tooltip("Base footprint in cells. Example 2x2 -> \"11/11\", 4x2 -> \"1111/1111\"")]
    [Min(1)] public int shapeW = 1;
    [Min(1)] public int shapeH = 1;
    [TextArea] public string shapeRows = "1";   // rows separated by '/'

    public bool[,] GetBaseShape()
    {
        var s = new bool[shapeW, shapeH];
        var rows = shapeRows.Split('/');
        for (int y = 0; y < shapeH && y < rows.Length; y++)
        {
            var r = rows[y].Trim();
            for (int x = 0; x < shapeW && x < r.Length; x++)
                s[x, y] = r[x] != '0' && r[x] != '.';
        }
        return s;
    }

    [Header("Economy")]
    public int price = 100; // buy price in coins

    [Header("Durability / Uses")]
    [Tooltip("Total uses/harvests before it breaks. 0 means infinite/permanent.")]
    public int maxUses = 0;

    [Header("Behavior")]
    public UseContext useContext = UseContext.PlaceAnywhere;

    // Fishing spot effects (nets, cyanide, dynamite)
    [Range(0, 100)] public int catchPercent = 0;     // Dynamite=80, Cyanide=100
    public bool catchAllFish = false;               // Cyanide/Dynamite true
    public bool includeMutants = true;
    public bool includeAdults = true;
    public bool includeJuveniles = false;           // Legal lambat = false, Illegal = true
    public bool includeTrash = false;               // Legal lambat = true

    // Passive traps/collectors (bubo, bungsod, trash/oil)
    [Min(0)] public int capacity = 0;               // bubo/bungsod slots OR trash slots
    [Min(0)] public int litersPerHaul = 0;          // oil collectors

    [Header("Side-effects")]
    public int karmaDeltaPerUse = 0;                // + bad, - good
    public int pollutionDeltaPerHarvest = 0;        // negative reduces pollution

    // Convenience presets
    public static string RectMask(int w, int h)
    {
        var row = new string('1', w);
        string mask = row;
        for (int i = 1; i < h; i++) mask += "/" + row;
        return mask;
    }
}
