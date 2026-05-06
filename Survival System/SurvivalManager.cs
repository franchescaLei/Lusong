using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Manages the survival system - spawns creatures at night based on karma levels.
/// References existing GameManager for karma and time data without modifying it.
/// </summary>
public class SurvivalManager : MonoBehaviour
{
    [Header("Survival Settings")]
    [SerializeField] private bool enableSurvivalSystem = true;
    [SerializeField] private float nightStartTime = 19f; // 7 PM
    [SerializeField] private float nightEndTime = 5f;    // 5 AM
    
    [Header("Random Spawn Timing")]
    [SerializeField] private bool useRandomSpawnTime = true; // Enable randomized spawn time
    [SerializeField] private float minSpawnTime = 19f; // Earliest spawn time (7 PM)
    [SerializeField] private float maxSpawnTime = 5f;  // Latest spawn time (5 AM next day)
    
    [Header("Creature Spawning")]
    [SerializeField] private GameObject[] creaturePrefabs; // Available creature models
    [SerializeField] private float spawnRadius = 10f; // Distance from boat to spawn
    
    [Header("Configuration")]
    [SerializeField] private SurvivalConfig config; // Optional config asset
    
    [Header("Karma-Based Behavior")]
    [SerializeField] private float lowKarmaThreshold = 50f;   // 0-50: 1 creature, observe only
    [SerializeField] private float mediumKarmaThreshold = 80f; // 50-80: 2 creatures, stalk then attack
    [SerializeField] private float highKarmaThreshold = 100f;  // 80-100: 3 creatures, direct attack
    
    [Header("Timing Settings")]
    [SerializeField] private float lowKarmaObserveTime = 10f;    // How long to observe (0-50 karma)
    [SerializeField] private float mediumKarmaStalkTime = 5f;   // How long to stalk before attack (50-80 karma)
    [SerializeField] private float highKarmaAttackDelay = 1f;   // Delay before direct attack (80-100 karma)
    
    [Header("Movement Settings")]
    [SerializeField] private float lowKarmaSpeed = 2f;    // Movement speed for low karma creatures
    [SerializeField] private float mediumKarmaSpeed = 3f;  // Movement speed for medium karma creatures
    [SerializeField] private float highKarmaSpeed = 4f;    // Movement speed for high karma creatures
    
    private List<SurvivalCreature> activeCreatures = new List<SurvivalCreature>();
    private bool isNightTime = false;
    private bool creaturesSpawnedTonight = false;
    private int lastDayChecked = -1;
    private float scheduledSpawnTime = -1f; // The randomized time when creatures should spawn
    private bool hasScheduledSpawn = false; // Whether we've scheduled a spawn time for tonight
    
    void Start()
    {
        // Apply config settings if available
        if (config != null)
        {
            ApplyConfigSettings();
        }
        
        Debug.Log("[SurvivalManager] Survival system initialized");
    }
    
    void ApplyConfigSettings()
    {
        if (config == null) return;
        
        enableSurvivalSystem = config.enableSurvivalSystem;
        nightStartTime = config.nightStartTime;
        nightEndTime = config.nightEndTime;
        useRandomSpawnTime = config.useRandomSpawnTime;
        minSpawnTime = config.minSpawnTime;
        maxSpawnTime = config.maxSpawnTime;
        spawnRadius = config.spawnRadius;
        lowKarmaThreshold = config.lowKarmaThreshold;
        mediumKarmaThreshold = config.mediumKarmaThreshold;
        highKarmaThreshold = config.highKarmaThreshold;
        lowKarmaObserveTime = config.lowKarmaObserveTime;
        mediumKarmaStalkTime = config.mediumKarmaStalkTime;
        highKarmaAttackDelay = config.highKarmaAttackDelay;
        lowKarmaSpeed = config.lowKarmaSpeed;
        mediumKarmaSpeed = config.mediumKarmaSpeed;
        highKarmaSpeed = config.highKarmaSpeed;
        
        Debug.Log("[SurvivalManager] Applied config settings");
    }
    
    void Update()
    {
        if (!enableSurvivalSystem) return;
        
        // Check if we're in a new day
        CheckForNewDay();
        
        // Check if it's night time
        CheckNightTime();
        
        // Handle creature spawning with randomized timing
        if (isNightTime && !creaturesSpawnedTonight)
        {
            if (useRandomSpawnTime)
            {
                HandleRandomSpawnTiming();
            }
            else
            {
                // Original behavior: spawn immediately when night starts
                SpawnCreaturesForNight();
            }
        }
        
        // Clean up creatures if it's day time
        if (!isNightTime && creaturesSpawnedTonight)
        {
            CleanupCreatures();
        }
    }
    
    void CheckForNewDay()
    {
        var gameManager = GameManager.Instance;
        if (gameManager != null && gameManager.currentDay != lastDayChecked)
        {
            lastDayChecked = gameManager.currentDay;
            creaturesSpawnedTonight = false; // Reset for new day
            hasScheduledSpawn = false; // Reset spawn scheduling for new day
            scheduledSpawnTime = -1f; // Clear scheduled time
            Debug.Log($"[SurvivalManager] New day detected: {lastDayChecked}");
        }
    }
    
    void CheckNightTime()
    {
        var gameManager = GameManager.Instance;
        if (gameManager == null) return;
        
        float currentTime = gameManager.timeOfDay * 24f; // Convert to 24-hour format
        
        // Check if current time is within night hours (19:00 to 05:00)
        bool wasNightTime = isNightTime;
        isNightTime = (currentTime >= nightStartTime) || (currentTime < nightEndTime);
        
        if (isNightTime && !wasNightTime)
        {
            // Removed excessive logging
        }
        else if (!isNightTime && wasNightTime)
        {
            // Removed excessive logging
        }
    }
    
    void HandleRandomSpawnTiming()
    {
        var gameManager = GameManager.Instance;
        if (gameManager == null) return;
        
        float currentTime = gameManager.timeOfDay * 24f; // Convert to 24-hour format
        
        // Schedule a random spawn time if we haven't already
        if (!hasScheduledSpawn)
        {
            ScheduleRandomSpawnTime();
        }
        
        // Check if it's time to spawn
        if (hasScheduledSpawn && IsTimeToSpawn(currentTime))
        {
            Debug.Log($"[SurvivalManager] Random spawn time reached: {currentTime:F2} (scheduled: {scheduledSpawnTime:F2})");
            SpawnCreaturesForNight();
        }
    }
    
    void ScheduleRandomSpawnTime()
    {
        // Generate a random spawn time between minSpawnTime and maxSpawnTime
        // Handle the case where maxSpawnTime is on the next day (e.g., 5 AM)
        float randomTime;
        
        if (maxSpawnTime < minSpawnTime) // Crosses midnight (e.g., 19:00 to 05:00)
        {
            // Generate random time between 19:00 and 29:00 (5 AM next day)
            randomTime = Random.Range(minSpawnTime, maxSpawnTime + 24f);
            if (randomTime >= 24f)
            {
                randomTime -= 24f; // Convert back to next day format
            }
        }
        else
        {
            // Normal case: same day
            randomTime = Random.Range(minSpawnTime, maxSpawnTime);
        }
        
        scheduledSpawnTime = randomTime;
        hasScheduledSpawn = true;
        
        Debug.Log($"[SurvivalManager] Scheduled random spawn time: {scheduledSpawnTime:F2} (between {minSpawnTime:F2} and {maxSpawnTime:F2})");
    }
    
    bool IsTimeToSpawn(float currentTime)
    {
        if (scheduledSpawnTime < 0f) return false;
        
        // Handle the case where scheduled time is on the next day
        if (scheduledSpawnTime < minSpawnTime) // Scheduled time is next day (e.g., 2 AM)
        {
            // Current time should be after midnight and before the scheduled time
            return currentTime >= 0f && currentTime <= scheduledSpawnTime;
        }
        else
        {
            // Scheduled time is same day
            return currentTime >= scheduledSpawnTime;
        }
    }
    
    void SpawnCreaturesForNight()
    {
        var gameManager = GameManager.Instance;
        if (gameManager == null) return;
        
        float karmaLevel = gameManager.karmaLevel;
        int creatureCount = GetCreatureCountForKarma(karmaLevel);
        
        if (creatureCount <= 0)
        {
            Debug.Log($"[SurvivalManager] No creatures to spawn for karma level: {karmaLevel}");
            creaturesSpawnedTonight = true;
            return;
        }
        
        // Removed excessive logging
        
        for (int i = 0; i < creatureCount; i++)
        {
            SpawnCreature(karmaLevel);
        }
        
        creaturesSpawnedTonight = true;
    }
    
    void SpawnCreature(float karmaLevel)
    {
        if (creaturePrefabs == null || creaturePrefabs.Length == 0)
        {
            Debug.LogWarning("[SurvivalManager] No creature prefabs assigned!");
            return;
        }
        
        // Randomly select a creature prefab
        GameObject creaturePrefab = creaturePrefabs[Random.Range(0, creaturePrefabs.Length)];
        
        // Get spawn position
        Vector3 spawnPosition = GetSpawnPosition();
        
        // Instantiate creature
        GameObject creatureObj = Instantiate(creaturePrefab, spawnPosition, Quaternion.identity);
        SurvivalCreature creature = creatureObj.GetComponent<SurvivalCreature>();
        
        if (creature == null)
        {
            creature = creatureObj.AddComponent<SurvivalCreature>();
        }
        
        // Configure creature based on karma level
        ConfigureCreature(creature, karmaLevel);
        
        // Add to active creatures list
        activeCreatures.Add(creature);
        
        // Mark creature as encountered in codex
        MarkCreatureAsEncountered(creaturePrefab.name);
        
        // Removed excessive logging
    }
    
    void ConfigureCreature(SurvivalCreature creature, float karmaLevel)
    {
        // Set behavior based on karma level
        if (karmaLevel <= lowKarmaThreshold)
        {
            // Low karma (0-50): Observe only
            creature.SetBehavior(SurvivalCreature.BehaviorType.Observe, lowKarmaObserveTime, lowKarmaSpeed);
        }
        else if (karmaLevel <= mediumKarmaThreshold)
        {
            // Medium karma (50-80): Stalk then attack
            creature.SetBehavior(SurvivalCreature.BehaviorType.StalkThenAttack, mediumKarmaStalkTime, mediumKarmaSpeed);
        }
        else
        {
            // High karma (80-100): Direct attack
            creature.SetBehavior(SurvivalCreature.BehaviorType.DirectAttack, highKarmaAttackDelay, highKarmaSpeed);
        }
    }
    
    Vector3 GetSpawnPosition()
    {
        // Always spawn around the boat at a random position
        var gameManager = GameManager.Instance;
        if (gameManager != null && gameManager.player != null)
        {
            Vector3 boatPosition = gameManager.player.transform.position;
            Vector2 randomCircle = Random.insideUnitCircle.normalized * spawnRadius;
            return boatPosition + new Vector3(randomCircle.x, 0, randomCircle.y);
        }
        
        // Fallback: spawn at origin
        return Vector3.zero;
    }
    
    int GetCreatureCountForKarma(float karmaLevel)
    {
        if (karmaLevel <= lowKarmaThreshold)
            return 1; // 0-50: 1 creature
        else if (karmaLevel <= mediumKarmaThreshold)
            return 2; // 50-80: 2 creatures
        else
            return 3; // 80-100: 3 creatures
    }
    
    void CleanupCreatures()
    {
        // Removed excessive logging that was spamming the console
        
        foreach (var creature in activeCreatures)
        {
            if (creature != null)
            {
                creature.Disappear();
            }
        }
        
        activeCreatures.Clear();
    }
    
    void MarkCreatureAsEncountered(string creatureName)
    {
        Debug.Log($"[SurvivalManager] Attempting to mark creature as encountered: {creatureName}");
        
        // Map creature prefab names to encounter IDs
        string encounterId = GetEncounterIdFromCreatureName(creatureName);
        
        if (!string.IsNullOrEmpty(encounterId))
        {
            // Mark the encounter as seen
            EncounterTracker.Mark(encounterId);
            Debug.Log($"[SurvivalManager] Successfully marked {encounterId} as encountered");
        }
        else
        {
            Debug.LogWarning($"[SurvivalManager] Could not map creature name '{creatureName}' to encounter ID");
        }
    }
    
    string GetEncounterIdFromCreatureName(string creatureName)
    {
        // Map creature prefab names to encounter IDs
        switch (creatureName.ToLower())
        {
            case "sirena":
            case "siren":
                return "Sirena";
            case "shokoy":
            case "shokoycreature":
                return "Shokoy";
            default:
                Debug.LogWarning($"[SurvivalManager] Unknown creature name: {creatureName}. Please add mapping in GetEncounterIdFromCreatureName()");
                return null;
        }
    }
    
    // Public methods for external control and debugging
    
    /// <summary>
    /// Force spawn creatures immediately (useful for testing)
    /// </summary>
    [ContextMenu("Force Spawn Creatures")]
    public void ForceSpawnCreatures()
    {
        if (!enableSurvivalSystem)
        {
            Debug.LogWarning("[SurvivalManager] Survival system is disabled");
            return;
        }
        
        Debug.Log("[SurvivalManager] Force spawning creatures");
        SpawnCreaturesForNight();
    }
    
    /// <summary>
    /// Get the scheduled spawn time for tonight
    /// </summary>
    public float GetScheduledSpawnTime()
    {
        return scheduledSpawnTime;
    }
    
    /// <summary>
    /// Check if creatures have been spawned tonight
    /// </summary>
    public bool HaveCreaturesSpawnedTonight()
    {
        return creaturesSpawnedTonight;
    }
    
    /// <summary>
    /// Get the number of active creatures
    /// </summary>
    public int GetActiveCreatureCount()
    {
        return activeCreatures.Count;
    }
    
    /// <summary>
    /// Manually schedule a spawn time (useful for testing)
    /// </summary>
    public void ScheduleSpawnTime(float spawnTime)
    {
        scheduledSpawnTime = spawnTime;
        hasScheduledSpawn = true;
        Debug.Log($"[SurvivalManager] Manually scheduled spawn time: {scheduledSpawnTime:F2}");
    }
    
}
