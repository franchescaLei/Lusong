using UnityEngine;

/// <summary>
/// Ensures the NotificationManager is properly initialized in the game.
/// This script should be placed on a GameObject in the main scene.
/// </summary>
public class NotificationSystemInitializer : MonoBehaviour
{
    [Header("Notification Manager Setup")]
    [SerializeField] private NotificationManager notificationManagerPrefab;
    
    [Header("Auto Setup")]
    [SerializeField] private bool autoCreateIfMissing = true;
    [SerializeField] private bool destroyAfterSetup = true;

    void Awake()
    {
        // Ensure NotificationManager exists
        if (NotificationManager.Instance == null)
        {
            if (notificationManagerPrefab != null)
            {
                // Instantiate from prefab
                GameObject managerGO = Instantiate(notificationManagerPrefab.gameObject);
                managerGO.name = "NotificationManager";
                Debug.Log("[NotificationSystemInitializer] Created NotificationManager from prefab");
            }
            else if (autoCreateIfMissing)
            {
                // Create a basic NotificationManager
                GameObject managerGO = new GameObject("NotificationManager");
                managerGO.AddComponent<NotificationManager>();
                Debug.Log("[NotificationSystemInitializer] Created basic NotificationManager");
            }
            else
            {
                Debug.LogError("[NotificationSystemInitializer] NotificationManager is missing and autoCreateIfMissing is false!");
            }
        }
        else
        {
            Debug.Log("[NotificationSystemInitializer] NotificationManager already exists");
        }
        
        // Destroy this initializer if requested
        if (destroyAfterSetup)
        {
            Destroy(gameObject);
        }
    }
}
