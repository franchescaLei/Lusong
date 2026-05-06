using UnityEngine;
using UnityEngine.UI;
using TMPro; // For TextMeshPro UI
using System.Collections; // For IEnumerator
using SaveSystem;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("UI Panels")]
    public GameObject gameplayUI;   // joystick, hearts, clock, etc.
    public GameObject deathScreen;  // already exists
    [Header("Dock Camera Parenting (exact lock)")]
    public bool parentCameraToAnchor = true;
    [Header("Trash Data Pool")]
    public FishData[] possibleTrash;   // assign in inspector
    [Header("Oil Data Pool")]
    public FishData[] possibleOil;     // assign in inspector
    [Header("Fish Data Pool")]
    public FishData[] possibleFish;    // assign in inspector
    public FishingMinigameUI fishingMinigameUI; // drag reference in Inspector
    public TrashCollectionMinigameUI trashMinigameUI; // drag reference in Inspector
    public OilCollectionMinigameUI oilMinigameUI; // drag reference in Inspector
    public CollectorUI collectorUI; // drag reference in Inspector
    public GameplayUIButtons gameplayUIButtons;
    Transform _savedCamParent;
    Vector3 _savedCamPos, _savedCamScale;
    Quaternion _savedCamRot;

    // used only if we run the fallback (no CameraFollowSimple on the camera)
    bool _savedOrtho;
    float _savedOrthoSize;
    bool _usedFallbackCameraLock = false;
    [Header("Dock Camera Transition")]
    [Tooltip("Seconds it takes for the camera to glide to the dock anchor.")]
    public float dockCamMoveSeconds = 0.6f;
    [HideInInspector] public int lastEndangeredSpawnDay = -999; // long ago by default

    [Header("Fishing UI")]
    public GameObject surveyButton;
    public GameObject fishingUIPanel;
    public TMPro.TextMeshProUGUI stockText;
    public TMP_Text fishingDayText;
    public TMP_Text fishingClockText;

    [Header("Trash UI (new)")]
    public GameObject trashUIPanel;          // assign in Inspector
    public TMPro.TextMeshProUGUI trashStockText; // for showing trash stock level
    public TMP_Text trashDayText;            // optional mirror
    public TMP_Text trashClockText;          // optional mirror

    [Header("Oil UI (new)")]
    public GameObject oilUIPanel;            // assign in Inspector
    public TMPro.TextMeshProUGUI oilStockText; // for showing oil stock level
    public TMP_Text oilDayText;              // optional mirror
    public TMP_Text oilClockText;            // optional mirror

    [Header("Collector UI (unified)")]
    public GameObject collectorUIPanel; // assign your CollectorUI panel here (works for both trash and oil)

    [Header("Dock View Options")]
    public bool dockUseOrthographic = true;
    public float dockOrthoSize = 10f;

    // Optional: list any extra camera controllers you want disabled while docked
    // e.g., your cameraControl script, CinemachineBrain, etc.
    [Tooltip("Extra camera scripts to disable during docking (e.g., cameraControl, CinemachineBrain).")]
    public Behaviour[] extraCameraControllers;

    // GameManager.cs
    [Header("Docking UI")]
    public GameObject dockButton;        // Show when in DockArea trigger
    public RectTransform uiParent;       // Assign your main Canvas (or a container under it)
    [HideInInspector] public DockArea currentDock;


    // Runtime: the UI instance spawned per island
    private GameObject activeIslandUI;

    // Keep track of current fishing spot
    [HideInInspector] public FishingSpot currentSpot;

    // NEW: Track current trash spot (non-breaking addition)
    [HideInInspector] public TrashSpot currentTrashSpot;
    
    // NEW: Track current oil spot (non-breaking addition)
    [HideInInspector] public OilSpot currentOilSpot;
    
    // NEW: Track current collector (unified for both trash and oil)
    [HideInInspector] public CollectorInstance currentCollector;

    [Header("Player")]
    public GameObject player;           // assign your Player prefab/object
    public Transform playerSpawnPoint;

    [Header("World State")]
    public int currentDay = 1;
    [Range(0f, 1f)] public float timeOfDay = 0f; // 0–1 fraction of the day
    public float dayDurationInSeconds = 900f; // Real-time seconds per day

    [Header("Environmental Stats")]
    [Range(0f, 100f)] public float pollutionLevel = 10f;
    public float pollutionIncreaseRate = 0.5f;

    [Range(-100f, 100f)] public float karmaLevel = 0f;

    [Header("Lighting")]
    public Light sunLight;
    public Light moonLight;
    public Gradient sunColor;
    public Gradient moonColor;
    public AnimationCurve sunIntensity;
    public AnimationCurve moonIntensity;
    public float nightStart = 0.75f;
    public float nightEnd = 0.25f;

    [Header("Skybox Settings")]
    [SerializeField] private Texture2D skyboxNight;
    [SerializeField] private Texture2D skyboxSunrise;
    [SerializeField] private Texture2D skyboxDay;
    [SerializeField] private Texture2D skyboxSunset;

    [SerializeField] private Gradient gradientNightToSunrise;
    [SerializeField] private Gradient gradientSunriseToDay;
    [SerializeField] private Gradient gradientDayToSunset;
    [SerializeField] private Gradient gradientSunsetToNight;

    [SerializeField] private Material blendedSkybox; // Material that handles the texture blending

    [Header("UI References")]
    public TMP_Text dayText;    // Example: "Sunday, Day 1"
    public TMP_Text clockText;  // Example: "14:32"

    [Header("Island UI (optional)")]
    public TMP_Text islandDayText;

    [Header("Sound System (Optional)")]
    [Tooltip("Assign SoundManager for automatic sound system integration")]
    public SoundManager soundManager;
    [Tooltip("Assign IslandMusicController for island-specific music")]
    public IslandMusicController islandMusicController;
    [Tooltip("Assign TimeBasedMusicController for day/night music")]
    public TimeBasedMusicController timeBasedMusicController;
    public TMP_Text islandClockText;

    // True while an island dock UI is currently open (player is docked in UI)
    public bool IsInDockView { get; private set; } = false;
    
    // True when the death screen is active and should not be closable except by proper buttons
    public bool IsDeathScreenActive { get; private set; } = false;
    

    [Header("Player Health")]
    public int maxLives = 3;
    public int currentLives;
    public GameObject[] heartIcons; // assign heart UI objects here

    private float dayTimer;
    private string[] daysOfWeek =
        { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };

    [Header("Camera")]
    public CameraFollowSimple cameraFollow;
    public float surveyTopDownHeight = 30f;
    public float surveyTopDownOrthoSize = 12f;
    public bool surveyUseOrthographic = true;
    
    [Header("Pollution System")]
    public PollutionHUDBinder pollutionHUDBinder;
    public GameManagerPollutionSource pollutionSource;
    public GameObject pollutionMeterUI;
    public PollutionMeterUnlockListener pollutionUnlockListener;
    
    [Header("Karma System")]
    public KarmaHUDBinder karmaHUDBinder;
    public GameManagerKarmaSource karmaSource;
    public GameObject karmaMeterUI;
    public KarmaMeterUnlockListener karmaUnlockListener;

    // NEW: Unified survey mode (keeps fishing path as default)
    public enum SurveyMode { None, Fishing, Trash, Oil, Collector }
    private SurveyMode currentSurveyMode = SurveyMode.None;

    void Awake()
    {
        // Ensure we have a proper instance setup
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // Initialize all UI elements and systems
        InitializeGameManager();
    }

    void Start()
    {
        // Subscribe to scene loading to reassign UI references
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        
        // Ensure IslandMusicController reference is set
        if (islandMusicController == null)
        {
            islandMusicController = FindObjectOfType<IslandMusicController>();
            Debug.Log($"[GameManager] Start() - Found IslandMusicController: {islandMusicController != null}");
        }
    }

    void OnDestroy()
    {
        // Unsubscribe from scene loading
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        // When MainScene loads, reassign UI references
        if (scene.name == "MainScene" || scene.name == "Game")
        {
            Debug.Log("[GameManager] MainScene loaded, reassigning UI references...");
            
            // CRITICAL: Clear death screen state when loading any game scene
            IsDeathScreenActive = false;
            if (deathScreen != null)
            {
                deathScreen.SetActive(false);
                Debug.Log("[GameManager] Death screen state cleared on scene load");
            }
            
            // Stop and destroy any main menu music that might still be playing
            if (MainMenuAudioManager.Instance != null)
            {
                MainMenuAudioManager.Instance.StopAndDestroy();
                Debug.Log("[GameManager] Stopped and destroyed main menu audio manager on scene load");
            }
            
            // Transfer sound effects data from main menu to gameplay scene
            TransferSoundEffectsData();
            
            ReassignUIReferences();
        }
    }
    // --- Active Island UI helpers (public wrappers) ---
    public void RegisterActiveIslandUI(GameObject ui)
    {
        Debug.Log($"[GameManager] RegisterActiveIslandUI called with: {ui?.name ?? "NULL"}");
        Debug.Log($"[GameManager] Current activeIslandUI: {activeIslandUI?.name ?? "NULL"}");
        Debug.Log($"[GameManager] Is this the death screen? {ui == deathScreen}");
        
        // CRITICAL: Never allow death screen to be registered as island UI
        if (ui == deathScreen)
        {
            Debug.LogError("[GameManager] CRITICAL: Attempted to register death screen as island UI! This should never happen!");
            return;
        }
        
        // If you ever need to replace an existing one, destroy it first
        if (activeIslandUI && activeIslandUI != ui)
        {
            Debug.Log($"[GameManager] Destroying previous island UI: {activeIslandUI.name}");
            Destroy(activeIslandUI);
        }

        activeIslandUI = ui;
        Debug.Log($"[GameManager] activeIslandUI set to: {activeIslandUI?.name ?? "NULL"}");
    }

    public GameObject GetActiveIslandUI() => activeIslandUI;

    void InitializeGameManager()
    {
        Debug.Log("[GameManager] Initializing GameManager...");
        
        UpdateSkyboxContinuous();

        // Initialize camera follow
        if (cameraFollow == null && Camera.main != null)
            cameraFollow = Camera.main.GetComponent<CameraFollowSimple>();
        
        if (cameraFollow == null)
        {
#if UNITY_2023_1_OR_NEWER
            cameraFollow = FindFirstObjectByType<CameraFollowSimple>(FindObjectsInactive.Include);
#else
            cameraFollow = FindObjectOfType<CameraFollowSimple>(true);
#endif
            if (!cameraFollow)
                Debug.LogWarning("[GameManager] No CameraFollowSimple found. Dock camera will use direct transform lock only.");
        }

		// Initialize UI panels
        if (surveyButton) surveyButton.SetActive(false);
        if (fishingUIPanel) fishingUIPanel.SetActive(false);
        if (trashUIPanel) trashUIPanel.SetActive(false);
        if (oilUIPanel) oilUIPanel.SetActive(false);
        if (collectorUIPanel) collectorUIPanel.SetActive(false);

		// Ensure survey button has the correct click handler
		ConfigureSurveyButton();

		// Ensure dock button has the correct click handler
		ConfigureDockButton();
		

        if (gameplayUI != null) gameplayUI.SetActive(true);
        SafeHideDeathScreen();

        // Force hide dock button on start
        if (dockButton) dockButton.SetActive(false);

        // Initialize lives
        if (currentLives <= 0) // Only set if not already loaded from save
            currentLives = maxLives;
        UpdateHeartsUI();

        // Initialize with blended skybox
        if (blendedSkybox != null)
        {
            RenderSettings.skybox = blendedSkybox;
        }

        // Ensure time scale is normal
        Time.timeScale = 1f;

        Debug.Log($"[GameManager] GameManager initialized - Day: {currentDay}, Time: {timeOfDay}, Lives: {currentLives}");
    }

    /// <summary>
    /// Called after loading save data to ensure everything is properly restored
    /// </summary>
    public void OnSaveDataLoaded()
    {
        Debug.Log("[GameManager] Save data loaded, restoring game state...");
        
        // Ensure time scale is normal
        Time.timeScale = 1f;
        
        // Re-find UI references if they're missing (but don't force it)
        if (gameplayUI == null || player == null || dayText == null)
        {
            Debug.Log("[GameManager] Some references missing, attempting to reassign...");
            ReassignUIReferences();
        }
        
        // Just ensure basic UI state - let the normal Update loop handle the rest
        if (gameplayUI != null) gameplayUI.SetActive(true);
        SafeHideDeathScreen();
        
        // Force lighting and skybox update to match restored timeOfDay
        Debug.Log($"[GameManager] Forcing lighting update for timeOfDay: {timeOfDay}");
        UpdateLighting();
        UpdateSkyboxContinuous();
        
        // Force fog update to match restored time and pollution
        var fogController = FindFirstObjectByType<FogController>();
        if (fogController != null)
        {
            fogController.RefreshFog();
            Debug.Log("[GameManager] Fog updated after save load");
        }
        
        Debug.Log($"[GameManager] Game state restored - Day: {currentDay}, Time: {timeOfDay}, Lives: {currentLives}, Coins: {(PlayerCoinsManager.Instance != null ? PlayerCoinsManager.Instance.Coins : 0)}");
    }

    /// <summary>
    /// CRITICAL: Reset GameManager to default values for new game
    /// This prevents contamination from previous gameplay sessions
    /// </summary>
    public void ResetToDefaultValues()
    {
        Debug.Log("[GameManager] Resetting GameManager to default values for new game...");
        
        // Reset all game state to default values
        currentDay = 1;
        timeOfDay = 4.5f / 24f; // 04:30 AM
        dayDurationInSeconds = 600f;
        pollutionLevel = 60f;
        pollutionIncreaseRate = 10f;
        karmaLevel = 50f;
        currentLives = 3;
        maxLives = 3;
        lastEndangeredSpawnDay = -999;
        
        // Reset player position and rotation
        if (player != null)
        {
            // Set specific starting position and rotation for new game
            player.transform.position = new Vector3(-174.9898f, 3.6f, -302.3754f);
            player.transform.rotation = Quaternion.Euler(0f, 195f, 0f);
        }
        
        // Reset UI state
        if (gameplayUI != null) gameplayUI.SetActive(true);
        
        // CRITICAL: Clear death screen state completely
        IsDeathScreenActive = false;
        if (deathScreen != null)
            deathScreen.SetActive(false);
        SafeHideDeathScreen();
        
        if (dockButton != null) dockButton.SetActive(false);
        if (surveyButton != null) surveyButton.SetActive(false);
        
        // Reset time scale
        Time.timeScale = 1f;
        
        // Update UI elements
        UpdateHeartsUI();
        UpdateLighting();
        UpdateSkyboxContinuous();
        
        // Reset coins to 0
        if (PlayerCoinsManager.Instance != null)
        {
            PlayerCoinsManager.Instance.SetCoins(0);
        }
        
        // CRITICAL: Clear ALL quest flags and story progression
        ClearAllQuestAndStoryData();
        
        // CRITICAL: Clear ALL achievements
        ClearAllAchievements();
        
        // CRITICAL: Clear ALL fishdex data
        ClearAllFishdexData();
        
        // CRITICAL: Clear ALL encounters
        ClearAllEncounters();
        
        // CRITICAL: Clear ALL collectors
        ClearAllCollectors();
        
        Debug.Log("[GameManager] GameManager reset to default values - Day: 1, Time: 04:30, Lives: 3, Coins: 0, Pollution: 60%, Karma: 50");
    }

    /// <summary>
    /// Clear all quest flags and story progression data
    /// </summary>
    private void ClearAllQuestAndStoryData()
    {
        Debug.Log("[GameManager] Clearing all quest flags and story progression data...");
        
        try
        {
            // Clear QuestManager data
            var questManager = QuestManager.Instance;
            if (questManager != null)
            {
                questManager.ResetAll(silent: true);
                Debug.Log("[GameManager] Cleared QuestManager data");
            }
            
            // Clear QuestProgressTracker data
            QuestProgressTracker.ClearAllProgress();
            Debug.Log("[GameManager] Cleared QuestProgressTracker data");
            
            // Clear NPC meeting data
            var npcBridge = NPCDataBridge.Instance;
            if (npcBridge != null)
            {
                // Clear all NPC meeting flags
                var knownNPCs = new[] { "Mayor", "Andeng", "Carding", "Jopay", "Kulas", "Kyla", "Researcher" };
                foreach (var npc in knownNPCs)
                {
                    QuestProgressTracker.SetBool($"FirstMeet_{npc}IntroDone", false);
                }
                Debug.Log("[GameManager] Cleared NPC meeting data");
            }
            
            // Clear all global flags
            var knownGlobalFlags = new[]
            {
                "PollutionMeterUnlocked", "KarmaMeterUnlocked",
                "BakunawaSeen10", "BakunawaSeen20", "BakunawaSeen30", "BakunawaSeen40", "BakunawaSeen50",
                "BakunawaSeen60", "BakunawaSeen70", "BakunawaSeen80", "BakunawaSeen90", "BakunawaSeen100"
            };
            
            foreach (var flag in knownGlobalFlags)
            {
                QuestProgressTracker.SetBool(flag, false);
            }
            Debug.Log("[GameManager] Cleared all global flags");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[GameManager] Error clearing quest and story data: {e.Message}");
        }
    }

    /// <summary>
    /// Clear all achievements
    /// </summary>
    private void ClearAllAchievements()
    {
        Debug.Log("[GameManager] Clearing all achievements...");
        
        try
        {
            var achievementIntegration = AchievementIntegration.Instance;
            if (achievementIntegration != null)
            {
                // Use reflection to clear achievements
                var clearMethod = typeof(AchievementIntegration).GetMethod("ClearAllAchievements", 
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (clearMethod != null)
                {
                    clearMethod.Invoke(achievementIntegration, null);
                    Debug.Log("[GameManager] Cleared all achievements");
                }
                else
                {
                    Debug.LogWarning("[GameManager] Could not find ClearAllAchievements method");
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[GameManager] Error clearing achievements: {e.Message}");
        }
    }

    /// <summary>
    /// Clear all fishdex data
    /// </summary>
    private void ClearAllFishdexData()
    {
        Debug.Log("[GameManager] Clearing all fishdex data...");
        
        try
        {
            // Clear FishdexTracker data
            var clearMethod = typeof(FishdexTracker).GetMethod("ClearAllCaughtFish", 
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (clearMethod != null)
            {
                clearMethod.Invoke(null, null);
                Debug.Log("[GameManager] Cleared all fishdex data");
            }
            else
            {
                Debug.LogWarning("[GameManager] Could not find ClearAllCaughtFish method");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[GameManager] Error clearing fishdex data: {e.Message}");
        }
    }

    /// <summary>
    /// Clear all encounters
    /// </summary>
    private void ClearAllEncounters()
    {
        Debug.Log("[GameManager] Clearing all encounters...");
        
        try
        {
            var knownEncounters = new[] { "Shokoy", "Sirena", "Berberoka", "Bakunawa" };
            foreach (var encounter in knownEncounters)
            {
                EncounterTracker.Clear(encounter);
            }
            Debug.Log("[GameManager] Cleared all encounters");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[GameManager] Error clearing encounters: {e.Message}");
        }
    }

    /// <summary>
    /// Clear all deployed collectors
    /// </summary>
    private void ClearAllCollectors()
    {
        Debug.Log("[GameManager] Clearing all deployed collectors...");
        
        try
        {
            var collectorDeployer = FindFirstObjectByType<CollectorDeployer>();
            if (collectorDeployer != null)
            {
                collectorDeployer.ClearAllDeployedCollectors();
                Debug.Log("[GameManager] Cleared all deployed collectors");
            }
            else
            {
                Debug.LogWarning("[GameManager] CollectorDeployer not found - cannot clear collectors");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[GameManager] Error clearing collectors: {e.Message}");
        }
    }


    /// <summary>
    /// Reassigns death screen button events after scene loading
    /// </summary>
    private void ReassignDeathScreenButtons()
    {
        if (deathScreen == null) return;
        
        Debug.Log("[GameManager] Reassigning death screen button events...");
        
        // Find the DeathScreenHandler component
        var deathScreenHandler = deathScreen.GetComponent<DeathScreenHandler>();
        if (deathScreenHandler == null)
        {
            // Try to find it in children
            deathScreenHandler = deathScreen.GetComponentInChildren<DeathScreenHandler>();
        }
        
        if (deathScreenHandler != null)
        {
            Debug.Log("[GameManager] Found DeathScreenHandler, reassigning button events");
            
            // Find buttons by name and reassign their click events
            var loadLastSaveButton = FindButtonInChildren(deathScreen, "LoadLastSaveButton");
            var mainMenuButton = FindButtonInChildren(deathScreen, "MainMenuButton");
            var restartGameButton = FindButtonInChildren(deathScreen, "RestartGameButton");
            
            if (loadLastSaveButton != null)
            {
                loadLastSaveButton.onClick.RemoveAllListeners();
                loadLastSaveButton.onClick.AddListener(deathScreenHandler.OnLoadLastSaveClicked);
                Debug.Log("[GameManager] Reassigned Load Last Save button");
            }
            
            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveAllListeners();
                mainMenuButton.onClick.AddListener(deathScreenHandler.OnMainMenuClicked);
                Debug.Log("[GameManager] Reassigned Main Menu button");
            }
            
            if (restartGameButton != null)
            {
                restartGameButton.onClick.RemoveAllListeners();
                restartGameButton.onClick.AddListener(deathScreenHandler.OnRestartGameClicked);
                Debug.Log("[GameManager] Reassigned Restart Game button");
            }
        }
        else
        {
            Debug.LogWarning("[GameManager] DeathScreenHandler not found on death screen");
        }
    }
    
    /// <summary>
    /// Helper method to find a button by name in children
    /// </summary>
    private UnityEngine.UI.Button FindButtonInChildren(GameObject parent, string buttonName)
    {
        var buttons = parent.GetComponentsInChildren<UnityEngine.UI.Button>();
        foreach (var button in buttons)
        {
            if (button.name == buttonName || button.name.Contains(buttonName))
            {
                return button;
            }
        }
        return null;
    }

    /// <summary>
    /// Reassigns UI references that may have been lost during scene loading
    /// </summary>
    public void ReassignUIReferences()
    {
        Debug.Log("[GameManager] Reassigning UI references after scene load...");
        
        // Find UI elements by name/tag since direct references are lost
        if (gameplayUI == null)
        {
            var uiGO = GameObject.Find("GameplayUI");
            if (uiGO != null) gameplayUI = uiGO;
        }
        
        if (deathScreen == null)
        {
            var deathGO = GameObject.Find("DeathScreen");
            if (deathGO != null) 
            {
                deathScreen = deathGO;
                Debug.Log($"[GameManager] Found death screen: {deathGO.name}");
                
                // Reassign death screen button events after scene loading
                ReassignDeathScreenButtons();
            }
            else
            {
                Debug.LogWarning("[GameManager] Could not find death screen GameObject with name 'DeathScreen'");
                // Try alternative names
                var altNames = new string[] { "Death Screen", "DeathScreenUI", "DeathScreenPanel", "GameOverScreen" };
                foreach (var altName in altNames)
                {
                    var altGO = GameObject.Find(altName);
                    if (altGO != null)
                    {
                        deathScreen = altGO;
                        Debug.Log($"[GameManager] Found death screen with alternative name: {altName}");
                        
                        // Reassign death screen button events after scene loading
                        ReassignDeathScreenButtons();
                        break;
                    }
                }
            }
        }
        
		if (surveyButton == null)
        {
            var surveyGO = GameObject.Find("SurveyButton");
            if (surveyGO != null) surveyButton = surveyGO;
        }

		// (Re)bind survey button listener after (re)assignment
		ConfigureSurveyButton();
        
        if (fishingUIPanel == null)
        {
            var fishingGO = GameObject.Find("FishingUIPanel");
            if (fishingGO != null) fishingUIPanel = fishingGO;
        }
        
        if (trashUIPanel == null)
        {
            var trashGO = GameObject.Find("TrashUIPanel");
            if (trashGO != null) trashUIPanel = trashGO;
        }
        
        if (oilUIPanel == null)
        {
            var oilGO = GameObject.Find("OilUIPanel");
            if (oilGO != null) oilUIPanel = oilGO;
        }
        
        if (collectorUIPanel == null)
        {
            // Use the collectorUI component reference (same pattern as other minigame UIs)
            if (collectorUI != null)
            {
                collectorUIPanel = collectorUI.gameObject;
                Debug.Log($"[GameManager] Found collector UI panel: {collectorUIPanel.name}");
            }
            else
            {
                Debug.LogWarning("[GameManager] collectorUI component is not assigned!");
            }
        }
        
        if (dockButton == null)
        {
            var dockGO = GameObject.Find("DockButton");
            if (dockGO != null) dockButton = dockGO;
        }
        
		// (Re)bind dock button listener after (re)assignment
		ConfigureDockButton();
        
        // Find UI text elements
        if (dayText == null)
        {
            var dayGO = GameObject.Find("DayText");
            if (dayGO != null) dayText = dayGO.GetComponent<TMP_Text>();
        }
        
        if (clockText == null)
        {
            var clockGO = GameObject.Find("ClockText");
            if (clockGO != null) clockText = clockGO.GetComponent<TMP_Text>();
        }
        
        if (stockText == null)
        {
            var stockGO = GameObject.Find("StockText");
            if (stockGO != null) stockText = stockGO.GetComponent<TMPro.TextMeshProUGUI>();
        }
        
        if (fishingDayText == null)
        {
            var fishingDayGO = GameObject.Find("FishingDayText");
            if (fishingDayGO != null) fishingDayText = fishingDayGO.GetComponent<TMP_Text>();
        }
        
        if (fishingClockText == null)
        {
            var fishingClockGO = GameObject.Find("FishingClockText");
            if (fishingClockGO != null) fishingClockText = fishingClockGO.GetComponent<TMP_Text>();
        }
        
        if (trashStockText == null)
        {
            var trashStockGO = GameObject.Find("TrashStockText");
            if (trashStockGO != null) trashStockText = trashStockGO.GetComponent<TMPro.TextMeshProUGUI>();
        }
        
        if (trashDayText == null)
        {
            var trashDayGO = GameObject.Find("TrashDayText");
            if (trashDayGO != null) trashDayText = trashDayGO.GetComponent<TMP_Text>();
        }
        
        if (trashClockText == null)
        {
            var trashClockGO = GameObject.Find("TrashClockText");
            if (trashClockGO != null) trashClockText = trashClockGO.GetComponent<TMP_Text>();
        }
        
        if (oilStockText == null)
        {
            var oilStockGO = GameObject.Find("OilStockText");
            if (oilStockGO != null) oilStockText = oilStockGO.GetComponent<TMPro.TextMeshProUGUI>();
        }
        
        if (oilDayText == null)
        {
            var oilDayGO = GameObject.Find("OilDayText");
            if (oilDayGO != null) oilDayText = oilDayGO.GetComponent<TMP_Text>();
        }
        
        if (oilClockText == null)
        {
            var oilClockGO = GameObject.Find("OilClockText");
            if (oilClockGO != null) oilClockText = oilClockGO.GetComponent<TMP_Text>();
        }
        
        if (islandDayText == null)
        {
            var islandDayGO = GameObject.Find("IslandDayText");
            if (islandDayGO != null) islandDayText = islandDayGO.GetComponent<TMP_Text>();
        }
        
        if (islandClockText == null)
        {
            var islandClockGO = GameObject.Find("IslandClockText");
            if (islandClockGO != null) islandClockText = islandClockGO.GetComponent<TMP_Text>();
        }
        
        // Find player and spawn point
        if (player == null)
        {
            var playerGO = GameObject.FindWithTag("Player");
            if (playerGO != null) player = playerGO;
        }
        
        if (playerSpawnPoint == null)
        {
            var spawnGO = GameObject.Find("PlayerSpawnPoint");
            if (spawnGO != null) playerSpawnPoint = spawnGO.transform;
        }
        
        // Find UI parent
        if (uiParent == null)
        {
            var canvas = FindObjectOfType<Canvas>();
            if (canvas != null) uiParent = canvas.GetComponent<RectTransform>();
        }
        
        // Find heart icons
        if (heartIcons == null || heartIcons.Length == 0)
        {
            var heartsParent = GameObject.Find("HeartIcons");
            if (heartsParent != null)
            {
                var hearts = new System.Collections.Generic.List<GameObject>();
                for (int i = 0; i < heartsParent.transform.childCount; i++)
                {
                    hearts.Add(heartsParent.transform.GetChild(i).gameObject);
                }
                heartIcons = hearts.ToArray();
            }
        }
        
        // Find minigame UI references
        if (fishingMinigameUI == null)
        {
            fishingMinigameUI = FindObjectOfType<FishingMinigameUI>();
        }
        
        if (trashMinigameUI == null)
        {
            trashMinigameUI = FindObjectOfType<TrashCollectionMinigameUI>();
        }
        
        if (oilMinigameUI == null)
        {
            oilMinigameUI = FindObjectOfType<OilCollectionMinigameUI>();
        }
        
        if (collectorUI == null)
        {
            collectorUI = FindObjectOfType<CollectorUI>();
        }
        
        if (gameplayUIButtons == null)
        {
            gameplayUIButtons = FindObjectOfType<GameplayUIButtons>();
        }
        
        // Find camera follow
        if (cameraFollow == null)
        {
            cameraFollow = FindObjectOfType<CameraFollowSimple>();
        }
        
        // Find sun and moon lights
        if (sunLight == null)
        {
            var sunGO = GameObject.Find("SunLight");
            if (sunGO != null) sunLight = sunGO.GetComponent<Light>();
        }
        
        if (moonLight == null)
        {
            var moonGO = GameObject.Find("MoonLight");
            if (moonGO != null) moonLight = moonGO.GetComponent<Light>();
        }
        
        // Find and reassign critical UI components that lose references on scene reload
        ReassignCriticalUIComponents();
        
        Debug.Log($"[GameManager] UI references reassigned - GameplayUI: {gameplayUI != null}, Player: {player != null}, DayText: {dayText != null}, ClockText: {clockText != null}, CollectorUI: {collectorUIPanel != null}, SunLight: {sunLight != null}, MoonLight: {moonLight != null}");
    }

    /// <summary>
    /// Reassigns critical UI components that lose references when scene reloads
    /// This ensures all button handlers and UI functionality persists after loading from main menu
    /// </summary>
    void ReassignCriticalUIComponents()
    {
        Debug.Log("[GameManager] Reassigning critical UI components after scene reload...");
        
        // Find and reassign GameplayUIButtons
        if (gameplayUIButtons == null)
        {
            gameplayUIButtons = FindObjectOfType<GameplayUIButtons>();
            if (gameplayUIButtons != null)
            {
                Debug.Log("[GameManager] Found and reassigned GameplayUIButtons");
            }
        }
        
        // Find and reassign InventoryTabsController
        var tabsController = FindObjectOfType<InventoryTabsController>();
        if (tabsController != null)
        {
            // Reassign button listeners that get lost on scene reload
            if (tabsController.InventoryButton != null)
            {
                tabsController.InventoryButton.onClick.RemoveAllListeners();
                tabsController.InventoryButton.onClick.AddListener(() => { 
                    PlayTabSfx("OpenInventoryTab"); 
                    tabsController.ShowInventoryTab(); 
                });
            }
            
            if (tabsController.RigButton != null)
            {
                tabsController.RigButton.onClick.RemoveAllListeners();
                tabsController.RigButton.onClick.AddListener(() => { 
                    PlayTabSfx("OpenRigTab"); 
                    tabsController.ShowRigTab(); 
                });
            }
            
            Debug.Log("[GameManager] Reassigned InventoryTabsController button listeners");
        }
        
        // Find and reassign CollectorRigBridge
        var collectorBridge = FindObjectOfType<CollectorRigBridge>();
        if (collectorBridge != null)
        {
            // Reassign deploy button listener
            if (collectorBridge.deployButton != null)
            {
                collectorBridge.deployButton.onClick.RemoveAllListeners();
                collectorBridge.deployButton.onClick.AddListener(collectorBridge.OnDeployButtonClicked);
            }
            
            // Reassign CollectorDeployer reference
            if (collectorBridge.deployer == null)
            {
                collectorBridge.deployer = CollectorDeployer.Instance;
            }
            
            Debug.Log("[GameManager] Reassigned CollectorRigBridge button listeners and deployer reference");
        }
        
        // Find and reassign RigInventoryBridge
        var rigBridge = FindObjectOfType<RigInventoryBridge>();
        if (rigBridge != null)
        {
            // Reassign collector bridge reference
            if (rigBridge.collectorBridge == null && collectorBridge != null)
            {
                rigBridge.collectorBridge = collectorBridge;
            }
            
            Debug.Log("[GameManager] Reassigned RigInventoryBridge collector bridge reference");
        }
        
        // Find and reassign BoatInventoryBridge
        var boatBridge = FindObjectOfType<BoatInventoryBridge>();
        if (boatBridge != null)
        {
            Debug.Log("[GameManager] Found BoatInventoryBridge");
        }
        
        // Find and reassign RigShopPlacementBridge
        var rigShopBridge = FindObjectOfType<RigShopPlacementBridge>();
        if (rigShopBridge != null)
        {
            Debug.Log("[GameManager] Found RigShopPlacementBridge");
        }
        
        // Find and reassign NGOShopInventoryHydrator
        var shopHydrator = FindObjectOfType<NGOShopInventoryHydrator>();
        if (shopHydrator != null)
        {
            Debug.Log("[GameManager] Found NGOShopInventoryHydrator");
        }
        
        // Ensure inventory hydration still works after scene reload
        EnsureInventoryHydration();
        
        Debug.Log("[GameManager] Critical UI components reassignment completed");
    }
    
    /// <summary>
    /// Ensures inventory hydration still works after scene reload
    /// This prevents the issue where inventory items become inactive after loading from main menu
    /// </summary>
    void EnsureInventoryHydration()
    {
        Debug.Log("[GameManager] Ensuring inventory hydration after scene reload...");
        
        // Find GlobalInventoryManager and ensure it's properly initialized
        var globalInventory = FindObjectOfType<GlobalInventoryManager>();
        if (globalInventory != null)
        {
            Debug.Log("[GameManager] Found GlobalInventoryManager - ensuring proper initialization");
            
            // Trigger a refresh to ensure all inventory items are properly hydrated
            if (globalInventory.onChanged != null)
            {
                globalInventory.onChanged.Invoke();
                Debug.Log("[GameManager] Triggered GlobalInventoryManager refresh");
            }
        }
        
        // Find RigGearInventoryManager and ensure it's properly initialized
        var rigGearManager = FindObjectOfType<RigGearInventoryManager>();
        if (rigGearManager != null)
        {
            Debug.Log("[GameManager] Found RigGearInventoryManager - ensuring proper initialization");
        }
        
        // Find InventoryManager and ensure it's properly initialized
        var inventoryManager = FindObjectOfType<InventoryManager>();
        if (inventoryManager != null)
        {
            Debug.Log("[GameManager] Found InventoryManager - ensuring proper initialization");
        }
        
        Debug.Log("[GameManager] Inventory hydration check completed");
    }
    
    /// <summary>
    /// Helper method to play tab SFX (used by ReassignCriticalUIComponents)
    /// </summary>
    void PlayTabSfx(string effectName)
    {
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect(effectName);
    }

    /// <summary>
    /// Transfer sound effects data from main menu to gameplay scene
    /// This ensures SFX are available when transitioning from main menu to game
    /// </summary>
    void TransferSoundEffectsData()
    {
        if (SoundEffectsManager.Instance != null)
        {
            // Try to find a SoundEffectsManager in the current scene with data
            var soundManagers = FindObjectsOfType<SoundEffectsManager>();
            
            foreach (var manager in soundManagers)
            {
                if (manager != SoundEffectsManager.Instance && manager.GetSoundEffects() != null && manager.GetSoundEffects().Length > 0)
                {
                    // Found a manager with data, transfer it
                    var soundEffects = manager.GetSoundEffects();
                    var dialogueClips = manager.GetDialogueClips();
                    
                    SoundEffectsManager.Instance.SetSoundEffectsData(soundEffects, dialogueClips);
                    
                    Debug.Log($"[GameManager] Transferred sound effects data: {soundEffects?.Length ?? 0} effects, {dialogueClips?.Length ?? 0} dialogues");
                    return;
                }
            }
            
            // If no data found, try to rebuild the lookup table
            Debug.LogWarning("[GameManager] No sound effects data found to transfer, attempting to rebuild lookup table...");
            SoundEffectsManager.Instance.RebuildLookupTables();
        }
    }

	// Ensures the Survey button calls GameManager.OnSurveyClicked and remains interactable
	void ConfigureSurveyButton()
	{
		if (surveyButton == null) return;
		var btn = surveyButton.GetComponent<Button>();
		if (btn == null) return;
		btn.onClick.RemoveAllListeners();
		btn.onClick.AddListener(OnSurveyClicked);
		btn.interactable = true;
		btn.enabled = true;
	}

	// Ensures the Dock button calls GameManager.OnDockClicked and remains interactable
	void ConfigureDockButton()
	{
		if (dockButton == null) return;
		var btn = dockButton.GetComponent<Button>();
		if (btn == null) return;
		btn.onClick.RemoveAllListeners();
		btn.onClick.AddListener(OnDockClicked);
		btn.interactable = true;
		btn.enabled = true;
	}


    /// <summary>
    /// Public method to manually reassign UI references (can be called from inspector or other scripts)
    /// </summary>
    [ContextMenu("Reassign UI References")]
    public void ManualReassignUIReferences()
    {
        ReassignUIReferences();
        Debug.Log("[GameManager] UI references manually reassigned");
    }


    /// <summary>
    /// Force unpause the game - fixes settings button freeze issues
    /// </summary>
    [ContextMenu("Force Unpause Game")]
    public void ForceUnpauseGame()
    {
        Debug.Log("[GameManager] Force unpausing game...");
        
        // Force time scale to normal
        Time.timeScale = 1f;
        
        // Force close all UI panels that might be causing freeze
        if (gameplayUI) gameplayUI.SetActive(true);
        SafeHideDeathScreen();
        if (fishingUIPanel) fishingUIPanel.SetActive(false);
        if (trashUIPanel) trashUIPanel.SetActive(false);
        if (oilUIPanel) oilUIPanel.SetActive(false);
        if (surveyButton) surveyButton.SetActive(false);
        if (dockButton) dockButton.SetActive(false);
        
        // Force exit any special modes
        try { ExitFishingView(); } catch { }
        try { ExitTrashView(); } catch { }
        try { ExitOilView(); } catch { }
        try { ExitStoryMode(); } catch { }
        
        // Ensure controls work
        if (player != null)
        {
            var boat = player.GetComponent<BoatControllerSimple>();
            if (boat) boat.enabled = true;
        }
        
        if (cameraFollow)
        {
            cameraFollow.enabled = true;
        }
        
        Debug.Log("[GameManager] Game force unpaused successfully!");
    }

    public void UpdateFishingStockUI()
    {
        if (stockText == null) return;

        if (currentSpot == null || !currentSpot.gameObject.activeSelf)
        {
            stockText.text = "Empty";
            return;
        }

        stockText.text = currentSpot.GetDynamicStockLabel();
    }

    public void UpdateTrashStockUI()
    {
        if (trashStockText == null) return;

        if (currentTrashSpot == null || !currentTrashSpot.gameObject.activeSelf)
        {
            trashStockText.text = "Empty";
            return;
        }

        trashStockText.text = currentTrashSpot.GetDynamicStockLabel();
    }

    public void UpdateOilStockUI()
    {
        if (oilStockText == null) return;

        if (currentOilSpot == null || !currentOilSpot.gameObject.activeSelf)
        {
            oilStockText.text = "Empty";
            return;
        }

        oilStockText.text = currentOilSpot.GetDynamicStockLabel();
    }

    // Called by TrashSpot when "Survey" button is pressed
    public void OpenTrashCollectUI(TrashSpot spot)
    {
        if (spot == null) return;
        
        // Set the current trash spot and switch to trash survey mode
        currentTrashSpot = spot;
        currentSurveyMode = SurveyMode.Trash;
        
        // Start the trash collection minigame
        if (trashMinigameUI != null)
        {
            trashMinigameUI.StartRound(spot);
        }
        else
        {
            Debug.LogWarning("[GameManager] TrashCollectionMinigameUI is not assigned!");
        }
    }

    // Called by OilSpot when "Survey" button is pressed
    public void OpenOilCollectUI(OilSpot spot)
    {
        if (spot == null) return;
        
        // Set the current oil spot and switch to oil survey mode
        currentOilSpot = spot;
        currentSurveyMode = SurveyMode.Oil;
        
        // Start the oil collection minigame
        if (oilMinigameUI != null)
        {
            oilMinigameUI.StartRound(spot);
        }
        else
        {
            Debug.LogWarning("[GameManager] OilCollectionMinigameUI is not assigned!");
        }
    }

    private System.Collections.IEnumerator SmoothLockCameraToAnchor(Transform anchor, float seconds)
    {
        if (!anchor) yield break;

        // pick the live camera transform (your CameraFollow or Camera.main)
        Transform camT = cameraFollow ? cameraFollow.transform :
                           (Camera.main ? Camera.main.transform : null);
        if (!camT) yield break;

        // Disable any other camera movers during the glide (Cinemachine, your cameraControl, etc.)
        SetExtraCameraControllersEnabled(false);

        // Temporarily stop CameraFollow from fighting the animation
        bool hadCamFollow = cameraFollow != null && cameraFollow.enabled;
        if (cameraFollow) cameraFollow.enabled = false;

        Vector3 startPos = camT.position;
        Quaternion startRot = camT.rotation;
        Vector3 endPos = anchor.position;
        Quaternion endRot = anchor.rotation;

        float t = 0f;
        float dur = Mathf.Max(0.01f, seconds);
        while (t < dur)
        {
            float u = t / dur;
            // smooth easing
            float s = Mathf.SmoothStep(0f, 1f, u);
            camT.position = Vector3.LerpUnclamped(startPos, endPos, s);
            camT.rotation = Quaternion.SlerpUnclamped(startRot, endRot, s);
            t += Time.deltaTime;
            yield return null;
        }

        // snap final, then do our exact lock (parent + zero + copy ref-cam settings)
        camT.position = endPos;
        camT.rotation = endRot;

        // Re-enable before we call the locker (so its methods are available)
        if (cameraFollow) cameraFollow.enabled = hadCamFollow;

        // This parents to the anchor, zeroes locals, and applies your ref-cam/FOV settings
        LockCameraToAnchor(anchor);
    }

    void SetExtraCameraControllersEnabled(bool enabled)
    {
        if (extraCameraControllers == null) return;
        foreach (var c in extraCameraControllers)
            if (c) c.enabled = enabled;
    }

    void LockCameraToAnchor(Transform anchor)
    {
        if (!anchor)
        {
            Debug.LogWarning("[GameManager] Dock camera anchor not assigned.");
            return;
        }

        // Disable any extra movers first (Cinemachine, your cameraControl, etc.)
        SetExtraCameraControllersEnabled(false);

        // Preferred path: use your CameraFollowSimple (it also stores/locks state)
        if (cameraFollow)
        {
            cameraFollow.EnterDockView(anchor, dockUseOrthographic, dockOrthoSize);
            _usedFallbackCameraLock = false;
        }
        else
        {
            // Fallback: direct camera lock
            var cam = Camera.main;
            if (cam)
            {
                var camComp = cam.GetComponent<Camera>();
                if (camComp)
                {
                    _savedOrtho = camComp.orthographic;
                    _savedOrthoSize = camComp.orthographicSize;
                    if (dockUseOrthographic)
                    {
                        camComp.orthographic = true;
                        camComp.orthographicSize = dockOrthoSize;
                    }
                }
                _usedFallbackCameraLock = true;
            }
        }

        // ✅ Hard “child-at-zero” lock (exact inherit of anchor)
        if (parentCameraToAnchor)
        {
            Transform camT = cameraFollow ? cameraFollow.transform :
                               (Camera.main ? Camera.main.transform : null);
            if (camT)
            {
                // Save world state + parent
                _savedCamParent = camT.parent;
                _savedCamPos = camT.position;
                _savedCamRot = camT.rotation;
                _savedCamScale = camT.localScale;

                // Parent and zero out locals (no worldPositionStays to match anchor exactly)
                camT.SetParent(anchor, worldPositionStays: false);
                camT.localPosition = Vector3.zero;
                camT.localRotation = Quaternion.identity;
                camT.localScale = Vector3.one;
            }
        }
    }

    void UnlockCameraFromDock()
    {
        // Unparent & restore transform first (so CameraFollow can resume cleanly)
        if (parentCameraToAnchor)
        {
            Transform camT = cameraFollow ? cameraFollow.transform :
                               (Camera.main ? Camera.main.transform : null);
            if (camT)
            {
                // Reparent back (keep world where it is, then we’ll restore world pose)
                camT.SetParent(_savedCamParent, worldPositionStays: true);

                camT.position = _savedCamPos;
                camT.rotation = _savedCamRot;
                camT.localScale = _savedCamScale;
            }
        }

        // Restore CameraFollowSimple state (if used)
        if (cameraFollow) cameraFollow.ExitDockView();

        // Restore fallback camera orthographic settings (if used)
        if (_usedFallbackCameraLock)
        {
            var cam = Camera.main;
            var camComp = cam ? cam.GetComponent<Camera>() : null;
            if (camComp)
            {
                camComp.orthographic = _savedOrtho;
                camComp.orthographicSize = _savedOrthoSize;
            }
            _usedFallbackCameraLock = false;
        }

        // Re-enable any extra controllers (Cinemachine, custom scripts, etc.)
        SetExtraCameraControllersEnabled(true);
    }

    // Ensure local TRS reset for UI
    static void ResetLocalTRS(Transform t)
    {
        if (!t) return;
        t.localPosition = Vector3.zero;
        t.localRotation = Quaternion.identity;
        t.localScale = Vector3.one;

        var rt = t as RectTransform;
        if (rt)
        {
            // Optional: full-stretch to parent. Comment out if you prefer your own anchors.
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 1);
            rt.anchoredPosition = Vector2.zero;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }

    void Update()
    {
        UpdateTime();
        UpdateLighting();
        UpdateUI();
        UpdateSkyboxContinuous(); // <-- replace old CheckAndTriggerSkyboxTransition()
    }

    void UpdateTime()
    {
        timeOfDay += Time.deltaTime / dayDurationInSeconds;

        if (timeOfDay >= 1f)
        {
            timeOfDay = 0f;
            currentDay++;
            IncreasePollution(pollutionIncreaseRate);
            Debug.Log("New Day: " + currentDay);
            
            // Track achievement for day progression
            if (AchievementIntegration.Instance != null)
            {
                AchievementIntegration.Instance.OnDayProgressed();
            }
        }
    }
    public string BuildDayLabel()
    {
        string dayName = daysOfWeek[(currentDay - 1) % daysOfWeek.Length];
        return $"{dayName}, Day {currentDay}";
    }

    public string BuildClockLabel()
    {
        // Same logic as UpdateUI: 24h, round minutes down to nearest 10
        float totalMinutes = timeOfDay * 24f * 60f;
        int hours = Mathf.FloorToInt(totalMinutes / 60f) % 24;
        int minutes = Mathf.FloorToInt(totalMinutes % 60f);
        minutes = (minutes / 10) * 10;
        if (minutes >= 60) minutes = 50; // keep your original safety
        return $"{hours:00}:{minutes:00}";
    }

    public void WriteDayClockTo(TMP_Text day, TMP_Text clock)
    {
        if (day) day.text = BuildDayLabel();
        if (clock) clock.text = BuildClockLabel();
    }

    void UpdateLighting()
    {
        if (sunLight != null)
        {
            float sunRotation = timeOfDay * 360f - 90f;
            sunLight.transform.rotation = Quaternion.Euler(sunRotation, 170f, 0);
            sunLight.color = sunColor.Evaluate(timeOfDay);

            // Clamp so sun doesn't shine at night
            sunLight.intensity = IsNight() ? 0f : sunIntensity.Evaluate(timeOfDay);
        }

        if (moonLight != null)
        {
            float moonRotation = (timeOfDay * 360f) + 90f;
            moonLight.transform.rotation = Quaternion.Euler(moonRotation, 170f, 0);
            moonLight.color = moonColor.Evaluate(timeOfDay);

            // Reduce moon intensity at midnight for darker nights
            float moonIntensityValue = moonIntensity.Evaluate(timeOfDay);
            if (timeOfDay <= 0.1f || timeOfDay >= 0.9f) // Very early morning or late night
            {
                moonIntensityValue *= 0.3f; // Make it darker at midnight
            }
            moonLight.intensity = moonIntensityValue;
        }

        // Fix ambient lighting for proper day/night cycle
        float currentHour = timeOfDay * 24f;
        if (currentHour >= 5f && currentHour <= 18f) // Day time (5 AM - 6 PM)
        {
            // Use sun color during day
            RenderSettings.ambientLight = sunColor.Evaluate(timeOfDay);
        }
        else // Night time
        {
            // Use darker ambient light at night
            RenderSettings.ambientLight = Color.Lerp(Color.black, moonColor.Evaluate(timeOfDay), 0.3f);
        }

        // Skybox transitions are handled by CheckAndTriggerSkyboxTransition()
    }

    public void UpdateHeartsUI()
    {
        for (int i = 0; i < heartIcons.Length; i++)
            heartIcons[i].SetActive(i < currentLives);

        // 🔔 notify listeners (shop UI, repair button, etc.)
        onLivesChanged?.Invoke(currentLives, maxLives);
    }

    // Called when player enters fishing spot trigger (legacy path preserved)
    public void ShowSurveyButton(FishingSpot spot)
    {
        currentSpot = spot;                     // keep legacy field intact
        currentSurveyMode = SurveyMode.Fishing; // new mode
        if (surveyButton != null)
            surveyButton.SetActive(true);
        else
            Debug.LogWarning("Survey Button is not assigned in GameManager!");
    }

    // NEW: called when player enters a trash spot trigger
    public void ShowSurveyButton(TrashSpot spot)
    {
        currentTrashSpot = spot;
        // Defensive: ensure we don't keep stale selections from other modes
        currentSpot = null;
        currentOilSpot = null;
        currentCollector = null;
        currentSurveyMode = SurveyMode.Trash;
        // keep currentSpot null to avoid mixing with fishing
        if (surveyButton != null)
            surveyButton.SetActive(true);
        else
            Debug.LogWarning("Survey Button is not assigned in GameManager!");
    }

    // NEW: called when player enters an oil spot trigger
    public void ShowSurveyButton(OilSpot spot)
    {
        currentOilSpot = spot;
        // Defensive: ensure we don't keep stale selections from other modes
        currentSpot = null;
        currentTrashSpot = null;
        currentCollector = null;
        currentSurveyMode = SurveyMode.Oil;
        // keep currentSpot and currentTrashSpot null to avoid mixing
        if (surveyButton != null)
            surveyButton.SetActive(true);
        else
            Debug.LogWarning("Survey Button is not assigned in GameManager!");
    }
    
    // NEW: called when player enters a collector trigger (unified for both trash and oil)
    public void ShowSurveyButton(CollectorInstance collector)
    {
        Debug.Log($"[GameManager] ShowSurveyButton called for collector type: {collector?.collectorType}");
        
        currentCollector = collector;
        // Defensive: ensure we don't keep stale selections from other modes
        currentSpot = null;
        currentTrashSpot = null;
        currentOilSpot = null;
        currentSurveyMode = SurveyMode.Collector;
        
        Debug.Log($"[GameManager] Set currentSurveyMode to {currentSurveyMode}");
        
        if (surveyButton != null)
        {
            surveyButton.SetActive(true);
            Debug.Log("[GameManager] Survey button activated");
        }
        else
            Debug.LogWarning("Survey Button is not assigned in GameManager!");
    }

    // Called when player exits ANY spot trigger
    public void HideSurveyButton()
    {
        if (stockText) stockText.text = string.Empty;
        if (surveyButton != null) surveyButton.SetActive(false);
        if (fishingUIPanel != null) fishingUIPanel.SetActive(false);
        if (trashUIPanel != null) trashUIPanel.SetActive(false);
        if (oilUIPanel != null) oilUIPanel.SetActive(false);
        
        // NEVER deactivate collector panel from HideSurveyButton - only leave button should do this
        // if (collectorUIPanel != null) collectorUIPanel.SetActive(false);
        
        // Clear current references
        currentSpot = null;
        currentTrashSpot = null;
        currentOilSpot = null;
        currentCollector = null;
        currentSurveyMode = SurveyMode.None;

        // Restore camera & controls in case player sails away mid-survey
        if (cameraFollow != null) cameraFollow.ExitTopDown();
        var boat = player != null ? player.GetComponent<BoatControllerSimple>() : null;
        if (boat != null) boat.enabled = true;

        // Clear contexts
        currentSpot = null;
        currentTrashSpot = null;
        currentOilSpot = null;
        currentSurveyMode = SurveyMode.None;
    }

    public float currentHour
    {
        get { return (timeOfDay * 24f) % 24f; }
    }

    // Call every frame so the skybox always matches timeOfDay—even after loading a save.
    void UpdateSkyboxContinuous()
    {
        if (blendedSkybox == null) return;

        // Define anchor times (in hours) for blends
        // Night → Sunrise: 5.5–6.5
        // Sunrise → Day : 6.5–7.5
        // Day → Sunset  : 17–18
        // Sunset → Night: 18–19
        float h = currentHour; // uses the fixed property above

        Texture2D texA = skyboxNight;
        Texture2D texB = skyboxNight;
        float blend = 0f;

        // Helper local function
        float Lerp01(float a, float b, float v)
        {
            return Mathf.InverseLerp(a, b, Mathf.Clamp(v, Mathf.Min(a, b), Mathf.Max(a, b)));
        }

        // Decide which two textures to blend between, based on current hour.
        // Segments outside blend windows use the target texture with blend 0 for stability.
        if (h >= 5.5f && h < 6.5f)
        {
            // Night → Sunrise
            texA = skyboxNight;
            texB = skyboxSunrise;
            blend = Lerp01(5.5f, 6.5f, h);
        }
        else if (h >= 6.5f && h < 7.5f)
        {
            // Sunrise → Day
            texA = skyboxSunrise;
            texB = skyboxDay;
            blend = Lerp01(6.5f, 7.5f, h);
        }
        else if (h >= 17f && h < 18f)
        {
            // Day → Sunset
            texA = skyboxDay;
            texB = skyboxSunset;
            blend = Lerp01(17f, 18f, h);
        }
        else if (h >= 18f && h < 19f)
        {
            // Sunset → Night
            texA = skyboxSunset;
            texB = skyboxNight;
            blend = Lerp01(18f, 19f, h);
        }
        else
        {
            // Hold a stable texture outside transition windows
            if (h >= 7.5f && h < 17f)
            {
                texA = skyboxDay; texB = skyboxDay; blend = 0f;
            }
            else if (h >= 6.5f && h < 7.5f)
            {
                texA = skyboxSunrise; texB = skyboxSunrise; blend = 0f;
            }
            else if (h >= 19f || h < 5.5f)
            {
                texA = skyboxNight; texB = skyboxNight; blend = 0f;
            }
            else // 5.5–6.5 already covered; fallback to sunrise just in case
            {
                texA = skyboxSunrise; texB = skyboxSunrise; blend = 0f;
            }
        }

        // Feed the material every frame—important when resuming from saved times
        blendedSkybox.SetTexture("_Texture1", texA);
        blendedSkybox.SetTexture("_Texture2", texB);
        blendedSkybox.SetFloat("_Blend", blend);

        // Ensure the render settings use the blended material (safe to set every frame)
        if (RenderSettings.skybox != blendedSkybox)
            RenderSettings.skybox = blendedSkybox;
    }

    // Called by Survey button
    public void OnSurveyClicked()
    {
        // Backward-compat: if mode is None but we have a fishing spot, treat as Fishing.
        if (currentSurveyMode == SurveyMode.None && currentSpot != null)
            currentSurveyMode = SurveyMode.Fishing;

        // Guard: nothing to survey
        if (currentSurveyMode == SurveyMode.None)
            return;

        // Hide the survey button itself
        if (surveyButton != null) surveyButton.SetActive(false);

        // Hide gameplay HUD (joystick/hearts/clock)
        if (gameplayUI != null) gameplayUI.SetActive(false);

        // Decide which panel to open
        switch (currentSurveyMode)
        {
            case SurveyMode.Fishing:
                {
                    if (currentSpot == null) { RestoreHUDAndUnlock(); return; }

                    // Fill UI with the selected spot’s info
                    UpdateFishingStockUI();

                    // Show the Fishing UI
                    if (fishingUIPanel != null)
                        fishingUIPanel.SetActive(true);

                    // Snap camera to bird’s-eye top-down over the boat (or spot fallback)
                    if (cameraFollow != null)
                    {
                        Transform focus = (player != null) ? player.transform : currentSpot.transform;
                        cameraFollow.EnterTopDown(focus, surveyTopDownHeight, surveyUseOrthographic, surveyTopDownOrthoSize);
                    }
                    break;
                }

            case SurveyMode.Trash:
                {
                    if (currentTrashSpot == null) { RestoreHUDAndUnlock(); return; }

                    // Fill UI with the selected spot's info
                    UpdateTrashStockUI();

                    // Show the Trash UI
                    if (trashUIPanel != null)
                        trashUIPanel.SetActive(true);

                    // Optional: mirror day/clock into the trash panel
                    WriteDayClockTo(trashDayText, trashClockText);

                    // Camera focus
                    if (cameraFollow != null)
                    {
                        Transform focus = (player != null) ? player.transform : currentTrashSpot.transform;
                        cameraFollow.EnterTopDown(focus, surveyTopDownHeight, surveyUseOrthographic, surveyTopDownOrthoSize);
                    }
                    break;
                }

            case SurveyMode.Oil:
                {
                    if (currentOilSpot == null) { RestoreHUDAndUnlock(); return; }

                    // Fill UI with the selected spot's info
                    UpdateOilStockUI();

                    // Show the Oil UI
                if (oilUIPanel != null)
                {
                    oilUIPanel.SetActive(true);
                }
                // Make sure other minigame panels are hidden to avoid overlaps/mixups
                if (trashUIPanel != null) trashUIPanel.SetActive(false);
                if (fishingUIPanel != null) fishingUIPanel.SetActive(false);

                    // Optional: mirror day/clock into the oil panel
                    WriteDayClockTo(oilDayText, oilClockText);

                    // Camera focus
                    if (cameraFollow != null)
                    {
                        Transform focus = (player != null) ? player.transform : currentOilSpot.transform;
                        cameraFollow.EnterTopDown(focus, surveyTopDownHeight, surveyUseOrthographic, surveyTopDownOrthoSize);
                    }
                    break;
                }
                
            case SurveyMode.Collector:
                {
                    if (currentCollector == null) { RestoreHUDAndUnlock(); return; }
                    
                    // Ensure collector UI panel reference is valid
                    if (collectorUIPanel == null && collectorUI != null)
                    {
                        collectorUIPanel = collectorUI.gameObject;
                    }
                    
                    // Show the Collector UI panel - same as trash/oil/fishing panels
                    if (collectorUIPanel != null)
                    {
                        // Activate parent objects first
                        Transform parent = collectorUIPanel.transform.parent;
                        while (parent != null)
                        {
                            Debug.Log($"[GameManager] Checking parent: {parent.name} - activeInHierarchy: {parent.gameObject.activeInHierarchy}");
                            if (!parent.gameObject.activeInHierarchy)
                            {
                                Debug.Log($"[GameManager] Activating parent: {parent.name}");
                                parent.gameObject.SetActive(true);
                            }
                            parent = parent.parent;
                        }
                        
                        collectorUIPanel.SetActive(true);
                        Debug.Log($"[GameManager] Panel activated: {collectorUIPanel.activeInHierarchy}");
                        
                        // Check if panel gets deactivated after a frame
                        StartCoroutine(CheckPanelAfterFrame());
                        
                        // Try to find CollectorUI component and show the panel
                        var collectorUI = collectorUIPanel.GetComponent<CollectorUI>();
                        if (collectorUI != null)
                        {
                            collectorUI.ShowCollectorPanel(currentCollector);
                        }
                        else
                        {
                            Debug.LogWarning("[GameManager] CollectorUI component not found on collectorUIPanel. Make sure CollectorUI component is attached.");
                        }
                    }
                    else
                    {
                        Debug.LogError("[GameManager] collectorUIPanel is not assigned! Please assign it in the GameManager inspector.");
                        RestoreHUDAndUnlock();
                        return;
                    }
                    
                    // Camera focus - same as other panels
                    if (cameraFollow != null)
                    {
                        Transform focus = (player != null) ? player.transform : currentCollector.transform;
                        cameraFollow.EnterTopDown(focus, surveyTopDownHeight, surveyUseOrthographic, surveyTopDownOrthoSize);
                    }
                    break;
                }
        }

        // Freeze the boat while surveying
        var boat = player != null ? player.GetComponent<BoatControllerSimple>() : null;
        if (boat != null) boat.enabled = false;
    }

    // Helper to restore HUD/camera if survey cannot proceed
    private void RestoreHUDAndUnlock()
    {
        if (gameplayUI) gameplayUI.SetActive(true);
        if (cameraFollow) cameraFollow.ExitTopDown();
        var boat = player ? player.GetComponent<BoatControllerSimple>() : null;
        if (boat) boat.enabled = true;
    }

    public void ExitFishingView()
    {
        // --- NEW: cancel any active minigame ---
        var mini = FindObjectOfType<FishingMinigameUI>(true);
        if (mini) mini.CancelMinigame();

        // Clear stock text
        if (stockText) stockText.text = string.Empty;

        // Close fishing UI, restore HUD
        if (fishingUIPanel != null) fishingUIPanel.SetActive(false);
        if (gameplayUI != null) gameplayUI.SetActive(true);

        // Restore camera
        if (cameraFollow != null) cameraFollow.ExitTopDown();

        // Unfreeze boat
        var boat = player != null ? player.GetComponent<BoatControllerSimple>() : null;
        if (boat != null) boat.enabled = true;

        // If still inside the same spot trigger, show Survey again
        if (currentSpot != null && surveyButton != null)
            surveyButton.SetActive(true);
    }

    public void ExitTrashView()
    {
        // Cancel any active trash collection minigame
        var mini = FindObjectOfType<TrashCollectionMinigameUI>(true);
        if (mini) mini.CancelMinigame();

        // Clear trash stock text
        if (trashStockText) trashStockText.text = string.Empty;

        // Close trash UI, restore HUD
        if (trashUIPanel != null) trashUIPanel.SetActive(false);
        if (gameplayUI != null) gameplayUI.SetActive(true);

        // Restore camera
        if (cameraFollow != null) cameraFollow.ExitTopDown();

        // Unfreeze boat
        var boat = player != null ? player.GetComponent<BoatControllerSimple>() : null;
        if (boat != null) boat.enabled = true;

        // If still inside the same trash spot trigger, show Survey again
        if (currentTrashSpot != null && surveyButton != null)
            surveyButton.SetActive(true);
    }

    public void ExitOilView()
    {
        // Cancel any active oil collection minigame
        var mini = FindObjectOfType<OilCollectionMinigameUI>(true);
        if (mini) mini.CancelMinigame();

        // Clear oil stock text
        if (oilStockText) oilStockText.text = string.Empty;

        // Close oil UI, restore HUD
        if (oilUIPanel != null) oilUIPanel.SetActive(false);
        if (gameplayUI != null) gameplayUI.SetActive(true);

        // Restore camera
        if (cameraFollow != null) cameraFollow.ExitTopDown();

        // Unfreeze boat
        var boat = player != null ? player.GetComponent<BoatControllerSimple>() : null;
        if (boat != null) boat.enabled = true;

        // If still inside the same oil spot trigger, show Survey again
        if (currentOilSpot != null && surveyButton != null)
            surveyButton.SetActive(true);
    }

    public void ExitCollectorView()
    {
        Debug.Log("[GameManager] Exiting Collector view");

        // Ensure collector UI panel reference is valid
        if (collectorUIPanel == null && collectorUI != null)
        {
            collectorUIPanel = collectorUI.gameObject;
        }

        // Close collector UI, restore HUD
        if (collectorUIPanel != null) collectorUIPanel.SetActive(false);
        if (gameplayUI != null) gameplayUI.SetActive(true);

        // Restore camera
        if (cameraFollow != null) cameraFollow.ExitTopDown();

        // Unfreeze boat
        var boat = player != null ? player.GetComponent<BoatControllerSimple>() : null;
        if (boat != null) boat.enabled = true;

        // If still inside the same collector trigger, show Survey again
        // (currentCollector will be null if collector was retrieved/destroyed)
        if (currentCollector != null && surveyButton != null)
            surveyButton.SetActive(true);
    }
    
    private System.Collections.IEnumerator CheckPanelAfterFrame()
    {
        yield return null; // Wait one frame
        
        // Ensure collector UI panel reference is valid
        if (collectorUIPanel == null && collectorUI != null)
        {
            collectorUIPanel = collectorUI.gameObject;
        }
        
        if (collectorUIPanel != null)
        {
            Debug.Log($"[GameManager] Panel after one frame: {collectorUIPanel.activeInHierarchy}");
            if (!collectorUIPanel.activeInHierarchy)
            {
                Debug.LogError("[GameManager] Panel was deactivated after one frame! Something is calling SetActive(false) on it.");
            }
        }
    }

    // Called by Start Fishing button
    public void OnStartFishingClicked()
    {
        if (currentSpot == null) return;

        // TODO: Implement fishing minigame
        if (currentSpot.baseFish != null)
        {
            Debug.Log("Started fishing at " + currentSpot.baseFish.fishName);
        }
        else
        {
            Debug.Log("Started fishing, but no fish assigned to this spot.");
        }
    }

    void UpdateUI()
    {
        // Normal gameplay HUD
        WriteDayClockTo(dayText, clockText);

        // Fishing UI mirrors
        WriteDayClockTo(fishingDayText, fishingClockText);

        // Trash UI mirrors (optional live update if panel open)
        if (trashUIPanel && trashUIPanel.activeSelf)
            WriteDayClockTo(trashDayText, trashClockText);

        // Island UI mirrors (optional)
        WriteDayClockTo(islandDayText, islandClockText);
    }

    public bool IsNight()
    {
        return (timeOfDay >= nightStart) || (timeOfDay <= nightEnd);
    }

    public bool IsDay()
    {
        return !IsNight();
    }

    public void IncreasePollution(float amount)
    {
        pollutionLevel = Mathf.Clamp(pollutionLevel + amount, 0, 100);
        RefreshPollutionUI();
    }

    public void ReducePollution(float amount)
    {
        pollutionLevel = Mathf.Clamp(pollutionLevel - amount, 0, 100);
        RefreshPollutionUI();
    }

    public void DecreasePollution(float amount)
    {
        pollutionLevel = Mathf.Clamp(pollutionLevel - amount, 0, 100);
        RefreshPollutionUI();
    }
    
    /// <summary>
    /// Refresh pollution UI meter immediately when pollution changes
    /// </summary>
    private void RefreshPollutionUI()
    {
        if (pollutionHUDBinder != null)
        {
            pollutionHUDBinder.RefreshNow();
        }
    }

    public void ChangeKarma(float amount)
    {
        karmaLevel = Mathf.Clamp(karmaLevel + amount, 0, 100);
    }

    // Debug method to test different times
    public void SetTimeOfDay(float time)
    {
        timeOfDay = Mathf.Clamp01(time);
        Debug.Log($"Time set to: {timeOfDay:F2} ({GetTimeString()})");
    }

    private string GetTimeString()
    {
        float totalMinutes = timeOfDay * 24f * 60f;
        int hours = Mathf.FloorToInt(totalMinutes / 60f);
        int minutes = Mathf.FloorToInt(totalMinutes % 60f);
        hours = hours % 24;
        return $"{hours:00}:{minutes:00}";
    }

    // Skybox transition coroutines (from TimeManager)
    private IEnumerator LerpSkybox(Texture2D a, Texture2D b, float time)
    {
        if (blendedSkybox != null)
        {
            blendedSkybox.SetTexture("_Texture1", a);
            blendedSkybox.SetTexture("_Texture2", b);
            blendedSkybox.SetFloat("_Blend", 0);

            for (float i = 0; i < time; i += Time.deltaTime)
            {
                blendedSkybox.SetFloat("_Blend", i / time);
                yield return null;
            }

            blendedSkybox.SetTexture("_Texture1", b);
        }
    }

    private IEnumerator LerpLight(Gradient lightGradient, float time)
    {
        for (float i = 0; i < time; i += Time.deltaTime)
        {
            if (sunLight != null)
            {
                sunLight.color = lightGradient.Evaluate(i / time);
            }
            RenderSettings.fogColor = sunLight != null ? sunLight.color : lightGradient.Evaluate(i / time);
            yield return null;
        }
    }

    // Track which transitions have been triggered to avoid duplicates
    private bool transitionNightToSunriseTriggered = false;
    private bool transitionSunriseToDayTriggered = false;
    private bool transitionDayToSunsetTriggered = false;
    private bool transitionSunsetToNightTriggered = false;
    private float currentTime;
    public void PlayerDied()
    {
        Debug.Log("[GameManager] Player died");
        
        // CRITICAL: Activate death screen FIRST, before any other operations
        if (deathScreen != null)
        {
            deathScreen.SetActive(true);
            Debug.Log($"[GameManager] Death screen enabled - Active in hierarchy: {deathScreen.activeInHierarchy}");
        }
        else
        {
            Debug.LogError("[GameManager] Death screen reference is null!");
        }

        // Mark death screen as active BEFORE pausing
        IsDeathScreenActive = true;
        Debug.Log($"[GameManager] IsDeathScreenActive set to: {IsDeathScreenActive}");

        // FIRST: Close all active UI panels and buttons (survey, dock, etc.) BEFORE pausing
        CloseAllActiveUIPanels();

        // Hide gameplay UI
        if (gameplayUI != null)
            gameplayUI.SetActive(false);

        // Stop all player movement
        StopAllBoatMovement();
        
        // Reset camera follow to normal (exits survey mode, dock mode, etc.)
        ResetCameraToNormalView();

        // Pause time-based music
        PauseTimeBasedMusic();

        // Pause the game AFTER all cleanup is done
        Time.timeScale = 0f;
        
        // Start monitoring AFTER everything is set up
        if (deathScreen != null)
        {
            StartCoroutine(AggressiveDeathScreenMonitoring());
        }
        
        Debug.Log("[GameManager] Death screen activated - game paused");
    }
    
    /// <summary>
    /// Pause time-based music when player dies
    /// </summary>
    private void PauseTimeBasedMusic()
    {
        Debug.Log("[GameManager] Pausing time-based music");
        
        // Pause time-based music controller
        if (timeBasedMusicController != null)
        {
            timeBasedMusicController.enabled = false;
            Debug.Log("[GameManager] Disabled time-based music controller");
        }
        
        // Pause island music controller
        if (islandMusicController != null)
        {
            islandMusicController.enabled = false;
            Debug.Log("[GameManager] Disabled island music controller");
        }
    }
    
    /// <summary>
    /// Reset camera to normal view from any special mode (survey, dock, etc.)
    /// </summary>
    private void ResetCameraToNormalView()
    {
        Debug.Log("[GameManager] Resetting camera to normal view");
        
        // Exit any survey/top-down camera mode
        if (cameraFollow != null)
        {
            cameraFollow.ExitTopDown();
            Debug.Log("[GameManager] Exited top-down camera mode");
        }
        
        // Exit dock view if active
        if (IsInDockView)
        {
            ExitDockView();
            Debug.Log("[GameManager] Exited dock view");
        }
        
        // Ensure camera follow is enabled for normal gameplay
        if (cameraFollow != null)
        {
            cameraFollow.enabled = true;
            Debug.Log("[GameManager] Re-enabled camera follow");
        }
    }
    
    /// <summary>
    /// Stop all boat movement and disable controls
    /// </summary>
    private void StopAllBoatMovement()
    {
        if (player != null)
        {
            var boat = player.GetComponent<BoatControllerSimple>();
            if (boat) 
            {
                boat.ForceStopMovement();
                boat.enabled = false; // Disable boat controls completely
                Debug.Log("[GameManager] Stopped and disabled boat movement");
            }
        }
    }
    
    /// <summary>
    /// Close all active UI panels and buttons when player dies
    /// </summary>
    private void CloseAllActiveUIPanels()
    {
        Debug.Log("[GameManager] Closing all active UI panels and buttons");
        
        // Close all UI panels using GameplayUIButtons
        var gameplayButtons = FindObjectOfType<GameplayUIButtons>();
        if (gameplayButtons != null)
        {
            gameplayButtons.ForceCloseAllPanels();
            Debug.Log("[GameManager] Closed all UI panels via GameplayUIButtons");
        }
        
        // Manually disable specific buttons that might be active
        if (surveyButton != null)
        {
            surveyButton.SetActive(false);
            Debug.Log("[GameManager] Disabled survey button");
        }
        
        if (dockButton != null)
        {
            dockButton.SetActive(false);
            Debug.Log("[GameManager] Disabled dock button");
        }
        
        // CRITICAL: Clear all survey and dock states to prevent buttons from reappearing
        currentSpot = null;
        currentTrashSpot = null;
        currentOilSpot = null;
        currentCollector = null;
        currentSurveyMode = SurveyMode.None;
        currentDock = null;
        
        Debug.Log("[GameManager] Cleared all survey and dock states");
        
        // Close any GameManager panels that might be open
        if (fishingUIPanel != null)
            fishingUIPanel.SetActive(false);
        if (trashUIPanel != null)
            trashUIPanel.SetActive(false);
        if (oilUIPanel != null)
            oilUIPanel.SetActive(false);
        if (collectorUIPanel != null)
            collectorUIPanel.SetActive(false);
            
        // Force exit any special modes
        try { ExitFishingView(); } catch { }
        try { ExitTrashView(); } catch { }
        try { ExitOilView(); } catch { }
        try { ExitCollectorView(); } catch { }
        try { ExitStoryMode(); } catch { }
        
        Debug.Log("[GameManager] All UI panels and buttons closed");
    }
    
    /// <summary>
    /// Close all UI panels and exit any active surveys
    /// </summary>
    private void CloseAllUIAndSurveys()
    {
        Debug.Log("[GameManager] Closing all UI panels and surveys");
        
        // Exit any active survey modes
        try 
        { 
            ExitFishingView(); 
            Debug.Log("[GameManager] Exited fishing view");
        } 
        catch (System.Exception e) 
        { 
            Debug.LogWarning($"[GameManager] Error exiting fishing view: {e.Message}"); 
        }
        
        try 
        { 
            ExitTrashView(); 
            Debug.Log("[GameManager] Exited trash view");
        } 
        catch (System.Exception e) 
        { 
            Debug.LogWarning($"[GameManager] Error exiting trash view: {e.Message}"); 
        }
        
        try 
        { 
            ExitOilView(); 
            Debug.Log("[GameManager] Exited oil view");
        } 
        catch (System.Exception e) 
        { 
            Debug.LogWarning($"[GameManager] Error exiting oil view: {e.Message}"); 
        }
        
        try 
        { 
            ExitCollectorView(); 
            Debug.Log("[GameManager] Exited collector view");
        } 
        catch (System.Exception e) 
        { 
            Debug.LogWarning($"[GameManager] Error exiting collector view: {e.Message}"); 
        }
        
        // Hide all UI panels
        if (surveyButton) surveyButton.SetActive(false);
        if (dockButton) dockButton.SetActive(false);
        if (fishingUIPanel) fishingUIPanel.SetActive(false);
        if (trashUIPanel) trashUIPanel.SetActive(false);
        if (oilUIPanel) oilUIPanel.SetActive(false);
        if (collectorUIPanel) collectorUIPanel.SetActive(false);
        
        // Clear all current references
        currentSpot = null;
        currentTrashSpot = null;
        currentOilSpot = null;
        currentCollector = null;
        currentSurveyMode = SurveyMode.None;
        
        Debug.Log("[GameManager] All UI panels closed and references cleared");
    }
    public void RestartGame()
    {
        Debug.Log("[GameManager] Restarting game from death screen");
        
        // Clear death screen flag
        IsDeathScreenActive = false;
        
        // Hide death screen first
        if (deathScreen != null)
            deathScreen.SetActive(false);

        // Make sure time is running
        Time.timeScale = 1f;

        // Reset lives
        currentLives = maxLives;
        UpdateHeartsUI();

        // Re-enable boat controls
        if (player != null)
        {
            var boat = player.GetComponent<BoatControllerSimple>();
            if (boat) 
            {
                boat.enabled = true; // Re-enable boat controls
                Debug.Log("[GameManager] Re-enabled boat controls");
            }
        }

        // Show gameplay UI again (joystick, hearts, etc.)
        if (gameplayUI != null)
            gameplayUI.SetActive(true);

        // Reset player position & rotation
        if (player != null && playerSpawnPoint != null)
        {
            player.transform.position = playerSpawnPoint.position;
            player.transform.rotation = playerSpawnPoint.rotation;
            Debug.Log("[GameManager] Reset player position to spawn point");
        }

        // Reset time of day
        timeOfDay = 0f;
        UpdateSkyboxContinuous();

        // Reset pollution
        pollutionLevel = 10f;
        
        // Ensure all UI is properly reset
        if (dockButton) dockButton.SetActive(false);
        if (surveyButton) surveyButton.SetActive(false);
        
        Debug.Log("[GameManager] Game restarted successfully");
    }

    public void ReturnToMenu()
    {
        Debug.Log("[GameManager] Returning to main menu from death screen");
        
        // Clear death screen flag
        IsDeathScreenActive = false;
        
        // Hide death screen
        if (deathScreen != null)
            deathScreen.SetActive(false);

        // Make sure time is running
        Time.timeScale = 1f;

        // Minimal cleanup - just close panels, don't mess with references
        var gameplayButtons = FindObjectOfType<GameplayUIButtons>();
        if (gameplayButtons != null)
        {
            gameplayButtons.ForceCloseAllPanels();
        }

        // CRITICAL: Save current progress before returning to main menu
        if (SaveManager.Instance != null)
        {
            Debug.Log("[GameManager] Saving current progress before returning to main menu");
            SaveManager.Instance.SaveGame(GameLoadRequest.SelectedSlot);
        }

        // Use loading scene to transition to main menu
        // Main menu return flow: MainScene → LoadingScreen → MainMenu
        // CRITICAL: Use current slot to preserve slot context
        int currentSlot = GameLoadRequest.SelectedSlot > 0 ? GameLoadRequest.SelectedSlot : 1;
        GameLoadRequest.RequestLoadWithLoading(currentSlot, "MainMenu");
    }

    public void TakeDamage(int amount)
    {
        // Check if player is docked or docking - if so, take no damage
        if (IsPlayerDockedOrDocking())
        {
            Debug.Log("[GameManager] Player is docked or docking - taking no damage from karma creatures");
            return;
        }
        
        currentLives -= amount;
        if (currentLives < 0) currentLives = 0;

        UpdateHeartsUI();

        if (currentLives <= 0)
        {
            PlayerDied();
        }
    }
    
    /// <summary>
    /// Check if the player is docked or currently docking to an island
    /// </summary>
    private bool IsPlayerDockedOrDocking()
    {
        // Check if player is in dock view (island UI is open)
        if (IsInDockView)
        {
            Debug.Log("[GameManager] Player is in dock view - protected from damage");
            return true;
        }
        
        // Check if boat is physically docked
        if (player != null)
        {
            var boat = player.GetComponent<BoatControllerSimple>();
            if (boat != null && boat.IsDocked)
            {
                Debug.Log("[GameManager] Boat is docked - protected from damage");
                return true;
            }
        }
        
        return false;
    }
    
    /// <summary>
    /// Check if the death screen is currently active and should not be closable
    /// </summary>
    public bool IsDeathScreenClosable()
    {
        return !IsDeathScreenActive;
    }
    
    /// <summary>
    /// Safely hide death screen only if it's not supposed to be active
    /// </summary>
    public void SafeHideDeathScreen()
    {
        Debug.Log($"[GameManager] SafeHideDeathScreen called - IsDeathScreenActive: {IsDeathScreenActive}, deathScreen: {deathScreen != null}");
        if (!IsDeathScreenActive && deathScreen != null)
        {
            Debug.Log("[GameManager] Hiding death screen because IsDeathScreenActive is false");
            deathScreen.SetActive(false);
        }
        else if (IsDeathScreenActive)
        {
            Debug.Log("[GameManager] NOT hiding death screen because IsDeathScreenActive is true");
        }
    }
    
    /// <summary>
    /// Track when death screen gets disabled
    /// </summary>
    public void TrackDeathScreenDisable()
    {
        if (deathScreen != null)
        {
            Debug.Log($"[GameManager] DEATH SCREEN DISABLED! IsDeathScreenActive: {IsDeathScreenActive}, Active in hierarchy: {deathScreen.activeInHierarchy}");
            Debug.Log($"[GameManager] Stack trace: {System.Environment.StackTrace}");
        }
    }
    
    /// <summary>
    /// Set the death screen active state (for external scripts)
    /// </summary>
    public void SetDeathScreenActive(bool active)
    {
        IsDeathScreenActive = active;
    }
    
    /// <summary>
    /// Monitor death screen visibility and ensure it stays active when it should be
    /// </summary>
    private System.Collections.IEnumerator MonitorDeathScreenVisibility()
    {
        while (IsDeathScreenActive)
        {
            if (deathScreen != null && !deathScreen.activeInHierarchy)
            {
                Debug.LogWarning("[GameManager] Death screen was hidden unexpectedly! Reactivating...");
                deathScreen.SetActive(true);
                Time.timeScale = 0f; // Ensure game stays paused
            }
            
            yield return new WaitForSecondsRealtime(0.1f); // Check every 0.1 seconds
        }
        
        Debug.Log("[GameManager] Death screen monitoring stopped");
    }
    
    /// <summary>
    /// Aggressive monitoring to catch any attempt to disable death screen
    /// </summary>
    private System.Collections.IEnumerator AggressiveDeathScreenMonitoring()
    {
        Debug.Log("[GameManager] Starting aggressive death screen monitoring...");
        
        while (IsDeathScreenActive)
        {
            if (deathScreen != null)
            {
                if (!deathScreen.activeInHierarchy)
                {
                    Debug.LogError("[GameManager] AGGRESSIVE MONITORING: Death screen was disabled!");
                    Debug.LogError($"[GameManager] IsDeathScreenActive: {IsDeathScreenActive}");
                    Debug.LogError($"[GameManager] deathScreen.activeInHierarchy: {deathScreen.activeInHierarchy}");
                    Debug.LogError($"[GameManager] Stack trace: {System.Environment.StackTrace}");
                    
                    // Force reactivate
                    deathScreen.SetActive(true);
                    Time.timeScale = 0f;
                    Debug.LogError("[GameManager] FORCED death screen back to active!");
                }
            }
            
            yield return new WaitForSecondsRealtime(0.05f); // Check every 0.05 seconds
        }
        
        Debug.Log("[GameManager] Aggressive death screen monitoring stopped");
    }
    
    /// <summary>
    /// Force close death screen (only for emergency situations)
    /// </summary>
    [ContextMenu("Force Close Death Screen")]
    public void ForceCloseDeathScreen()
    {
        Debug.LogWarning("[GameManager] Force closing death screen - this should only be used for debugging!");
        
        IsDeathScreenActive = false;
        
        if (deathScreen != null)
            deathScreen.SetActive(false);
            
        if (gameplayUI != null)
            gameplayUI.SetActive(true);
            
        Time.timeScale = 1f;
        
        // Re-enable boat controls
        if (player != null)
        {
            var boat = player.GetComponent<BoatControllerSimple>();
            if (boat) boat.enabled = true;
        }
    }
    public void ShowDockButton(DockArea dock)
    {
        currentDock = dock;
        // Don't show dock button if already in dock view (island UI is open)
        if (dockButton && !IsInDockView) 
            dockButton.SetActive(true);
    }

    public void HideDockButton(DockArea dock)
    {
        if (currentDock == dock) currentDock = null;
        if (dockButton) dockButton.SetActive(false);
    }

    public void OnDockClicked()
    {
        if (gameplayUI) gameplayUI.SetActive(false);

        if (currentDock == null || player == null)
        {
            Debug.LogWarning("[Dock] No currentDock or player.");
            return;
        }

        if (dockButton) dockButton.SetActive(false);

        // ✅ start the smooth camera glide immediately
        if (currentDock.cameraAnchor)
            StartCoroutine(SmoothLockCameraToAnchor(currentDock.cameraAnchor, dockCamMoveSeconds));
        else
            Debug.LogWarning("[Dock] cameraAnchor is missing on this dock.");

        // start boat docking as before
        var boat = player.GetComponent<BoatControllerSimple>();
        if (boat != null && currentDock.snapPoint != null)
        {
            boat.BeginDocking(currentDock.snapPoint);
            StartCoroutine(WaitForDockThenShowIslandUI(boat, currentDock));
        }
        else
        {
            Debug.LogWarning("[Dock] Boat or snapPoint missing.");
        }
    }


    private System.Collections.IEnumerator WaitForDockThenShowIslandUI(BoatControllerSimple boat, DockArea dock)
    {
        // Safety thresholds (tweak in code or expose if you want)
        const float distOk = 0.8f;     // how close is "close enough"
        const float angleOk = 8f;      // how aligned is "aligned enough"
        const float timeout = 5f;      // max wait time in seconds

        float t = 0f;

        // Wait until docked OR close enough OR timeout
        while (t < timeout)
        {
            if (boat == null || dock == null || dock.snapPoint == null) break;

            if (boat.IsDocked)
                break;

            float d = Vector3.Distance(boat.transform.position, dock.snapPoint.position);
            float a = Quaternion.Angle(boat.transform.rotation, dock.snapPoint.rotation);
            if (d <= distOk && a <= angleOk)
                break;

            t += Time.deltaTime;
            yield return null;
        }

        // Final snap (ensure perfect alignment), and stop docking motion
        if (boat && dock != null && dock.snapPoint != null)
        {
            boat.transform.position = dock.snapPoint.position;
            boat.transform.rotation = dock.snapPoint.rotation;
            boat.EndDocking(); // stops the docking motion; IsDocked becomes false, but we don't need it anymore
        }

        // HUD should already be hidden, but keep this for idempotence
        if (gameplayUI) gameplayUI.SetActive(false);

        // Camera is already locked in OnDockClicked(); keep this as a backup
        if (currentDock && currentDock.cameraAnchor)
            LockCameraToAnchor(currentDock.cameraAnchor);
        else
            Debug.LogWarning("[GameManager] No cameraAnchor on currentDock; camera will not lock.");

        // Spawn prefab
        var prefab = dock.GetUIPrefab();
        if (prefab == null)
        {
            Debug.LogError($"[GameManager] No Island UI prefab assigned for dock '{dock.name}'. " +
                           "Set DockArea.dockUIPrefabOverride or Island.islandUIPrefab.");
            yield break;
        }

        // Parent under your IslandUIContainer (uiParent). If null, it spawns at scene root.
        Transform parent = uiParent ? uiParent : null;
        activeIslandUI = Instantiate(prefab, parent);
        
        // CRITICAL: Never allow death screen to be set as activeIslandUI
        if (activeIslandUI == deathScreen)
        {
            Debug.LogError("[GameManager] CRITICAL: Death screen was about to be set as activeIslandUI! This should never happen!");
            activeIslandUI = null;
        }

        // ✅ Hard reset local TRS as requested
        ResetLocalTRS(activeIslandUI.transform);

        if (!activeIslandUI.activeSelf) activeIslandUI.SetActive(true);
        // (Optional) Debug.Log($"[Dock] Spawned island UI: {activeIslandUI.name}");

        // Mark dock view active and trigger island music via controller
        IsInDockView = true;
        Debug.Log($"[GameManager] Set IsInDockView = true for island: {dock?.island?.islandName ?? "Unknown"}");
        
        // Ensure boat controller is enabled but movement will be blocked by IsInDockView check
        if (boat != null)
        {
            boat.enabled = true;
            Debug.Log("[GameManager] Boat controller enabled but movement blocked by IsInDockView");
        }
        
        // Try to trigger island music with fallback logic
        string islandName = null;
        
        if (dock != null && dock.island != null)
        {
            islandName = dock.island.islandName;
            Debug.Log($"[GameManager] Using dock island name: {islandName}");
        }
        else if (currentDock != null && currentDock.island != null)
        {
            islandName = currentDock.island.islandName;
            Debug.Log($"[GameManager] Using currentDock island name: {islandName}");
        }
        else
        {
            // Fallback: try to determine island name from dock name or use default
            if (dock != null)
            {
                islandName = dock.name; // Use dock name as fallback
                Debug.Log($"[GameManager] Using dock name as fallback: {islandName}");
            }
            else if (currentDock != null)
            {
                islandName = currentDock.name; // Use currentDock name as fallback
                Debug.Log($"[GameManager] Using currentDock name as fallback: {islandName}");
            }
            else
            {
                islandName = "Siargao"; // Default fallback for onboarding
                Debug.Log($"[GameManager] Using default island name: {islandName}");
            }
        }
        
        // Ensure we have a reference to IslandMusicController
        if (islandMusicController == null)
        {
            islandMusicController = FindObjectOfType<IslandMusicController>();
            Debug.Log($"[GameManager] Found IslandMusicController via FindObjectOfType: {islandMusicController != null}");
        }
        
        // Debug IslandMusicController state
        Debug.Log($"[GameManager] IslandMusicController state - Found: {islandMusicController != null}, Enabled: {islandMusicController?.enabled}, GameObject Active: {islandMusicController?.gameObject.activeInHierarchy}");
        
        if (islandMusicController != null && !string.IsNullOrEmpty(islandName))
        {
            Debug.Log($"[GameManager] Triggering island music for: {islandName}");
            islandMusicController.PlayIslandMusic(islandName);
        }
        else
        {
            Debug.LogWarning($"[GameManager] Cannot trigger island music - IslandMusicController: {islandMusicController != null}, IslandName: {islandName}");
        }
    }

    // Exit from island UI (wire a Close/Leave button to this)
    public void ExitDockView()
    {
        // Destroy island UI instance (but NOT the death screen!)
        if (activeIslandUI && activeIslandUI != deathScreen)
        {
            Destroy(activeIslandUI);
            activeIslandUI = null;
        }
        else if (activeIslandUI == deathScreen)
        {
            Debug.LogWarning("[GameManager] Prevented destruction of death screen - it should not be registered as island UI!");
            activeIslandUI = null; // Clear reference but don't destroy
        }

        // Restore HUD
        if (gameplayUI) gameplayUI.SetActive(true);

        // ✅ Restore camera + re-enable movement
        UnlockCameraFromDock();

        // Allow boat to drive again
        var boat = player ? player.GetComponent<BoatControllerSimple>() : null;
        if (boat != null) 
        {
            boat.EndDocking();
            boat.enabled = true; // Ensure boat controller is enabled
            Debug.Log("[GameManager] Re-enabled boat controller after exiting dock view");
        }

        // If still inside the same dock trigger, show Dock button again
        // Only re-show if not docked anymore
        if (currentDock && dockButton && boat != null && !boat.IsDocked)
            dockButton.SetActive(true);

        // Mark dock view inactive and stop island music so time-based can resume
        IsInDockView = false;
        Debug.Log("[GameManager] Set IsInDockView = false - exiting dock view");
        
        // Ensure we have a reference to IslandMusicController
        if (islandMusicController == null)
        {
            islandMusicController = FindObjectOfType<IslandMusicController>();
        }
        
        if (islandMusicController != null)
        {
            Debug.Log("[GameManager] Stopping island music");
            islandMusicController.StopIslandMusic();
        }
    }

    // Called by StoryQuestManager or other systems
    public void EnterStoryMode()
    {
        if (gameplayUI) gameplayUI.SetActive(false);
        if (dockButton) dockButton.SetActive(false);
        if (surveyButton) surveyButton.SetActive(false);
        if (fishingUIPanel) fishingUIPanel.SetActive(false);
        if (trashUIPanel) trashUIPanel.SetActive(false);
    }

    public void ExitStoryMode()
    {
        if (gameplayUI) gameplayUI.SetActive(true);
        // Don’t force dock/survey/fishing here — they’ll come back naturally from triggers
    }

    // --- Lives change broadcast for shop/other UIs ---
    public event System.Action<int, int> onLivesChanged; // (currentLives, maxLives)

    // --- Quick helpers for repair/damage ---
    public int DamageTaken => Mathf.Clamp(maxLives - currentLives, 0, maxLives);

    public void RepairAllLives()
    {
        currentLives = maxLives;
        UpdateHeartsUI();   // will drive both hearts and the event below
    }
}
