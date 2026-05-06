using UnityEngine;

/// <summary>
/// Configuration data for the survival system.
/// Contains all the settings that can be adjusted without modifying code.
/// </summary>
[CreateAssetMenu(fileName = "SurvivalConfig", menuName = "Survival System/Survival Config")]
public class SurvivalConfig : ScriptableObject
{
    [Header("System Settings")]
    [Tooltip("Enable or disable the survival system")]
    public bool enableSurvivalSystem = true;
    
    [Header("Night Time Settings")]
    [Tooltip("Hour when night starts (24-hour format)")]
    [Range(0f, 24f)]
    public float nightStartTime = 19f; // 7 PM
    
    [Tooltip("Hour when night ends (24-hour format)")]
    [Range(0f, 24f)]
    public float nightEndTime = 5f;    // 5 AM
    
    [Header("Random Spawn Timing")]
    [Tooltip("Enable randomized spawn time instead of spawning at night start")]
    public bool useRandomSpawnTime = true;
    
    [Tooltip("Earliest time creatures can spawn (24-hour format)")]
    [Range(0f, 24f)]
    public float minSpawnTime = 19f; // 7 PM
    
    [Tooltip("Latest time creatures can spawn (24-hour format, can be next day)")]
    [Range(0f, 24f)]
    public float maxSpawnTime = 5f;  // 5 AM next day
    
    [Header("Creature Spawning")]
    [Tooltip("Distance from boat to spawn creatures")]
    public float spawnRadius = 10f;
    
    [Tooltip("Maximum number of creatures that can be active at once")]
    public int maxActiveCreatures = 5;
    
    [Header("Karma Thresholds")]
    [Tooltip("Karma level threshold for low-level behavior (0-50)")]
    [Range(0f, 100f)]
    public float lowKarmaThreshold = 50f;
    
    [Tooltip("Karma level threshold for medium-level behavior (50-80)")]
    [Range(0f, 100f)]
    public float mediumKarmaThreshold = 80f;
    
    [Tooltip("Karma level threshold for high-level behavior (80-100)")]
    [Range(0f, 100f)]
    public float highKarmaThreshold = 100f;
    
    [Header("Behavior Timings")]
    [Tooltip("How long low-karma creatures observe before disappearing")]
    public float lowKarmaObserveTime = 10f;
    
    [Tooltip("How long medium-karma creatures stalk before attacking")]
    public float mediumKarmaStalkTime = 5f;
    
    [Tooltip("Delay before high-karma creatures attack")]
    public float highKarmaAttackDelay = 1f;
    
    [Header("Movement Speeds")]
    [Tooltip("Movement speed for low-karma creatures")]
    public float lowKarmaSpeed = 2f;
    
    [Tooltip("Movement speed for medium-karma creatures")]
    public float mediumKarmaSpeed = 3f;
    
    [Tooltip("Movement speed for high-karma creatures")]
    public float highKarmaSpeed = 4f;
    
    [Header("Creature Stats")]
    [Tooltip("Damage dealt to boat lives (uses existing GameManager lives system)")]
    public int creatureDamageAmount = 1;
    
    [Tooltip("Range at which creatures can attack")]
    public float creatureAttackRange = 2f;
    
    [Tooltip("Time before creature disappears after attacking")]
    public float creatureDisappearTime = 2f;
    
    [Header("Collision Settings")]
    [Tooltip("Use trigger colliders for collision detection")]
    public bool useTriggerColliders = true;
    
    [Tooltip("Collision layer for creatures")]
    public int creatureCollisionLayer = 0; // Default layer
    
    [Header("Visual Effects")]
    [Tooltip("Enable visual effects for attacks and disappearing")]
    public bool enableVisualEffects = true;
    
    [Tooltip("Enable screen shake on boat damage")]
    public bool enableScreenShake = true;
    
    [Tooltip("Intensity of screen shake on damage")]
    [Range(0f, 1f)]
    public float screenShakeIntensity = 0.5f;
    
    [Header("Audio")]
    [Tooltip("Enable creature sound effects")]
    public bool enableCreatureSounds = true;
    
    [Tooltip("Volume for creature sound effects")]
    [Range(0f, 1f)]
    public float creatureSoundVolume = 0.7f;
    
    [Header("Debug")]
    [Tooltip("Enable debug logging for survival system")]
    public bool enableDebugLogging = true;
    
    [Tooltip("Show creature spawn points in scene view")]
    public bool showSpawnPointsInScene = true;
    
    [Tooltip("Show creature attack ranges in scene view")]
    public bool showAttackRangesInScene = true;
}
