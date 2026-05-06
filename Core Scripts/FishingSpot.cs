using UnityEngine;

public class FishingSpot : MonoBehaviour
{
    [Header("Assigned at Runtime")]
    public FishData baseFish;
    public string stockLevel;
    public Island assignedIsland;

    // runtime stock
    private int fishingOpportunities;
    private int initialOpportunities;

    // NEW: linger-disable logic
    [Header("Depletion Handling (optional visuals)")]
    [SerializeField] private GameObject visualToHideOnDeplete; // assign the mesh/marker to hide; leave null if none
    private bool pendingDisableAfterExit = false;
    private bool overfishWarningShown = false; // Track if overfishing warning has been shown

    public int RemainingOpportunities => fishingOpportunities;
    public int InitialOpportunities => initialOpportunities;
    public bool IsDepleted => fishingOpportunities <= 0;

    void Start()
    {
        if (assignedIsland == null)
            assignedIsland = GetComponentInParent<Island>();
    }

    public void Initialize(FishData fish, float karmaLevel)
    {
        baseFish = fish;

        // reset linger state each refresh
        pendingDisableAfterExit = false;
        overfishWarningShown = false; // Reset warning flag on spot refresh
        if (visualToHideOnDeplete) visualToHideOnDeplete.SetActive(true);

        // Endangered: exactly 1 try
        if (fish != null && fish.isEndangered)
        {
            fishingOpportunities = 1;
            stockLevel = "Low";
            CacheInitial();
            return;
        }

        // Karma-based stock logic for fish
        // Low karma (good behavior): High population
        if (karmaLevel < 30f)
        {
            fishingOpportunities = Random.Range(7, 10);
            stockLevel = "High";
        }
        // Medium karma (neutral behavior): Medium population
        else if (karmaLevel >= 30f && karmaLevel <= 80f)
        {
            fishingOpportunities = Random.Range(4, 6);
            stockLevel = "Medium";
        }
        // High karma (bad behavior/overfishing): Low population
        else if (karmaLevel > 80f && karmaLevel <= 100f)
        {
            fishingOpportunities = Random.Range(1, 3);
            stockLevel = "Low";
        }
        else
        {
            // Fallback for any other karma levels
            fishingOpportunities = Random.Range(2, 5);
            stockLevel = "Medium";
        }

        CacheInitial();
    }

    void CacheInitial()
    {
        initialOpportunities = Mathf.Max(1, fishingOpportunities);
    }

    public FishData TryCatch(float pollutionLevel, out bool isJuvenile)
    {
        isJuvenile = false;

        if (fishingOpportunities <= 0)
            return null;

        fishingOpportunities--;

        float trashChance = GetTrashChance(pollutionLevel);
        if (Random.value < trashChance)
        {
            CheckDepleted();

            // random trash from GameManager pool
            if (GameManager.Instance != null &&
                GameManager.Instance.possibleTrash != null &&
                GameManager.Instance.possibleTrash.Length > 0)
            {
                int idx = Random.Range(0, GameManager.Instance.possibleTrash.Length);
                return GameManager.Instance.possibleTrash[idx];
            }
            return null; // fallback
        }

        // fish / mutant
        FishData caught = baseFish;
        float mutantChance = GetMutantChance(pollutionLevel);
        if (Random.value < mutantChance && baseFish != null && baseFish.mutantVariant != null)
            caught = baseFish.mutantVariant;

        // juvenile roll
        isJuvenile = Random.value < 0.2f;

        CheckDepleted();
        return caught;
    }

    // legacy manual consume
    public void FishHere()
    {
        fishingOpportunities--;
        CheckDepleted();
    }

    void CheckDepleted()
    {
        if (fishingOpportunities <= 0)
        {
            // Don't deactivate root here — we want OnTriggerExit to still fire later.
            pendingDisableAfterExit = true;

            // Optionally hide visuals so the spot looks gone, but keep trigger alive
            if (visualToHideOnDeplete) visualToHideOnDeplete.SetActive(false);

            // Show warning notification for overfishing BEFORE karma effects
            if (!overfishWarningShown && NotificationManager.Instance != null)
            {
                NotificationManager.Instance.ShowNotification(NotificationManager.NotificationType.Warning_Overfish, 
                                                             "warning_overfish_first");
                Debug.Log("[FishingSpot] Showing overfish warning notification");
                overfishWarningShown = true;
            }

            // Increase karma when fish spot is exhausted (reward for not overfishing)
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ChangeKarma(1f);
                Debug.Log("[FishingSpot] Fish spot exhausted - karma increased by 1");
            }

            // Let UI update its stock text if it's open
            if (GameManager.Instance) GameManager.Instance.UpdateFishingStockUI();
        }
    }

    /// Immediately mark as depleted; actual disable will happen after player exits.
    public void ForceDeplete()
    {
        fishingOpportunities = 0;
        CheckDepleted();
    }

    public string GetDynamicStockLabel()
    {
        if (fishingOpportunities <= 0) return "Empty";
        
        // Use actual remaining attempts instead of percentage
        if (fishingOpportunities >= 7) return "High";
        if (fishingOpportunities >= 4) return "Medium";
        return "Low";
    }

    private float GetMutantChance(float pollution)
    {
        if (pollution < 10f) return 0.05f;
        else if (pollution < 33f) return 0.15f;
        else if (pollution < 80f) return 0.25f;
        else return 0.25f;
    }

    private float GetTrashChance(float pollution)
    {
        // More balanced trash catch rates based on pollution levels
        if (pollution < 10f) return 0.05f;      // 5% - Very clean waters
        else if (pollution < 25f) return 0.10f; // 10% - Clean waters  
        else if (pollution < 50f) return 0.15f; // 15% - Moderate pollution
        else if (pollution < 75f) return 0.25f; // 25% - High pollution
        else if (pollution < 90f) return 0.35f; // 35% - Very high pollution
        else return 0.45f;                      // 45% - Critical pollution
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        // Don’t show Survey for already-depleted spots
        if (!IsDepleted && GameManager.Instance != null)
            GameManager.Instance.ShowSurveyButton(this);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        // Always hide the Survey button when leaving ANY spot
        if (GameManager.Instance != null)
            GameManager.Instance.HideSurveyButton();

        // If this spot was waiting to be disabled, now it’s safe to turn it off
        if (pendingDisableAfterExit)
            gameObject.SetActive(false);
    }
}
