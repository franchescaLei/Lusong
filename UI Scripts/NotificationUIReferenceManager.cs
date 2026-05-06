using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI Reference Manager for NotificationManager
/// Automatically assigns UI references to NotificationManager when scenes load
/// Similar to how UIReferenceManager works for GameManager
/// </summary>
public class NotificationUIReferenceManager : MonoBehaviour
{
    [Header("Notification UI References")]
    [SerializeField] private GameObject notificationPanel;
    [SerializeField] private RawImage notificationRawImage;
    [SerializeField] private CanvasGroup canvasGroup;

    void Start()
    {
        // Automatically assign references to NotificationManager when this script starts
        AssignReferencesToNotificationManager();
    }

    /// <summary>
    /// Assigns all UI references to the NotificationManager
    /// </summary>
    public void AssignReferencesToNotificationManager()
    {
        if (NotificationManager.Instance == null)
        {
            Debug.LogWarning("[NotificationUIReferenceManager] NotificationManager.Instance is null, cannot assign references");
            return;
        }

        Debug.Log("[NotificationUIReferenceManager] Assigning UI references to NotificationManager...");

        // Use the public ReceiveUIReferences method instead of reflection
        NotificationManager.Instance.ReceiveUIReferences(notificationPanel, notificationRawImage, canvasGroup);

        Debug.Log("[NotificationUIReferenceManager] UI references assigned to NotificationManager");
    }

    /// <summary>
    /// Manually trigger reference assignment (can be called from inspector)
    /// </summary>
    [ContextMenu("Assign References to NotificationManager")]
    public void ManualAssignReferences()
    {
        AssignReferencesToNotificationManager();
    }

    /// <summary>
    /// Find and auto-assign references by name/tag
    /// </summary>
    [ContextMenu("Auto-Find References")]
    public void AutoFindReferences()
    {
        Debug.Log("[NotificationUIReferenceManager] Auto-finding notification UI references...");

        // Find notification panel by name
        if (notificationPanel == null)
        {
            var panelGO = GameObject.Find("NotificationPanel");
            if (panelGO != null)
            {
                notificationPanel = panelGO;
                Debug.Log($"[NotificationUIReferenceManager] Found notification panel: {panelGO.name}");
            }
            else
            {
                // Try alternative names
                var altNames = new string[] { "NotificationUI", "Notification", "NotificationScreen", "NotificationCanvas" };
                foreach (var altName in altNames)
                {
                    var altGO = GameObject.Find(altName);
                    if (altGO != null)
                    {
                        notificationPanel = altGO;
                        Debug.Log($"[NotificationUIReferenceManager] Found notification panel with alternative name: {altName}");
                        break;
                    }
                }
            }
        }

        // Find raw image component
        if (notificationRawImage == null && notificationPanel != null)
        {
            notificationRawImage = notificationPanel.GetComponentInChildren<RawImage>();
            if (notificationRawImage != null)
            {
                Debug.Log($"[NotificationUIReferenceManager] Found notification raw image component");
            }
        }

        // Find or create canvas group
        if (canvasGroup == null && notificationPanel != null)
        {
            canvasGroup = notificationPanel.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = notificationPanel.AddComponent<CanvasGroup>();
                Debug.Log($"[NotificationUIReferenceManager] Created canvas group component");
            }
            else
            {
                Debug.Log($"[NotificationUIReferenceManager] Found existing canvas group component");
            }
        }

        Debug.Log($"[NotificationUIReferenceManager] Auto-find completed - Panel: {notificationPanel != null}, RawImage: {notificationRawImage != null}, CanvasGroup: {canvasGroup != null}");
    }
}
