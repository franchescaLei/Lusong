using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Trash node that mirrors FishingSpot's stock model:
/// - Stock = opportunities to collect trash (more when pollution is high)
/// - TryCollect() consumes 1 and returns a random trash FishData
/// - Optional "Leave Collector" path auto-clears after 5 in-game hours
/// - Deactivates after player exits once depleted (same linger pattern)
/// </summary>
public class TrashSpot : MonoBehaviour
{
    [Header("Assigned at Runtime")]
    public Island assignedIsland;

    [Header("Trash Pool (optional override)")]
    [Tooltip("If empty, uses GameManager.Instance.possibleTrash")]
    public FishData[] possibleTrashOverride;

    // --- Stock (same semantics as FishingSpot) ---
    private int trashOpportunities;      // remaining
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

    // --- Public mirrors (like FishingSpot) ---
    public int RemainingOpportunities => trashOpportunities;
    public int InitialOpportunities => initialOpportunities;
    public bool IsDepleted => trashOpportunities <= 0;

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

        // New pollution-based stock logic for trash
        if (pollutionLevel == 0f)
        {
            // No trash spots at 0% pollution
            trashOpportunities = 0;
        }
        else if (pollutionLevel >= 1f && pollutionLevel <= 50f)
        {
            // Low stocks on trash (1-50% pollution)
            trashOpportunities = Random.Range(1, 3);
        }
        else if (pollutionLevel > 50f && pollutionLevel <= 80f)
        {
            // Medium stocks on trash (50-80% pollution)
            trashOpportunities = Random.Range(4, 6);
        }
        else if (pollutionLevel >= 90f && pollutionLevel <= 100f)
        {
            // High stocks on trash (90-100% pollution)
            trashOpportunities = Random.Range(7, 10);
        }
        else
        {
            // Fallback for any other pollution levels
            trashOpportunities = Random.Range(2, 5);
        }

        initialOpportunities = Mathf.Max(1, trashOpportunities);
    }

    // ---------- Interaction entry/exit ----------
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"[TrashSpot] OnTriggerEnter called by: {other.name}, tag: {other.tag}");
        
        if (!other.CompareTag("Player")) 
        {
            Debug.Log($"[TrashSpot] Tag check failed. Expected 'Player', got '{other.tag}'");
            return;
        }
        
        if (IsDepleted) 
        {
            Debug.Log("[TrashSpot] Spot is depleted, not showing UI");
            return;
        }

        Debug.Log("[TrashSpot] Showing survey UI via GameManager (Trash)");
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
        // Open your trash-collecting UI (same pattern you use for fishing)
        GameManager.Instance?.SendMessage("OpenTrashCollectUI", this, SendMessageOptions.DontRequireReceiver);
    }

    public void OnPressedLeaveCollector()
    {
        if (!PlayerHasAnyCollector())
        {
            GameManager.Instance?.SendMessage("Toast",
                "You need a Trash Collector placed in your rig.",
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

    // ---------- Minigame-facing API (mirrors TryCatch but trash-only) ----------
    /// <summary>
    /// Consume 1 opportunity and return a random trash FishData from the pool.
    /// Returns null if depleted or no pool.
    /// </summary>
    public FishData TryCollect()
    {
        if (trashOpportunities <= 0) return null;

        trashOpportunities--;
        var data = PickRandomTrash();
        CheckDepleted();
        return data;
    }

    /// <summary>Optional explicit drain when UI finishes.</summary>
    public void ForceDeplete()
    {
        trashOpportunities = 0;
        CheckDepleted();
    }

    // ---------- Internals ----------
    private FishData PickRandomTrash()
    {
        var pool = (possibleTrashOverride != null && possibleTrashOverride.Length > 0)
            ? possibleTrashOverride
            : (GameManager.Instance != null ? GameManager.Instance.possibleTrash : null);

        if (pool == null || pool.Length == 0) return null;
        return pool[Random.Range(0, pool.Length)];
    }

    private void CheckDepleted()
    {
        if (trashOpportunities <= 0)
        {
            pendingDisableAfterExit = true;
            if (visualToHideOnDeplete) visualToHideOnDeplete.SetActive(false);
            TrashSpotUIBridge.RefreshStock(this, GetDynamicStockLabel());
        }
        else
        {
            TrashSpotUIBridge.RefreshStock(this, GetDynamicStockLabel());
        }
    }

    public string GetDynamicStockLabel()
    {
        if (trashOpportunities <= 0) return "Empty";
        
        // Use actual remaining attempts instead of percentage
        if (trashOpportunities >= 7) return "High";
        if (trashOpportunities >= 4) return "Medium";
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
        trashOpportunities = 0;
        CheckDepleted();
        collectorActive = false;
    }
}
