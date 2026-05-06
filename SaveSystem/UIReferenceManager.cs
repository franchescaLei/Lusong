using UnityEngine;
using TMPro;

namespace SaveSystem
{
    /// <summary>
    /// Helper script to manage UI references for the GameManager after scene loading
    /// Attach this to a GameObject in your scene and assign UI references here
    /// </summary>
    public class UIReferenceManager : MonoBehaviour
    {
        [Header("UI References")]
        public GameObject gameplayUI;
        public GameObject deathScreen;
        public GameObject surveyButton;
        public GameObject fishingUIPanel;
        public GameObject trashUIPanel;
        public GameObject oilUIPanel;
        public GameObject collectorUIPanel;
        public GameObject dockButton;
        
        [Header("Text References")]
        public TMP_Text dayText;
        public TMP_Text clockText;
        public TMPro.TextMeshProUGUI stockText;
        public TMP_Text fishingDayText;
        public TMP_Text fishingClockText;
        public TMPro.TextMeshProUGUI trashStockText;
        public TMP_Text trashDayText;
        public TMP_Text trashClockText;
        public TMPro.TextMeshProUGUI oilStockText;
        public TMP_Text oilDayText;
        public TMP_Text oilClockText;
        public TMP_Text islandDayText;
        public TMP_Text islandClockText;
        
        [Header("Player References")]
        public GameObject player;
        public Transform playerSpawnPoint;
        
        [Header("UI Parent")]
        public RectTransform uiParent;
        
        [Header("Heart Icons")]
        public GameObject[] heartIcons;
        
        [Header("Minigame UI References")]
        public FishingMinigameUI fishingMinigameUI;
        public TrashCollectionMinigameUI trashMinigameUI;
        public OilCollectionMinigameUI oilMinigameUI;
        public CollectorUI collectorUI;
        public GameplayUIButtons gameplayUIButtons;
        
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
        
        [Header("Camera")]
        public CameraFollowSimple cameraFollow;

        void Start()
        {
            // Automatically assign references to GameManager when this script starts
            AssignReferencesToGameManager();
        }

        /// <summary>
        /// Assigns all UI references to the GameManager
        /// </summary>
        public void AssignReferencesToGameManager()
        {
            if (GameManager.Instance == null)
            {
                Debug.LogWarning("[UIReferenceManager] GameManager.Instance is null, cannot assign references");
                return;
            }

            Debug.Log("[UIReferenceManager] Assigning UI references to GameManager...");

            // Use reflection to assign all the fields
            var gameManagerType = typeof(GameManager);
            var fields = gameManagerType.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

            foreach (var field in fields)
            {
                var correspondingField = this.GetType().GetField(field.Name);
                if (correspondingField != null)
                {
                    var value = correspondingField.GetValue(this);
                    if (value != null)
                    {
                        field.SetValue(GameManager.Instance, value);
                        string valueName = value is UnityEngine.Object ? (value as UnityEngine.Object).name : value.ToString();
                        Debug.Log($"[UIReferenceManager] Assigned {field.Name}: {valueName}");
                    }
                }
            }

            Debug.Log("[UIReferenceManager] UI references assigned to GameManager");
            
            // Auto-connect pollution system after assigning references
            ConnectPollutionSystem();
        }

        /// <summary>
        /// Manually trigger reference assignment (can be called from inspector)
        /// </summary>
        [ContextMenu("Assign References to GameManager")]
        public void ManualAssignReferences()
        {
            AssignReferencesToGameManager();
        }

        /// <summary>
        /// Find and auto-assign references by name/tag
        /// </summary>
        [ContextMenu("Auto-Find References")]
        public void AutoFindReferences()
        {
            Debug.Log("[UIReferenceManager] Auto-finding UI references...");

            // Find UI elements by name
            gameplayUI = GameObject.Find("GameplayUI");
            deathScreen = GameObject.Find("DeathScreen");
            surveyButton = GameObject.Find("SurveyButton");
            fishingUIPanel = GameObject.Find("FishingUIPanel");
            trashUIPanel = GameObject.Find("TrashUIPanel");
            oilUIPanel = GameObject.Find("OilUIPanel");
            dockButton = GameObject.Find("DockButton");

            // Find text elements
            var dayGO = GameObject.Find("DayText");
            if (dayGO != null) dayText = dayGO.GetComponent<TMP_Text>();

            var clockGO = GameObject.Find("ClockText");
            if (clockGO != null) clockText = clockGO.GetComponent<TMP_Text>();

            var stockGO = GameObject.Find("StockText");
            if (stockGO != null) stockText = stockGO.GetComponent<TMPro.TextMeshProUGUI>();

            // Find player
            player = GameObject.FindWithTag("Player");
            var spawnGO = GameObject.Find("PlayerSpawnPoint");
            if (spawnGO != null) playerSpawnPoint = spawnGO.transform;

            // Find UI parent
            var canvas = FindObjectOfType<Canvas>();
            if (canvas != null) uiParent = canvas.GetComponent<RectTransform>();

            // Find heart icons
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

            // Find minigame UI references
            fishingMinigameUI = FindObjectOfType<FishingMinigameUI>();
            trashMinigameUI = FindObjectOfType<TrashCollectionMinigameUI>();
            oilMinigameUI = FindObjectOfType<OilCollectionMinigameUI>();
            gameplayUIButtons = FindObjectOfType<GameplayUIButtons>();

            // Find pollution system components
            pollutionHUDBinder = FindObjectOfType<PollutionHUDBinder>();
            pollutionSource = FindObjectOfType<GameManagerPollutionSource>();
            pollutionMeterUI = GameObject.Find("Pollution");
            pollutionUnlockListener = FindObjectOfType<PollutionMeterUnlockListener>();

            // Find karma system components
            karmaHUDBinder = FindObjectOfType<KarmaHUDBinder>();
            karmaSource = FindObjectOfType<GameManagerKarmaSource>();
            karmaMeterUI = GameObject.Find("Karma");
            karmaUnlockListener = FindObjectOfType<KarmaMeterUnlockListener>();

            // Find camera follow
            cameraFollow = FindObjectOfType<CameraFollowSimple>();

            Debug.Log("[UIReferenceManager] Auto-find completed");
        }

        /// <summary>
        /// Auto-connect pollution and karma system components
        /// </summary>
        [ContextMenu("Connect Pollution System")]
        public void ConnectPollutionSystem()
        {
            Debug.Log("[UIReferenceManager] Connecting pollution and karma system components...");

            // Connect pollution source to pollution HUD binder
            if (pollutionHUDBinder != null && pollutionSource != null)
            {
                pollutionHUDBinder.source = pollutionSource;
                Debug.Log("[UIReferenceManager] Connected pollution source to HUD binder");
            }
            else
            {
                Debug.LogWarning("[UIReferenceManager] Missing pollution components - HUD Binder: " + (pollutionHUDBinder != null) + ", Source: " + (pollutionSource != null));
            }

            // Connect GameManager to pollution source
            if (pollutionSource != null && GameManager.Instance != null)
            {
                pollutionSource.target = GameManager.Instance;
                Debug.Log("[UIReferenceManager] Connected GameManager to pollution source");
            }

            // Connect karma source to karma HUD binder
            if (karmaHUDBinder != null && karmaSource != null)
            {
                karmaHUDBinder.source = karmaSource;
                Debug.Log("[UIReferenceManager] Connected karma source to HUD binder");
            }
            else
            {
                Debug.LogWarning("[UIReferenceManager] Missing karma components - HUD Binder: " + (karmaHUDBinder != null) + ", Source: " + (karmaSource != null));
            }

            // Connect GameManager to karma source
            if (karmaSource != null && GameManager.Instance != null)
            {
                karmaSource.target = GameManager.Instance;
                Debug.Log("[UIReferenceManager] Connected GameManager to karma source");
            }

            // Connect unlock listeners to their respective UI objects
            if (pollutionUnlockListener != null && pollutionMeterUI != null)
            {
                pollutionUnlockListener.pollutionMeterUI = pollutionMeterUI;
                Debug.Log("[UIReferenceManager] Connected pollution unlock listener to UI");
            }

            if (karmaUnlockListener != null && karmaMeterUI != null)
            {
                karmaUnlockListener.karmaMeterUI = karmaMeterUI;
                Debug.Log("[UIReferenceManager] Connected karma unlock listener to UI");
            }

            Debug.Log("[UIReferenceManager] Pollution and karma system connection completed");
        }

        /// <summary>
        /// Auto-connect karma system components only
        /// </summary>
        [ContextMenu("Connect Karma System")]
        public void ConnectKarmaSystem()
        {
            Debug.Log("[UIReferenceManager] Connecting karma system components...");

            // Connect karma source to karma HUD binder
            if (karmaHUDBinder != null && karmaSource != null)
            {
                karmaHUDBinder.source = karmaSource;
                Debug.Log("[UIReferenceManager] Connected karma source to HUD binder");
            }
            else
            {
                Debug.LogWarning("[UIReferenceManager] Missing karma components - HUD Binder: " + (karmaHUDBinder != null) + ", Source: " + (karmaSource != null));
            }

            // Connect GameManager to karma source
            if (karmaSource != null && GameManager.Instance != null)
            {
                karmaSource.target = GameManager.Instance;
                Debug.Log("[UIReferenceManager] Connected GameManager to karma source");
            }

            Debug.Log("[UIReferenceManager] Karma system connection completed");
        }
    }
}
