using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oil node that mirrors TrashSpot's stock model:
/// - Stock = opportunities to collect oil (more when pollution is high)
/// - TryCollect() consumes 1 and returns a random oil FishData
/// - Optional "Leave Collector" path auto-clears after 5 in-game hours
/// - Deactivates after player exits once depleted (same linger pattern)
/// </summary>
public class OilSpot : MonoBehaviour
{
    [Header("Assigned at Runtime")]
    public Island assignedIsland;

    [Header("Oil Pool (optional override)")]
    [Tooltip("If empty, uses GameManager.Instance.possibleOil")]
    public FishData[] possibleOilOverride;

    // --- Stock (same semantics as TrashSpot) ---
    private int oilOpportunities;      // remaining
    private int initialOpportunities;    // cached for percentage labels

    // --- Depletion visuals/flow ---
    [Header("Depletion Handling (optional visuals)")]
    [SerializeField] private GameObject visualToHideOnDeplete;
    private bool pendingDisableAfterExit = false;

    // --- Collector support ---
    [Header("Collector Support")]
    [Tooltip("If the player has ANY of these assets in RigGearInventoryManager, show 'Leave Collector'.")]
    public RigUsableData[] collectorItems;

    [Tooltip("Optional buoy/net visual spawned when leaving a collector.")]
    public GameObject collectorPrefab;
    public float collectorSpawnYOffset = 0f;

    // Optional timer state (if you later show 'time deployed' in UI)
    private bool collectorActive = false;

    // --- Public mirrors (like TrashSpot) ---
    public int RemainingOpportunities => oilOpportunities;
    public int InitialOpportunities => initialOpportunities;
    public bool IsDepleted => oilOpportunities <= 0;

    void Start()
    {
        if (assignedIsland == null)
            assignedIsland = GetComponentInParent<Island>();
    }

    /// <summary>Called by the spawner each refresh.</summary>
    public void Initialize(float pollutionLevel)
    {
        // Reset linger/visuals
        pendingDisableAfterExit = false;
        if (visualToHideOnDeplete) visualToHideOnDeplete.SetActive(true);
        collectorActive = false;

        // New pollution-based stock logic for oil
        if (pollutionLevel == 0f)
        {
            // No oil spots at 0% pollution
            oilOpportunities = 0;
        }
        else if (pollutionLevel >= 1f && pollutionLevel <= 50f)
        {
            // Low stocks on oil (1-50% pollution)
            oilOpportunities = Random.Range(1, 3);
        }
        else if (pollutionLevel > 50f && pollutionLevel <= 80f)
        {
            // Medium stocks on oil (50-80% pollution)
            oilOpportunities = Random.Range(4, 6);
        }
        else if (pollutionLevel >= 90f && pollutionLevel <= 100f)
        {
            // High stocks on oil (90-100% pollution)
            oilOpportunities = Random.Range(7, 10);
        }
        else
        {
            // Fallback for any other pollution levels
            oilOpportunities = Random.Range(2, 5);
        }

        initialOpportunities = Mathf.Max(1, oilOpportunities);
    }

    // ---------- Interaction entry/exit ----------
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"[OilSpot] OnTriggerEnter called by: {other.name}, tag: {other.tag}");
        
        if (!other.CompareTag("Player")) 
        {
            Debug.Log($"[OilSpot] Tag check failed. Expected 'Player', got '{other.tag}'");
            return;
        }
        
        if (IsDepleted) 
        {
            Debug.Log("[OilSpot] Spot is depleted, not showing UI");
            return;
        }

        Debug.Log("[OilSpot] Showing survey UI via GameManager (Oil)");
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ShowSurveyButton(this);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        // Use the universal hide system
        if (GameManager.Instance != null)
            GameManager.Instance.HideSurveyButton();

        if (pendingDisableAfterExit)
            gameObject.SetActive(false);
    }

    // ---------- UI Button hooks ----------
    public void OnPressedSurvey()
    {
        // Open your oil-collecting UI (same pattern you use for fishing)
        GameManager.Instance?.SendMessage("OpenOilCollectUI", this, SendMessageOptions.DontRequireReceiver);
    }

    public void OnPressedLeaveCollector()
    {
        if (!PlayerHasAnyCollector())
        {
            GameManager.Instance?.SendMessage("Toast",
                "You need an Oil Collector placed in your rig.",
                SendMessageOptions.DontRequireReceiver);
            return;
        }

        if (collectorPrefab)
        {
            var pos = transform.position;
            pos.y += collectorSpawnYOffset;
            Instantiate(collectorPrefab, pos, Quaternion.identity, transform);
        }

        collectorActive = true;
        StartCoroutine(AutoCollectAfterHours(5f));
    }

    // ---------- Minigame-facing API (mirrors TryCollect but oil-only) ----------
    /// <summary>
    /// Consume 1 opportunity and return a random oil FishData from the pool.
    /// Returns null if depleted or no pool.
    /// </summary>
    public FishData TryCollect()
    {
        if (oilOpportunities <= 0) return null;

        oilOpportunities--;
        var data = PickRandomOil();
        CheckDepleted();
        return data;
    }

    /// <summary>Optional explicit drain when UI finishes.</summary>
    public void ForceDeplete()
    {
        oilOpportunities = 0;
        CheckDepleted();
    }

    // ---------- Internals ----------
    private FishData PickRandomOil()
    {
        var pool = (possibleOilOverride != null && possibleOilOverride.Length > 0)
            ? possibleOilOverride
            : (GameManager.Instance != null ? GameManager.Instance.possibleOil : null);

        if (pool == null || pool.Length == 0) return null;
        return pool[Random.Range(0, pool.Length)];
    }

    private void CheckDepleted()
    {
        if (oilOpportunities <= 0)
        {
            pendingDisableAfterExit = true;
            if (visualToHideOnDeplete) visualToHideOnDeplete.SetActive(false);
            // Note: No separate UI bridge needed since we use universal survey system
        }
    }

    public string GetDynamicStockLabel()
    {
        if (oilOpportunities <= 0) return "Empty";
        
        // Use actual remaining attempts instead of percentage
        if (oilOpportunities >= 7) return "High";
        if (oilOpportunities >= 4) return "Medium";
        return "Low";
    }

    private bool PlayerHasAnyCollector()
    {
        if (collectorItems == null || collectorItems.Length == 0) return false;
        if (RigGearInventoryManager.I == null) return false;

        foreach (var it in RigGearInventoryManager.I.All)
        {
            if (it == null || it.data == null) continue;
            foreach (var c in collectorItems)
                if (c == it.data) return true; // asset reference match
        }
        return false;
    }

    private IEnumerator AutoCollectAfterHours(float hours)
    {
        if (GameManager.Instance == null) yield break;

        int startAbs = GameManager.Instance.currentDay * 24 + Mathf.FloorToInt(GameManager.Instance.currentHour);
        int targetAbs = startAbs + Mathf.CeilToInt(hours);

        while (true)
        {
            var gm = GameManager.Instance;
            int nowAbs = gm.currentDay * 24 + Mathf.FloorToInt(gm.currentHour);
            if (nowAbs >= targetAbs) break;
            yield return null;
        }

        // Auto-drain remaining stock (you can also add to inventory here if desired)
        oilOpportunities = 0;
        CheckDepleted();
        collectorActive = false;
    }
}
