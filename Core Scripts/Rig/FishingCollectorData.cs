using UnityEngine;

/// <summary>
/// ScriptableObject defining properties for fishing collectors (bubo, bungsod)
/// </summary>
[CreateAssetMenu(menuName = "Lusong/Fishing Collector Data", fileName = "FishingCollectorData")]
public class FishingCollectorData : ScriptableObject
{
    [Header("Identity")]
    public string idKey = "SmallBubo";
    public string displayName = "Small Bubo";
    public RigGearKind gearKind = RigGearKind.SmallBubo;

    [Header("Collection Settings")]
    [Tooltip("Maximum number of fish this collector can hold")]
    public int maxCapacity = 6;
    
    [Tooltip("Hours it takes to fill the collector completely")]
    public float fillTimeHours = 24f;
    
    [Tooltip("Interaction range for player to access collector")]
    public float interactionRange = 3f;

    [Header("Fish Collection")]
    [Tooltip("Only collect adult fish (no juveniles)")]
    public bool adultsOnly = true;
    
    [Tooltip("Include mutant fish in collection")]
    public bool includeMutants = true;
    
    [Tooltip("Include trash in collection")]
    public bool includeTrash = false;

    [Header("Economy")]
    [Tooltip("Price to buy this collector")]
    public int price = 100;
    
    [Tooltip("Karma change per fish collected (positive = good)")]
    public int karmaDeltaPerFish = 1;
    
    [Tooltip("Pollution change per fish collected (negative = reduces pollution)")]
    public int pollutionDeltaPerFish = 0;

    [Header("Deployment")]
    [Tooltip("Distance from boat to spawn the collector")]
    public float deploymentDistance = 5f;

    [Header("Visual")]
    public Sprite icon;
    public GameObject collectorPrefab;
}
