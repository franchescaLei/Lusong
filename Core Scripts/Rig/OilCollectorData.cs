using UnityEngine;

[CreateAssetMenu(menuName = "Lusong/Oil Collector Data", fileName = "OilCollectorData")]
public class OilCollectorData : ScriptableObject
{
    [Header("Identity")]
    public string idKey = "OilCollectorV1";
    public string displayName = "Oil Collector V1";
    public Sprite icon;

    [Header("Collector Settings")]
    [Tooltip("Maximum number of oil items this collector can hold")]
    public int maxCapacity = 6;
    
    [Tooltip("Time in hours to fill the collector completely")]
    public float fillTimeHours = 24f;
    
    [Tooltip("3D model prefab to spawn when deployed")]
    public GameObject collectorPrefab;

    [Header("Deployment")]
    [Tooltip("Distance from boat to spawn the collector")]
    public float deploymentDistance = 5f;
    
    [Tooltip("Interaction range for player to access collector")]
    public float interactionRange = 3f;

    [Header("Pollution Reduction")]
    [Tooltip("Pollution reduction per oil item collected")]
    public float pollutionReductionPerOil = 1f;
}
