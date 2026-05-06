using UnityEngine;
using System.Collections.Generic;

public class FishingSpotSpawner : MonoBehaviour
{
    [Header("Fishing Spot Settings")]
    [Tooltip("Morning refresh time in 24h hour units")]
    public float refreshHourMorning = 5f;     // 05:00
    [Tooltip("Evening refresh time in 24h hour units")]
    public float refreshHourEvening = 19f;    // 19:00
    
    [Tooltip("Karma check time before morning refresh (30 minutes before)")]
    public float karmaCheckMorning = 4.5f;    // 04:30
    [Tooltip("Karma check time before evening refresh (30 minutes before)")]
    public float karmaCheckEvening = 18.5f;   // 18:30

    private readonly List<FishingSpot> allSpots = new List<FishingSpot>();

    // Per-day flags so we only refresh twice per day
    private int cachedDay = -1;
    private bool refreshedMorningToday = false;
    private bool refreshedEveningToday = false;
    
    // Per-day flags for karma checks
    private bool karmaCheckedMorningToday = false;
    private bool karmaCheckedEveningToday = false;

    void Start()
    {
        // Collect all fishing spots placed manually in scene
#if UNITY_2023_1_OR_NEWER
        var found = FindObjectsByType<FishingSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
    var found = FindObjectsOfType<FishingSpot>(true);
#endif
        allSpots.Clear();
        allSpots.AddRange(found);

        // Disable everything at game start (00:00 Day 1)
        foreach (var spot in allSpots)
        {
            if (spot != null) spot.gameObject.SetActive(false);
        }

        // IMPORTANT: Do NOT call RefreshSpots() here.
        cachedDay = GameManager.Instance.currentDay;
        refreshedMorningToday = false;
        refreshedEveningToday = false;
        karmaCheckedMorningToday = false;
        karmaCheckedEveningToday = false;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        int day = gm.currentDay;
        float hour = gm.currentHour;

        // New day? Reset daily refresh flags
        if (day != cachedDay)
        {
            cachedDay = day;
            refreshedMorningToday = false;
            refreshedEveningToday = false;
            karmaCheckedMorningToday = false;
            karmaCheckedEveningToday = false;
        }

        // Morning karma check (30 minutes before refresh)
        if (!karmaCheckedMorningToday && hour >= karmaCheckMorning)
        {
            CheckKarmaReward(false); // morning check
            karmaCheckedMorningToday = true;
        }

        // Evening karma check (30 minutes before refresh)
        if (!karmaCheckedEveningToday && hour >= karmaCheckEvening)
        {
            CheckKarmaReward(true); // evening check
            karmaCheckedEveningToday = true;
        }

        // Morning refresh
        if (!refreshedMorningToday && hour >= refreshHourMorning)
        {
            RefreshSpots(false); // day cycle
            refreshedMorningToday = true;
        }

        // Evening refresh
        if (!refreshedEveningToday && hour >= refreshHourEvening)
        {
            RefreshSpots(true); // night cycle
            refreshedEveningToday = true;
        }
    }

    private void CheckKarmaReward(bool forEvening)
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        // Count remaining active fish spots (for karma reward)
        int remainingActiveSpots = 0;
        foreach (var spot in allSpots)
        {
            if (spot != null && spot.gameObject.activeInHierarchy && !spot.IsDepleted)
            {
                remainingActiveSpots++;
            }
        }

        // Reward karma for remaining active spots (sustainable fishing)
        if (remainingActiveSpots > 0)
        {
            float karmaReward = remainingActiveSpots * 0.5f; // 0.5 karma per fish spot
            gm.ChangeKarma(-karmaReward); // Decrease karma (good behavior)
            string timeOfDay = forEvening ? "evening" : "morning";
            Debug.Log($"[FishingSpotSpawner] {timeOfDay} karma check: {remainingActiveSpots} fish spots still active - karma decreased by {karmaReward}");
        }
        else
        {
            string timeOfDay = forEvening ? "evening" : "morning";
            Debug.Log($"[FishingSpotSpawner] {timeOfDay} karma check: 0 fish spots still active - no karma reward");
        }
    }

    private void RefreshSpots(bool forNight)
    {
        var gm = GameManager.Instance;
        float pollutionLevel = gm != null ? gm.pollutionLevel : 0f;
        float karmaLevel = gm != null ? gm.karmaLevel : 0f;

        // Disable all spots first
        foreach (var spot in allSpots)
            if (spot != null) spot.gameObject.SetActive(false);

        // Group by island
        Island[] islands = FindObjectsOfType<Island>(true);
        foreach (Island island in islands)
        {
            if (island == null) continue;

            // Pool fishing spots for this island
            List<FishingSpot> islandPool = new List<FishingSpot>();
            foreach (var spot in allSpots)
            {
                if (spot == null) continue;
                if (spot.assignedIsland == null)
                    spot.assignedIsland = spot.GetComponentInParent<Island>();
                if (spot.assignedIsland == island)
                    islandPool.Add(spot);
            }

            if (islandPool.Count == 0) continue;

            int toEnable = Mathf.Clamp(DetermineSpotsBasedOnPollution(pollutionLevel), 0, islandPool.Count);

            // ✅ Track if an endangered fish has already spawned for this island this refresh
            bool endangeredSpawned = false;

            for (int i = 0; i < toEnable; i++)
            {
                int idx = Random.Range(0, islandPool.Count);
                FishingSpot chosen = islandPool[idx];
                islandPool.RemoveAt(idx);

                if (chosen == null) continue;

                chosen.gameObject.SetActive(true);

                FishData fishData = null;

                // ✅ Endangered roll (only once per island, super rare)
                if (!endangeredSpawned)
                {
                    var endangeredList = new List<FishData>();
                    FishData[] pool = forNight ? island.possibleNightFish : island.possibleDayFish;
                    foreach (var f in pool)
                        if (f != null && f.isEndangered) endangeredList.Add(f);

                    if (endangeredList.Count > 0)
                    {
                        const float endangeredChance = 0.01f; // 1% chance per refresh per island
                        if (Random.value < endangeredChance)
                        {
                            fishData = endangeredList[Random.Range(0, endangeredList.Count)];
                            endangeredSpawned = true;
                        }
                    }
                }

                // ✅ If no endangered picked → choose a normal fish
                if (fishData == null)
                {
                    // Pick from normal fish only
                    FishData[] pool = forNight ? island.possibleNightFish : island.possibleDayFish;
                    var normalList = new List<FishData>();
                    foreach (var f in pool)
                        if (f != null && !f.isEndangered) normalList.Add(f);

                    if (normalList.Count > 0)
                    {
                        // Weighted rarity selection
                        float total = 0f;
                        foreach (var f in normalList) total += f.rarity;

                        float roll = Random.Range(0, total);
                        float sum = 0f;
                        foreach (var f in normalList)
                        {
                            sum += f.rarity;
                            if (roll <= sum)
                            {
                                fishData = f;
                                break;
                            }
                        }

                        if (fishData == null) fishData = normalList[0]; // fallback
                    }
                }

                chosen.Initialize(fishData, karmaLevel);
            }
        }
    }

    private int DetermineSpotsBasedOnPollution(float pollution)
    {
        // Original pollution-based spawning logic for fish spots
        if (pollution == 0f) return 5;           // 0% pollution: spawn all 5 fish spots
        else if (pollution >= 1f && pollution <= 50f) return 4;    // 1-50%: spawn 4 fish spots
        else if (pollution > 50f && pollution <= 80f) return 3;    // 50-80%: spawn 3 fish spots
        else if (pollution >= 90f && pollution <= 95f) return 2;   // 90-95%: spawn 2 fish spots
        else if (pollution > 95f && pollution <= 100f) return 1;   // 95-100%: spawn 1 fish spot
        else return 3; // Fallback for any other pollution levels
    }
}
