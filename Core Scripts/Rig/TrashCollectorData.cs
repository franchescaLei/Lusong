using UnityEngine;

[CreateAssetMenu(menuName = "Lusong/Trash Collector Data", fileName = "TrashCollectorData")]
public class TrashCollectorData : ScriptableObject
{
    [Header("Identity")]
    public string idKey = "TrashCollectorV1";
    public string displayName = "Trash Collector V1";
    public Sprite icon;

    [Header("Collector Settings")]
    [Tooltip("Maximum number of trash items this collector can hold")]
    public int maxCapacity = 12;
    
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
    [Tooltip("Pollution reduction per trash item collected")]
    public float pollutionReductionPerTrash = 1f;
}
