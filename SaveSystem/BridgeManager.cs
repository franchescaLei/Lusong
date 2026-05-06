using UnityEngine;
using UnityEngine.UI;

namespace SaveSystem
{
    /// <summary>
    /// Manages persistent bridge components that survive scene transitions.
    /// Instead of recreating bridges, we keep them alive and just reconnect them to new UI elements.
    /// </summary>
    public class BridgeManager : MonoBehaviour
    {
        public static BridgeManager Instance { get; private set; }

        [Header("Persistent Bridge References")]
        public BoatInventoryBridge persistentBoatBridge;
        public RigInventoryBridge persistentRigBridge;
        public RigGearBridge persistentRigGearBridge;
        public CollectorRigBridge persistentCollectorBridge;

        [Header("Debug")]
        public bool showDebugMessages = true;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (showDebugMessages)
                    Debug.LogWarning("[BridgeManager] Duplicate BridgeManager detected, destroying duplicate");
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Clean up any duplicate persistent bridges
            CleanupDuplicateBridges();

            if (showDebugMessages)
                Debug.Log("[BridgeManager] Initialized as persistent singleton.");
        }

        /// <summary>
        /// Clean up any duplicate persistent bridges that might exist
        /// </summary>
        private void CleanupDuplicateBridges()
        {
            // Find all persistent bridges in the scene
            var allBoatBridges = FindObjectsOfType<BoatInventoryBridge>();
            var allRigBridges = FindObjectsOfType<RigInventoryBridge>();
            var allRigGearBridges = FindObjectsOfType<RigGearBridge>();
            var allCollectorBridges = FindObjectsOfType<CollectorRigBridge>();

            // Keep only the first persistent bridge of each type, destroy the rest
            bool foundFirstBoat = false;
            foreach (var bridge in allBoatBridges)
            {
                if (bridge.name.Contains("Persistent"))
                {
                    if (!foundFirstBoat)
                    {
                        foundFirstBoat = true;
                        if (showDebugMessages)
                            Debug.Log("[BridgeManager] Keeping first persistent BoatInventoryBridge");
                    }
                    else
                    {
                        if (showDebugMessages)
                            Debug.LogWarning($"[BridgeManager] Destroying duplicate persistent BoatInventoryBridge: {bridge.name}");
                        DestroyImmediate(bridge.gameObject);
                    }
                }
            }

            bool foundFirstRig = false;
            foreach (var bridge in allRigBridges)
            {
                if (bridge.name.Contains("Persistent"))
                {
                    if (!foundFirstRig)
                    {
                        foundFirstRig = true;
                        if (showDebugMessages)
                            Debug.Log("[BridgeManager] Keeping first persistent RigInventoryBridge");
                    }
                    else
                    {
                        if (showDebugMessages)
                            Debug.LogWarning($"[BridgeManager] Destroying duplicate persistent RigInventoryBridge: {bridge.name}");
                        DestroyImmediate(bridge.gameObject);
                    }
                }
            }

            bool foundFirstRigGear = false;
            foreach (var bridge in allRigGearBridges)
            {
                if (bridge.name.Contains("Persistent"))
                {
                    if (!foundFirstRigGear)
                    {
                        foundFirstRigGear = true;
                        if (showDebugMessages)
                            Debug.Log("[BridgeManager] Keeping first persistent RigGearBridge");
                    }
                    else
                    {
                        if (showDebugMessages)
                            Debug.LogWarning($"[BridgeManager] Destroying duplicate persistent RigGearBridge: {bridge.name}");
                        DestroyImmediate(bridge.gameObject);
                    }
                }
            }

            bool foundFirstCollector = false;
            foreach (var bridge in allCollectorBridges)
            {
                if (bridge.name.Contains("Persistent"))
                {
                    if (!foundFirstCollector)
                    {
                        foundFirstCollector = true;
                        if (showDebugMessages)
                            Debug.Log("[BridgeManager] Keeping first persistent CollectorRigBridge");
                    }
                    else
                    {
                        if (showDebugMessages)
                            Debug.LogWarning($"[BridgeManager] Destroying duplicate persistent CollectorRigBridge: {bridge.name}");
                        DestroyImmediate(bridge.gameObject);
                    }
                }
            }
        }

        /// <summary>
        /// Ensures all persistent bridge components are connected to the current scene's UI elements.
        /// This should be called after a scene load or when a UI panel is activated.
        /// </summary>
        public void EnsureBridgesExist()
        {
            if (showDebugMessages)
                Debug.Log("[BridgeManager] Ensuring persistent bridges are connected to current scene...");

            // Find the boat panel controller which contains the inventory UI
            var boatPanelController = FindObjectOfType<BoatPanelController>();
            if (boatPanelController == null)
            {
                if (showDebugMessages)
                    Debug.LogWarning("[BridgeManager] No BoatPanelController found in scene, skipping bridge connection");
                return;
            }

            // Get the tabs controller which has references to the bridges
            var tabsController = boatPanelController.tabs;
            if (tabsController == null)
            {
                if (showDebugMessages)
                    Debug.LogWarning("[BridgeManager] No InventoryTabsController found, skipping bridge connection");
                return;
            }

            // Connect CollectorRigBridge FIRST so it's available for RigInventoryBridge
            ConnectCollectorRigBridge();

            // Connect persistent bridges to new UI elements
            ConnectPersistentBridges(tabsController);

            if (showDebugMessages)
                Debug.Log("[BridgeManager] Persistent bridge connection completed");
        }

        private void ConnectPersistentBridges(InventoryTabsController tabsController)
        {
            // Connect BoatInventoryBridge
            ConnectBoatInventoryBridge(tabsController);

            // Connect RigInventoryBridge
            ConnectRigInventoryBridge(tabsController);

            // Connect RigGearBridge
            ConnectRigGearBridge(tabsController);
        }

        private void ConnectBoatInventoryBridge(InventoryTabsController tabsController)
        {
            // Create persistent bridge if it doesn't exist
            if (persistentBoatBridge == null)
            {
                // Check if there's already a persistent bridge in the scene
                var existingBridge = FindObjectOfType<BoatInventoryBridge>();
                if (existingBridge != null && existingBridge.name.Contains("Persistent"))
                {
                    if (showDebugMessages)
                        Debug.LogWarning("[BridgeManager] Found existing persistent BoatInventoryBridge, using it");
                    persistentBoatBridge = existingBridge;
                }
                else
                {
                    var bridgeGO = new GameObject("PersistentBoatInventoryBridge");
                    bridgeGO.transform.SetParent(transform); // Parent to BridgeManager
                    persistentBoatBridge = bridgeGO.AddComponent<BoatInventoryBridge>();
                    DontDestroyOnLoad(bridgeGO);
                    
                    if (showDebugMessages)
                        Debug.Log("[BridgeManager] Created persistent BoatInventoryBridge");
                }
            }

            // Connect to current scene's UI
            var inventoryUI = tabsController.inventoryUI;
            if (inventoryUI != null)
            {
                // Move the bridge to the UI GameObject
                persistentBoatBridge.transform.SetParent(inventoryUI.transform);
                
                // Reconnect references
                persistentBoatBridge.ui = inventoryUI;
                persistentBoatBridge.grid = inventoryUI.GetComponent<InventoryGrid>();
                persistentBoatBridge.global = GlobalInventoryManager.I;
                
                // Assign to tabs controller
                tabsController.boatBridge = persistentBoatBridge;
                
                // Self-repair to ensure all connections work
                persistentBoatBridge.SelfRepair();
                
                if (showDebugMessages)
                    Debug.Log($"[BridgeManager] Connected persistent BoatInventoryBridge to {inventoryUI.gameObject.name}");
            }
        }

        private void ConnectRigInventoryBridge(InventoryTabsController tabsController)
        {
            // Create persistent bridge if it doesn't exist
            if (persistentRigBridge == null)
            {
                // Check if there's already a persistent bridge in the scene
                var existingBridge = FindObjectOfType<RigInventoryBridge>();
                if (existingBridge != null && existingBridge.name.Contains("Persistent"))
                {
                    if (showDebugMessages)
                        Debug.LogWarning("[BridgeManager] Found existing persistent RigInventoryBridge, using it");
                    persistentRigBridge = existingBridge;
                }
                else
                {
                    var bridgeGO = new GameObject("PersistentRigInventoryBridge");
                    bridgeGO.transform.SetParent(transform); // Parent to BridgeManager
                    persistentRigBridge = bridgeGO.AddComponent<RigInventoryBridge>();
                    DontDestroyOnLoad(bridgeGO);
                    
                    if (showDebugMessages)
                        Debug.Log("[BridgeManager] Created persistent RigInventoryBridge");
                }
            }

            // Connect to current scene's UI
            var rigUI = tabsController.rigUI;
            if (rigUI != null)
            {
                // Move the bridge to the UI GameObject
                persistentRigBridge.transform.SetParent(rigUI.transform);
                
                // Reconnect references
                persistentRigBridge.ui = rigUI;
                persistentRigBridge.grid = rigUI.GetComponent<InventoryGrid>();
                persistentRigBridge.global = GlobalInventoryManager.I;
                persistentRigBridge.manager = EngineInventoryManager.I;
                
                // Assign to tabs controller
                tabsController.rigBridge = persistentRigBridge;
                
                // Connect the CollectorRigBridge to the RigInventoryBridge
                if (persistentCollectorBridge != null)
                {
                    persistentRigBridge.collectorBridge = persistentCollectorBridge;
                    if (showDebugMessages)
                        Debug.Log("[BridgeManager] Connected CollectorRigBridge to RigInventoryBridge");
                }
                
                if (showDebugMessages)
                    Debug.Log($"[BridgeManager] Connected persistent RigInventoryBridge to {rigUI.gameObject.name}");
            }
        }

        private void ConnectRigGearBridge(InventoryTabsController tabsController)
        {
            // Create persistent bridge if it doesn't exist
            if (persistentRigGearBridge == null)
            {
                // Check if there's already a persistent bridge in the scene
                var existingBridge = FindObjectOfType<RigGearBridge>();
                if (existingBridge != null && existingBridge.name.Contains("Persistent"))
                {
                    if (showDebugMessages)
                        Debug.LogWarning("[BridgeManager] Found existing persistent RigGearBridge, using it");
                    persistentRigGearBridge = existingBridge;
                }
                else
                {
                    var bridgeGO = new GameObject("PersistentRigGearBridge");
                    bridgeGO.transform.SetParent(transform); // Parent to BridgeManager
                    persistentRigGearBridge = bridgeGO.AddComponent<RigGearBridge>();
                    DontDestroyOnLoad(bridgeGO);
                    
                    if (showDebugMessages)
                        Debug.Log("[BridgeManager] Created persistent RigGearBridge");
                }
            }

            // Connect to current scene's UI
            var rigUI = tabsController.rigUI;
            if (rigUI != null)
            {
                // Move the bridge to the UI GameObject
                persistentRigGearBridge.transform.SetParent(rigUI.transform);
                
                // Reconnect references
                persistentRigGearBridge.ui = rigUI;
                persistentRigGearBridge.grid = rigUI.GetComponent<InventoryGrid>();
                persistentRigGearBridge.global = GlobalInventoryManager.I;
                persistentRigGearBridge.manager = RigGearInventoryManager.I;
                
                if (showDebugMessages)
                    Debug.Log($"[BridgeManager] Connected persistent RigGearBridge to {rigUI.gameObject.name}");
            }
        }

        /// <summary>
        /// Refreshes all active bridge components to ensure they display current data.
        /// </summary>
        public void RefreshAllBridges()
        {
            if (showDebugMessages)
                Debug.Log("[BridgeManager] Refreshing all persistent bridge components...");

            if (persistentBoatBridge != null && persistentBoatBridge.isActiveAndEnabled)
            {
                if (showDebugMessages)
                    Debug.Log("[BridgeManager] Refreshing persistent BoatInventoryBridge");
                persistentBoatBridge.RebuildFromGlobal();
            }

            if (persistentRigBridge != null && persistentRigBridge.isActiveAndEnabled)
            {
                if (showDebugMessages)
                    Debug.Log("[BridgeManager] Refreshing persistent RigInventoryBridge");
                persistentRigBridge.RebuildFromGlobal();
            }

            if (persistentRigGearBridge != null && persistentRigGearBridge.isActiveAndEnabled)
            {
                if (showDebugMessages)
                    Debug.Log("[BridgeManager] Refreshing persistent RigGearBridge");
                persistentRigGearBridge.RebuildFromGlobal();
            }

            if (showDebugMessages)
                Debug.Log("[BridgeManager] All persistent bridge components refreshed.");
        }

        private void ConnectCollectorRigBridge()
        {
            // Create persistent collector bridge if it doesn't exist
            if (persistentCollectorBridge == null)
            {
                // Check if there's already a persistent bridge in the scene
                var existingBridge = FindObjectOfType<CollectorRigBridge>();
                if (existingBridge != null && existingBridge.name.Contains("Persistent"))
                {
                    if (showDebugMessages)
                        Debug.LogWarning("[BridgeManager] Found existing persistent CollectorRigBridge, using it");
                    persistentCollectorBridge = existingBridge;
                }
                else
                {
                    var bridgeGO = new GameObject("PersistentCollectorRigBridge");
                    bridgeGO.transform.SetParent(transform); // Parent to BridgeManager
                    persistentCollectorBridge = bridgeGO.AddComponent<CollectorRigBridge>();
                    DontDestroyOnLoad(bridgeGO);
                    
                    if (showDebugMessages)
                        Debug.Log("[BridgeManager] Created persistent CollectorRigBridge");
                }
            }

            // Reconnect references
            if (persistentCollectorBridge != null)
            {
                // Auto-find CollectorDeployer if not assigned
                if (persistentCollectorBridge.deployer == null)
                {
                    persistentCollectorBridge.deployer = CollectorDeployer.Instance;
                }

                // Find and reconnect UI elements from the current scene
                var boatPanelController = FindObjectOfType<BoatPanelController>();
                if (boatPanelController != null && boatPanelController.tabs != null)
                {
                    var tabsController = boatPanelController.tabs;
                    var rigUI = tabsController.rigUI;
                    
                    if (rigUI != null)
                    {
                        // Find deploy button and container in the rig UI
                        var deployButton = rigUI.GetComponentInChildren<Button>();
                        var deployButtonContainer = deployButton?.transform.parent?.gameObject;
                        
                        if (deployButton != null)
                        {
                            persistentCollectorBridge.deployButton = deployButton;
                            if (showDebugMessages)
                                Debug.Log("[BridgeManager] Found and connected deploy button to CollectorRigBridge");
                        }
                        
                        if (deployButtonContainer != null)
                        {
                            persistentCollectorBridge.deployButtonContainer = deployButtonContainer;
                            if (showDebugMessages)
                                Debug.Log("[BridgeManager] Found and connected deploy button container to CollectorRigBridge");
                        }
                    }
                }

                // Reconnect button listeners
                if (persistentCollectorBridge.deployButton != null)
                {
                    persistentCollectorBridge.deployButton.onClick.RemoveAllListeners();
                    persistentCollectorBridge.deployButton.onClick.AddListener(persistentCollectorBridge.OnDeployButtonClicked);
                }

                if (showDebugMessages)
                    Debug.Log("[BridgeManager] Connected persistent CollectorRigBridge with UI elements");
            }
        }
    }
}