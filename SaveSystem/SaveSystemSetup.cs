using UnityEngine;

namespace SaveSystem
{
    /// <summary>
    /// Helper script to automatically setup the save system in scenes
    /// </summary>
    public class SaveSystemSetup : MonoBehaviour
    {
        [Header("Auto Setup")]
        public bool setupOnAwake = true;
        public bool createMissingComponents = true;

        void Awake()
        {
            if (setupOnAwake)
            {
                SetupSaveSystem();
            }
        }

        /// <summary>
        /// Setup the save system components
        /// </summary>
        [ContextMenu("Setup Save System")]
        public void SetupSaveSystem()
        {
            SetupSaveManager();
            SetupBridgeComponents();
            SetupSaveLoadController();
        }

        private void SetupSaveManager()
        {
            if (SaveManager.Instance == null)
            {
                var saveManagerGO = new GameObject("SaveManager");
                saveManagerGO.AddComponent<SaveManager>();
                Debug.Log("[SaveSystemSetup] Created SaveManager");
            }
        }

        private void SetupBridgeComponents()
        {
            if (QuestDataBridge.Instance == null)
            {
                var questBridgeGO = new GameObject("QuestDataBridge");
                questBridgeGO.AddComponent<QuestDataBridge>();
                Debug.Log("[SaveSystemSetup] Created QuestDataBridge");
            }

            if (BridgeManager.Instance == null)
            {
                var bridgeManagerGO = new GameObject("BridgeManager");
                bridgeManagerGO.AddComponent<BridgeManager>();
                Debug.Log("[SaveSystemSetup] Created BridgeManager");
            }

            if (InventoryDataBridge.Instance == null)
            {
                var inventoryBridgeGO = new GameObject("InventoryDataBridge");
                inventoryBridgeGO.AddComponent<InventoryDataBridge>();
                Debug.Log("[SaveSystemSetup] Created InventoryDataBridge");
            }

            if (NPCDataBridge.Instance == null)
            {
                var npcBridgeGO = new GameObject("NPCDataBridge");
                npcBridgeGO.AddComponent<NPCDataBridge>();
                Debug.Log("[SaveSystemSetup] Created NPCDataBridge");
            }
        }

        private void SetupSaveLoadController()
        {
            if (FindFirstObjectByType<SaveLoadController>() == null)
            {
                var controllerGO = new GameObject("SaveLoadController");
                controllerGO.AddComponent<SaveLoadController>();
                Debug.Log("[SaveSystemSetup] Created SaveLoadController");
            }
        }

        /// <summary>
        /// Create a basic save slot UI prefab
        /// </summary>
        [ContextMenu("Create Save Slot UI Prefab")]
        public void CreateSaveSlotUIPrefab()
        {
            // This would create a prefab programmatically
            // For now, just log instructions
            Debug.Log("[SaveSystemSetup] To create SaveSlotUI prefab:");
            Debug.Log("1. Create a UI Panel");
            Debug.Log("2. Add horizontal layout group");
            Debug.Log("3. Add text elements for slot info");
            Debug.Log("4. Add buttons for actions");
            Debug.Log("5. Add SaveSlotUI component");
            Debug.Log("6. Assign all references");
            Debug.Log("7. Save as prefab");
        }

        /// <summary>
        /// Create a basic save slot panel prefab
        /// </summary>
        [ContextMenu("Create Save Slot Panel Prefab")]
        public void CreateSaveSlotPanelPrefab()
        {
            Debug.Log("[SaveSystemSetup] To create SaveSlotPanel prefab:");
            Debug.Log("1. Create a UI Canvas");
            Debug.Log("2. Add a panel with vertical layout group");
            Debug.Log("3. Add title text");
            Debug.Log("4. Add close button");
            Debug.Log("5. Add SaveSlotPanel component");
            Debug.Log("6. Assign all references");
            Debug.Log("7. Save as prefab");
        }

        /// <summary>
        /// Test the save system
        /// </summary>
        [ContextMenu("Test Save System")]
        public void TestSaveSystem()
        {
            if (SaveManager.Instance == null)
            {
                Debug.LogError("[SaveSystemSetup] SaveManager not found!");
                return;
            }

            // Test save
            bool saveSuccess = SaveManager.Instance.SaveGame(1);
            Debug.Log($"[SaveSystemSetup] Test save: {(saveSuccess ? "SUCCESS" : "FAILED")}");

            // Test load
            bool loadSuccess = SaveManager.Instance.LoadGame(1);
            Debug.Log($"[SaveSystemSetup] Test load: {(loadSuccess ? "SUCCESS" : "FAILED")}");

            // Test metadata
            var metadata = SaveManager.Instance.GetSaveMetadata(1);
            if (metadata != null)
            {
                Debug.Log($"[SaveSystemSetup] Metadata: Day {metadata.dayLabel}, Coins {metadata.coins}");
            }
        }
    }
}
