using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mirrors TrashSpotSpawner, but for oil spots: MORE oil spots with HIGHER pollution.
/// Place up to N OilSpot children under each Island (e.g., 3-5), keep them disabled by default,
/// and this spawner will enable a subset twice per day (morning & evening).
/// Oil spots typically spawn in areas with industrial activity or oil spills.
/// </summary>
public class OilSpotSpawner : MonoBehaviour
{
    [Header("Refresh Times")]
    [Tooltip("Morning refresh time in 24h")]
    public float refreshHourMorning = 5f;   // 05:00
    [Tooltip("Evening refresh time in 24h")]
    public float refreshHourEvening = 19f;  // 19:00

    private readonly List<OilSpot> allSpots = new List<OilSpot>();
    private int cachedDay = -1;
    private bool refreshedMorningToday = false;
    private bool refreshedEveningToday = false;

    void Start()
    {
#if UNITY_2023_1_OR_NEWER
        var found = FindObjectsByType<OilSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
        var found = FindObjectsOfType<OilSpot>(true);
#endif
        allSpots.Clear();
        allSpots.AddRange(found);

        foreach (var s in allSpots)
            if (s) s.gameObject.SetActive(false);

        cachedDay = GameManager.Instance != null ? GameManager.Instance.currentDay : 0;
        refreshedMorningToday = false;
        refreshedEveningToday = false;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        int day = gm.currentDay;
        float hour = gm.currentHour;

        if (day != cachedDay)
        {
            cachedDay = day;
            refreshedMorningToday = false;
            refreshedEveningToday = false;
        }

        if (!refreshedMorningToday && hour >= refreshHourMorning)
        {
            RefreshSpots();
            refreshedMorningToday = true;
        }

        if (!refreshedEveningToday && hour >= refreshHourEvening)
        {
            RefreshSpots();
            refreshedEveningToday = true;
        }
    }

    void RefreshSpots()
    {
        var gm = GameManager.Instance;
        float pollutionLevel = gm != null ? gm.pollutionLevel : 0f;

        // Disable all first
        foreach (var s in allSpots)
            if (s) s.gameObject.SetActive(false);

        // Group by island
        Island[] islands = FindObjectsOfType<Island>(true);
        foreach (Island island in islands)
        {
            if (!island) continue;

            // Pool per island
            List<OilSpot> pool = new List<OilSpot>();
            foreach (var s in allSpots)
            {
                if (!s) continue;
                if (s.assignedIsland == null)
                    s.assignedIsland = s.GetComponentInParent<Island>();
                if (s.assignedIsland == island)
                    pool.Add(s);
            }
            if (pool.Count == 0) continue;

            int toEnable = Mathf.Clamp(DetermineOilSpotsBasedOnPollution(pollutionLevel), 0, pool.Count);

            for (int i = 0; i < toEnable; i++)
            {
                int idx = Random.Range(0, pool.Count);
                var chosen = pool[idx];
                pool.RemoveAt(idx);

                if (!chosen) continue;

                chosen.gameObject.SetActive(true);
                chosen.Initialize(pollutionLevel);
            }
        }
    }

    // New pollution-based spawning logic for oil spots
    int DetermineOilSpotsBasedOnPollution(float pollution)
    {
        if (pollution == 0f) return 0;           // 0% pollution: no oil spots
        else if (pollution >= 1f && pollution <= 50f) return 2;    // 1-50%: spawn 2 oil spots
        else if (pollution > 50f && pollution <= 80f) return 3;    // 50-80%: spawn 3 oil spots
        else if (pollution >= 90f && pollution <= 95f) return 4;   // 90-95%: spawn 4 oil spots
        else if (pollution > 95f && pollution <= 100f) return 5;  // 95-100%: spawn all 5 oil spots
        else return 2; // Fallback for any other pollution levels
    }
}
