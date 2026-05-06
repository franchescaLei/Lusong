using UnityEngine;

public class Island : MonoBehaviour
{
    [Header("Island Info")]
    public string islandName;

    [Header("Available Day Fish Types")]
    public FishData[] possibleDayFish;

    [Header("Available Night Fish Types")]
    public FishData[] possibleNightFish;

    [Header("Island UI")]
    [Tooltip("Assign a prefab that represents the UI for THIS island.")]
    public GameObject islandUIPrefab;

    /// <summary>
    /// Returns a random base fish depending on the GameManager's time of day.
    /// </summary>
    public FishData GetRandomBaseFish()
    {
        bool isNight = GameManager.Instance != null && GameManager.Instance.IsNight();
        FishData[] pool = isNight ? possibleNightFish : possibleDayFish;
        if (pool == null || pool.Length == 0) return null;

        var endangeredList = new System.Collections.Generic.List<FishData>();
        var normalList = new System.Collections.Generic.List<FishData>();
        foreach (var f in pool)
        {
            if (f == null) continue;
            if (f.isEndangered) endangeredList.Add(f);
            else normalList.Add(f);
        }

        // ✅ Endangered spawn check (only once every 7 days)
        if (endangeredList.Count > 0 && GameManager.Instance != null)
        {
            int currentDay = GameManager.Instance.currentDay;
            if (currentDay >= GameManager.Instance.lastEndangeredSpawnDay + 7)
            {
                // Super rare roll
                const float endangeredChance = 0.05f; // 5% chance *when allowed*
                if (Random.value < endangeredChance)
                {
                    int idx = Random.Range(0, endangeredList.Count);
                    GameManager.Instance.lastEndangeredSpawnDay = currentDay; // mark cooldown
                    return endangeredList[idx];
                }
            }
        }

        // ✅ Normal weighted roll
        float total = 0f;
        foreach (var f in normalList) total += f.rarity;
        if (total <= 0f) return null;

        float roll = Random.Range(0, total);
        float sum = 0f;
        foreach (var f in normalList)
        {
            sum += f.rarity;
            if (roll <= sum) return f;
        }

        return normalList.Count > 0 ? normalList[0] : null;
    }


}
