using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Manages notification display for quest unlocks, quest completions, and achievement completions.
/// Handles visual animations, SFX playback, and persistence across save slots.
/// </summary>
public class NotificationManager : MonoBehaviour
{
    public static NotificationManager Instance { get; private set; }

    [Header("Notification UI")]
    [SerializeField] private GameObject notificationPanel;
    [SerializeField] private Image notificationImage;
    [SerializeField] private RawImage notificationRawImage;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Notification Sprites (for Image component)")]
    [SerializeField] private Sprite questUnlockedSprite;
    [SerializeField] private Sprite questCompleteSprite;
    [SerializeField] private Sprite achievementCompleteSprite;

    [Header("Notification Textures (for RawImage component)")]
    [SerializeField] private Texture2D questUnlockedTexture;
    [SerializeField] private Texture2D questCompleteTexture;
    [SerializeField] private Texture2D achievementCompleteTexture;

    [Header("Warning Sprites (for Image component)")]
    [SerializeField] private Sprite throwTrashWarningSprite;
    [SerializeField] private Sprite keepJuvenileWarningSprite;
    [SerializeField] private Sprite destructiveMethodWarningSprite;
    [SerializeField] private Sprite sellIllegalFishWarningSprite;
    [SerializeField] private Sprite overfishWarningSprite;

    [Header("Warning Textures (for RawImage component)")]
    [SerializeField] private Texture2D throwTrashWarningTexture;
    [SerializeField] private Texture2D keepJuvenileWarningTexture;
    [SerializeField] private Texture2D destructiveMethodWarningTexture;
    [SerializeField] private Texture2D sellIllegalFishWarningTexture;
    [SerializeField] private Texture2D overfishWarningTexture;

    [Header("Animation Settings")]
    [SerializeField] private float fadeInDuration = 0.5f;
    [SerializeField] private float displayDuration = 3f;
    [SerializeField] private float warningDisplayDuration = 4.5f; // Longer duration for warnings
    [SerializeField] private float fadeOutDuration = 0.5f;
    [SerializeField] private float pulseScale = 1.1f;
    [SerializeField] private float pulseDuration = 0.3f;

    [Header("SFX Settings")]
    [SerializeField] private string questUnlockSFX = "QuestUnlock";
    [SerializeField] private string questCompleteSFX = "QuestComplete";
    [SerializeField] private string achievementCompleteSFX = "AchievementComplete";
    [SerializeField] private string warningSFX = "Warning";

    // Notification types enum
    public enum NotificationType
    {
        QuestUnlocked,
        QuestComplete,
        AchievementComplete,
        Warning_ThrowTrash,
        Warning_KeepJuvenile,
        Warning_DestructiveMethod,
        Warning_SellIllegalFish,
        Warning_Overfish
    }

    // Save system integration
    private const string NOTIFICATION_PREFIX = "notification_shown_";
    private HashSet<string> shownNotifications = new HashSet<string>();

    // Animation state
    private bool isAnimating = false;
    private Coroutine currentAnimation;
    
    // Slot tracking for notification reloading
    private int lastKnownSlot = -1;

    void Awake()
    {
        // Singleton pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Subscribe to scene load events for UI reference reassignment
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;

        // Initialize UI components
        InitializeUI();
        
        // Load shown notifications for current slot
        LoadShownNotifications();
    }

    void Start()
    {
        // Subscribe to quest and achievement events
        SubscribeToEvents();
        
        // Initialize slot tracking
        lastKnownSlot = GameLoadRequest.SelectedSlot;
    }
    
    void Update()
    {
        // Check if slot has changed and reload notifications if needed
        CheckForSlotChange();
    }

    void OnDestroy()
    {
        // Unsubscribe from events
        UnsubscribeFromEvents();
        
        // Unsubscribe from scene load events
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    #region Initialization

    private void InitializeUI()
    {
        // Ensure notification panel is initially hidden
        if (notificationPanel != null)
        {
            notificationPanel.SetActive(false);
        }

        // Create CanvasGroup if not assigned
        if (canvasGroup == null && notificationPanel != null)
        {
            canvasGroup = notificationPanel.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = notificationPanel.AddComponent<CanvasGroup>();
            }
        }

        // Set initial alpha to 0
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }
    }

    private void LoadShownNotifications()
    {
        shownNotifications.Clear();
        
        // Get current slot prefix
        int currentSlot = GameLoadRequest.SelectedSlot;
        string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
        
        // Load all notification keys for this slot
        string[] allKeys = GetAllNotificationKeys();
        foreach (string key in allKeys)
        {
            if (key.StartsWith(slotPrefix + NOTIFICATION_PREFIX))
            {
                string notificationId = key.Substring(slotPrefix.Length + NOTIFICATION_PREFIX.Length);
                shownNotifications.Add(notificationId);
            }
        }
        
        Debug.Log($"[NotificationManager] Loaded {shownNotifications.Count} shown notifications for slot {currentSlot}");
    }

    private string[] GetAllNotificationKeys()
    {
        // Get all PlayerPrefs keys for the current slot
        List<string> keys = new List<string>();
        int currentSlot = GameLoadRequest.SelectedSlot;
        string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
        
        // Check for ALL notification types (comprehensive list)
        string[] notificationTypes = {
            "quest_unlocked", "quest_complete", "achievement_complete",
            "encounter_unlocked", "fish_caught", "pollution_warning",
            "karma_warning", "bakunawa_warning", "serpent_awakened",
            "new_game_tutorial", "inventory_full", "engine_equipped",
            "collector_deployed", "first_fish_caught", "first_trash_collected",
            "pollution_critical", "karma_critical", "endangered_caught",
            "mutant_caught", "juvenile_caught", "shop_unlocked"
        };
        
        foreach (string type in notificationTypes)
        {
            string key = slotPrefix + NOTIFICATION_PREFIX + type;
            if (PlayerPrefs.HasKey(key))
            {
                keys.Add(key);
            }
        }
        
        // Also check for quest-specific and achievement-specific notifications
        var questIds = new[] { 
            "WhenTheSerpentWakes", "KylaQuest", "ResearcherQuest", "MayorQuest",
            "AndengQuest", "CardingQuest", "JopayQuest", "KulasQuest", "DaluyongQuest"
        };
        var achievementIds = new[] { 
            "pollution_zero_3_days", "karma_zero_3_days", "sell_50_trash", "sell_50_oil",
            "catch_50_fish", "catch_all_species", "use_all_traditional_methods",
            "mercy_catch", "tycoon_of_tides", "use_destructive_methods"
        };
        
        foreach (var questId in questIds)
        {
            string questKey = slotPrefix + NOTIFICATION_PREFIX + "quest_" + questId;
            if (PlayerPrefs.HasKey(questKey))
            {
                keys.Add(questKey);
            }
        }
        
        foreach (var achievementId in achievementIds)
        {
            string achievementKey = slotPrefix + NOTIFICATION_PREFIX + "achievement_" + achievementId;
            if (PlayerPrefs.HasKey(achievementKey))
            {
                keys.Add(achievementKey);
            }
        }
        
        Debug.Log($"[NotificationManager] Found {keys.Count} notification keys for slot {currentSlot}");
        return keys.ToArray();
    }

    #endregion

    #region Slot Change Detection

    /// <summary>
    /// Checks if the current slot has changed and reloads notifications if needed
    /// </summary>
    private void CheckForSlotChange()
    {
        int currentSlot = GameLoadRequest.SelectedSlot;
        
        if (currentSlot != lastKnownSlot)
        {
            Debug.Log($"[NotificationManager] Slot changed from {lastKnownSlot} to {currentSlot} - reloading notifications");
            lastKnownSlot = currentSlot;
            LoadShownNotifications();
        }
    }

    #endregion

    #region Event Subscription

    private void SubscribeToEvents()
    {
        // Subscribe to quest events
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnQuestUnlocked += OnQuestUnlocked;
            QuestManager.Instance.OnQuestCompleted += OnQuestCompleted;
        }
        
        // Subscribe to achievement events
        AchievementTracker.OnAchievementUnlocked += OnAchievementUnlocked;
        
        Debug.Log("[NotificationManager] Event subscription completed");
    }

    private void UnsubscribeFromEvents()
    {
        // Unsubscribe from quest events
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnQuestUnlocked -= OnQuestUnlocked;
            QuestManager.Instance.OnQuestCompleted -= OnQuestCompleted;
        }
        
        // Unsubscribe from achievement events
        AchievementTracker.OnAchievementUnlocked -= OnAchievementUnlocked;
    }

    #endregion

    #region Scene Load Handling

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        // Reassign UI references when any scene loads
        Debug.Log($"[NotificationManager] Scene loaded: {scene.name}, reassigning UI references...");
        ReassignUIReferences();
    }

    /// <summary>
    /// Reassigns UI references that may have been lost during scene loading
    /// </summary>
    private void ReassignUIReferences()
    {
        Debug.Log("[NotificationManager] Reassigning UI references after scene load...");
        
        // Find notification panel by name
        if (notificationPanel == null)
        {
            var panelGO = GameObject.Find("NotificationPanel");
            if (panelGO != null)
            {
                notificationPanel = panelGO;
                Debug.Log($"[NotificationManager] Found notification panel: {panelGO.name}");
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
                        Debug.Log($"[NotificationManager] Found notification panel with alternative name: {altName}");
                        break;
                    }
                }
            }
        }
        
        // Find notification image component
        if (notificationImage == null && notificationPanel != null)
        {
            notificationImage = notificationPanel.GetComponentInChildren<Image>();
            if (notificationImage != null)
            {
                Debug.Log($"[NotificationManager] Found notification image component");
            }
        }
        
        // Find notification raw image component
        if (notificationRawImage == null && notificationPanel != null)
        {
            notificationRawImage = notificationPanel.GetComponentInChildren<RawImage>();
            if (notificationRawImage != null)
            {
                Debug.Log($"[NotificationManager] Found notification raw image component");
            }
        }
        
        // Find or create canvas group
        if (canvasGroup == null && notificationPanel != null)
        {
            canvasGroup = notificationPanel.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = notificationPanel.AddComponent<CanvasGroup>();
                Debug.Log($"[NotificationManager] Created canvas group component");
            }
            else
            {
                Debug.Log($"[NotificationManager] Found existing canvas group component");
            }
        }
        
        // Reinitialize UI after finding components
        if (notificationPanel != null)
        {
            InitializeUI();
        }
        
        Debug.Log($"[NotificationManager] UI references reassigned - Panel: {notificationPanel != null}, Image: {notificationImage != null}, RawImage: {notificationRawImage != null}, CanvasGroup: {canvasGroup != null}");
    }

    #endregion

    #region Public API

    /// <summary>
    /// Shows a notification of the specified type
    /// </summary>
    /// <param name="type">The type of notification to show</param>
    /// <param name="notificationId">Optional unique ID for this notification (for persistence)</param>
    public void ShowNotification(NotificationType type, string notificationId = null)
    {
        // Generate notification ID if not provided
        if (string.IsNullOrEmpty(notificationId))
        {
            notificationId = GenerateNotificationId(type);
        }

        // Check if this notification has already been shown
        if (HasNotificationBeenShown(notificationId))
        {
            Debug.Log($"[NotificationManager] Notification {notificationId} already shown - skipping");
            return;
        }

        // Stop any current animation
        if (currentAnimation != null)
        {
            StopCoroutine(currentAnimation);
        }

        // Start the notification animation
        currentAnimation = StartCoroutine(ShowNotificationCoroutine(type, notificationId));
    }

    /// <summary>
    /// Checks if a notification has already been shown for the current slot
    /// </summary>
    /// <param name="notificationId">The notification ID to check</param>
    /// <returns>True if the notification has been shown</returns>
    public bool HasNotificationBeenShown(string notificationId)
    {
        return shownNotifications.Contains(notificationId);
    }

    /// <summary>
    /// Manually brings the notification panel to the front
    /// Useful for debugging or ensuring visibility
    /// </summary>
    public void ForceBringToFront()
    {
        BringToFront();
    }

    /// <summary>
    /// Manually trigger UI reference reassignment
    /// Useful for debugging or when UI references are lost
    /// </summary>
    [ContextMenu("Reassign UI References")]
    public void ManualReassignUIReferences()
    {
        Debug.Log("[NotificationManager] Manually reassigning UI references...");
        ReassignUIReferences();
    }

    /// <summary>
    /// Reloads shown notifications for the current slot
    /// Call this when switching between save slots
    /// </summary>
    public void ReloadShownNotifications()
    {
        Debug.Log("[NotificationManager] Reloading shown notifications for current slot...");
        LoadShownNotifications();
    }

    /// <summary>
    /// Forces reload of notifications for a specific slot
    /// Useful when manually switching slots
    /// </summary>
    /// <param name="slot">The slot to load notifications for</param>
    public void ReloadShownNotificationsForSlot(int slot)
    {
        Debug.Log($"[NotificationManager] Forcing reload of notifications for slot {slot}...");
        
        // Temporarily set the slot
        int originalSlot = GameLoadRequest.SelectedSlot;
        GameLoadRequest.SetSelectedSlot(slot);
        
        // Load notifications for the new slot
        LoadShownNotifications();
        
        // Update our tracking
        lastKnownSlot = slot;
        
        Debug.Log($"[NotificationManager] Loaded notifications for slot {slot}, original slot was {originalSlot}");
    }

    /// <summary>
    /// Receives UI references from NotificationUIReferenceManager
    /// Called by the UI Reference Manager to assign references
    /// </summary>
    public void ReceiveUIReferences(GameObject panel, RawImage rawImage, CanvasGroup canvas)
    {
        Debug.Log("[NotificationManager] Receiving UI references from NotificationUIReferenceManager...");
        
        if (panel != null)
        {
            notificationPanel = panel;
            Debug.Log($"[NotificationManager] Received notification panel: {panel.name}");
        }
        
        if (rawImage != null)
        {
            notificationRawImage = rawImage;
            Debug.Log($"[NotificationManager] Received notification raw image: {rawImage.name}");
        }
        
        if (canvas != null)
        {
            canvasGroup = canvas;
            Debug.Log($"[NotificationManager] Received canvas group: {canvas.name}");
        }
        
        // Reinitialize UI after receiving references
        if (notificationPanel != null)
        {
            InitializeUI();
        }
        
        Debug.Log($"[NotificationManager] UI references received and initialized");
    }

    /// <summary>
    /// Marks a notification as shown for the current slot
    /// </summary>
    /// <param name="notificationId">The notification ID to mark as shown</param>
    private void MarkNotificationAsShown(string notificationId)
    {
        shownNotifications.Add(notificationId);
        
        // Save to PlayerPrefs
        int currentSlot = GameLoadRequest.SelectedSlot;
        string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
        string key = slotPrefix + NOTIFICATION_PREFIX + notificationId;
        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
        
        Debug.Log($"[NotificationManager] Marked notification {notificationId} as shown for slot {currentSlot}");
    }

    #endregion

    #region Notification Display

    private IEnumerator ShowNotificationCoroutine(NotificationType type, string notificationId)
    {
        isAnimating = true;

        // Set the appropriate sprite or texture
        SetNotificationVisual(type);

        // Show the panel and ensure it's on top
        if (notificationPanel != null)
        {
            notificationPanel.SetActive(true);
            BringToFront();
        }

        // Play SFX
        PlaySFXForType(type);

        // Fade in
        yield return StartCoroutine(FadeIn());

        // Pulse effect
        yield return StartCoroutine(PulseEffect());

        // Wait for display duration - use longer duration for warnings
        float durationToUse = IsWarningType(type) ? warningDisplayDuration : displayDuration;
        yield return new WaitForSeconds(durationToUse);

        // Fade out
        yield return StartCoroutine(FadeOut());

        // Hide the panel
        if (notificationPanel != null)
        {
            notificationPanel.SetActive(false);
        }

        // Mark as shown
        MarkNotificationAsShown(notificationId);

        isAnimating = false;
        currentAnimation = null;
    }

    private IEnumerator FadeIn()
    {
        if (canvasGroup == null) yield break;

        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }

    private IEnumerator FadeOut()
    {
        if (canvasGroup == null) yield break;

        float elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeOutDuration);
            yield return null;
        }
        canvasGroup.alpha = 0f;
    }

    private IEnumerator PulseEffect()
    {
        if (notificationPanel == null) yield break;

        Transform panelTransform = notificationPanel.transform;
        Vector3 originalScale = panelTransform.localScale;
        Vector3 pulseScaleVector = originalScale * pulseScale;

        // Scale up
        float elapsed = 0f;
        while (elapsed < pulseDuration / 2f)
        {
            elapsed += Time.deltaTime;
            panelTransform.localScale = Vector3.Lerp(originalScale, pulseScaleVector, elapsed / (pulseDuration / 2f));
            yield return null;
        }

        // Scale down
        elapsed = 0f;
        while (elapsed < pulseDuration / 2f)
        {
            elapsed += Time.deltaTime;
            panelTransform.localScale = Vector3.Lerp(pulseScaleVector, originalScale, elapsed / (pulseDuration / 2f));
            yield return null;
        }

        panelTransform.localScale = originalScale;
    }

    #endregion

    #region Helper Methods

    private void BringToFront()
    {
        if (notificationPanel == null) return;

        // Method 1: Set as last sibling (most common approach)
        notificationPanel.transform.SetAsLastSibling();

        // Method 2: Set Canvas sorting order if available
        Canvas canvas = notificationPanel.GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            // Ensure the canvas has a high sorting order
            if (canvas.sortingOrder < 1000)
            {
                canvas.sortingOrder = 1000;
            }
        }

        // Method 3: Set CanvasGroup sorting order if available
        CanvasGroup canvasGroup = notificationPanel.GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            // Ensure the canvas group is on top
            Canvas parentCanvas = canvasGroup.GetComponentInParent<Canvas>();
            if (parentCanvas != null)
            {
                parentCanvas.overrideSorting = true;
                parentCanvas.sortingOrder = 1000;
            }
        }

        Debug.Log("[NotificationManager] Notification panel brought to front");
    }

    private void SetNotificationVisual(NotificationType type)
    {
        // Try RawImage first (preferred for textures)
        if (notificationRawImage != null)
        {
            Texture2D texture = GetTextureForType(type);
            if (texture != null)
            {
                notificationRawImage.texture = texture;
                return;
            }
        }
        
        // Fallback to Image component (for sprites)
        if (notificationImage != null)
        {
            Sprite sprite = GetSpriteForType(type);
            if (sprite != null)
            {
                notificationImage.sprite = sprite;
            }
        }
    }

    private Sprite GetSpriteForType(NotificationType type)
    {
        switch (type)
        {
            case NotificationType.QuestUnlocked:
                return questUnlockedSprite;
            case NotificationType.QuestComplete:
                return questCompleteSprite;
            case NotificationType.AchievementComplete:
                return achievementCompleteSprite;
            case NotificationType.Warning_ThrowTrash:
                return throwTrashWarningSprite;
            case NotificationType.Warning_KeepJuvenile:
                return keepJuvenileWarningSprite;
            case NotificationType.Warning_DestructiveMethod:
                return destructiveMethodWarningSprite;
            case NotificationType.Warning_SellIllegalFish:
                return sellIllegalFishWarningSprite;
            case NotificationType.Warning_Overfish:
                return overfishWarningSprite;
            default:
                return null;
        }
    }

    private Texture2D GetTextureForType(NotificationType type)
    {
        switch (type)
        {
            case NotificationType.QuestUnlocked:
                return questUnlockedTexture;
            case NotificationType.QuestComplete:
                return questCompleteTexture;
            case NotificationType.AchievementComplete:
                return achievementCompleteTexture;
            case NotificationType.Warning_ThrowTrash:
                return throwTrashWarningTexture;
            case NotificationType.Warning_KeepJuvenile:
                return keepJuvenileWarningTexture;
            case NotificationType.Warning_DestructiveMethod:
                return destructiveMethodWarningTexture;
            case NotificationType.Warning_SellIllegalFish:
                return sellIllegalFishWarningTexture;
            case NotificationType.Warning_Overfish:
                return overfishWarningTexture;
            default:
                return null;
        }
    }

    private void PlaySFXForType(NotificationType type)
    {
        string sfxName = GetSFXNameForType(type);
        if (!string.IsNullOrEmpty(sfxName))
        {
            if (SoundEffectsManager.Instance != null)
            {
                SoundEffectsManager.Instance.PlaySoundEffect(sfxName);
            }
            else if (SoundManager.Instance != null)
            {
                // Fallback to SoundManager if SoundEffectsManager is not available
                Debug.LogWarning($"[NotificationManager] SoundEffectsManager not available, using SoundManager for {sfxName}");
            }
        }
    }

    private string GetSFXNameForType(NotificationType type)
    {
        switch (type)
        {
            case NotificationType.QuestUnlocked:
                return questUnlockSFX;
            case NotificationType.QuestComplete:
                return questCompleteSFX;
            case NotificationType.AchievementComplete:
                return achievementCompleteSFX;
            case NotificationType.Warning_ThrowTrash:
            case NotificationType.Warning_KeepJuvenile:
            case NotificationType.Warning_DestructiveMethod:
            case NotificationType.Warning_SellIllegalFish:
            case NotificationType.Warning_Overfish:
                return warningSFX;
            default:
                return null;
        }
    }

    /// <summary>
    /// Helper method to check if a notification type is a warning
    /// </summary>
    private bool IsWarningType(NotificationType type)
    {
        return type == NotificationType.Warning_ThrowTrash ||
               type == NotificationType.Warning_KeepJuvenile ||
               type == NotificationType.Warning_DestructiveMethod ||
               type == NotificationType.Warning_SellIllegalFish ||
               type == NotificationType.Warning_Overfish;
    }

    private string GenerateNotificationId(NotificationType type)
    {
        return type.ToString().ToLower();
    }

    #endregion

    #region Event Handlers (to be connected to actual events)

    // These methods will be called by the actual quest and achievement systems
    public void OnQuestUnlocked(string questId)
    {
        ShowNotification(NotificationType.QuestUnlocked, $"quest_unlocked_{questId}");
    }

    public void OnQuestCompleted(string questId)
    {
        ShowNotification(NotificationType.QuestComplete, $"quest_complete_{questId}");
    }

    public void OnAchievementUnlocked(string achievementId)
    {
        ShowNotification(NotificationType.AchievementComplete, $"achievement_complete_{achievementId}");
    }

    #endregion

    #region Debug Methods

    [ContextMenu("Test Quest Unlocked Notification")]
    public void TestQuestUnlocked()
    {
        ShowNotification(NotificationType.QuestUnlocked, "test_quest_unlocked");
    }

    [ContextMenu("Test Quest Complete Notification")]
    public void TestQuestComplete()
    {
        ShowNotification(NotificationType.QuestComplete, "test_quest_complete");
    }

    [ContextMenu("Test Achievement Complete Notification")]
    public void TestAchievementComplete()
    {
        ShowNotification(NotificationType.AchievementComplete, "test_achievement_complete");
    }

    [ContextMenu("Test Throw Trash Warning")]
    public void TestThrowTrashWarning()
    {
        ShowNotification(NotificationType.Warning_ThrowTrash, "test_warning_throwtrash");
    }

    [ContextMenu("Test Keep Juvenile Warning")]
    public void TestKeepJuvenileWarning()
    {
        ShowNotification(NotificationType.Warning_KeepJuvenile, "test_warning_keepjuvenile");
    }

    [ContextMenu("Test Destructive Method Warning")]
    public void TestDestructiveMethodWarning()
    {
        ShowNotification(NotificationType.Warning_DestructiveMethod, "test_warning_destructivemethod");
    }

    [ContextMenu("Test Sell Illegal Fish Warning")]
    public void TestSellIllegalFishWarning()
    {
        ShowNotification(NotificationType.Warning_SellIllegalFish, "test_warning_sellillegalfish");
    }

    [ContextMenu("Test Overfish Warning")]
    public void TestOverfishWarning()
    {
        ShowNotification(NotificationType.Warning_Overfish, "test_warning_overfish");
    }

    [ContextMenu("Clear All Shown Notifications")]
    public void ClearAllShownNotifications()
    {
        shownNotifications.Clear();
        
        // Clear from PlayerPrefs
        int currentSlot = GameLoadRequest.SelectedSlot;
        string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
        
        string[] keys = GetAllNotificationKeys();
        foreach (string key in keys)
        {
            PlayerPrefs.DeleteKey(key);
        }
        PlayerPrefs.Save();
        
        Debug.Log($"[NotificationManager] Cleared all shown notifications for slot {currentSlot}");
    }

    [ContextMenu("Force Bring Panel to Front")]
    public void DebugBringToFront()
    {
        if (notificationPanel != null)
        {
            notificationPanel.SetActive(true);
            BringToFront();
            Debug.Log("[NotificationManager] Manually brought notification panel to front");
        }
        else
        {
            Debug.LogWarning("[NotificationManager] Notification panel is not assigned!");
        }
    }

    [ContextMenu("Debug Notification State")]
    public void DebugNotificationState()
    {
        int currentSlot = GameLoadRequest.SelectedSlot;
        Debug.Log($"[NotificationManager] === NOTIFICATION DEBUG STATE ===");
        Debug.Log($"[NotificationManager] Current Slot: {currentSlot}");
        Debug.Log($"[NotificationManager] Last Known Slot: {lastKnownSlot}");
        Debug.Log($"[NotificationManager] Shown Notifications Count: {shownNotifications.Count}");
        
        if (shownNotifications.Count > 0)
        {
            Debug.Log($"[NotificationManager] Shown Notifications:");
            foreach (var notification in shownNotifications)
            {
                Debug.Log($"[NotificationManager]   - {notification}");
            }
        }
        
        // Show some example keys that should exist
        string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
        string[] testKeys = { "quest_unlocked", "achievement_complete", "pollution_warning" };
        foreach (var key in testKeys)
        {
            string fullKey = slotPrefix + NOTIFICATION_PREFIX + key;
            bool exists = PlayerPrefs.HasKey(fullKey);
            Debug.Log($"[NotificationManager] Key '{fullKey}': {(exists ? "EXISTS" : "MISSING")}");
        }
    }

    #endregion
}
