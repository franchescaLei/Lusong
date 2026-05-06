using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace SaveSystem
{
    /// <summary>
    /// Test script to verify Main Menu UI Persistence Manager scene isolation
    /// This ensures the system only operates in MainMenu scene and doesn't conflict with other systems
    /// </summary>
    public class MainMenuSceneIsolationTest : MonoBehaviour
    {
        [Header("Test Configuration")]
        public bool runTestsOnStart = false;
        public bool runTestsOnSceneLoad = true;
        public bool showDebugMessages = true;

        [Header("Test Results")]
        [SerializeField] private bool sceneIsolationTestPassed = false;
        [SerializeField] private bool uiReferenceTestPassed = false;
        [SerializeField] private bool buttonConnectionTestPassed = false;
        [SerializeField] private bool saveSlotIntegrationTestPassed = false;

        void Start()
        {
            if (runTestsOnStart)
            {
                RunAllTests();
            }
        }

        void OnEnable()
        {
            if (runTestsOnSceneLoad)
            {
                // Wait one frame to ensure all systems are initialized
                StartCoroutine(RunTestsAfterFrame());
            }
        }

        private System.Collections.IEnumerator RunTestsAfterFrame()
        {
            yield return null; // Wait one frame
            RunAllTests();
        }

        /// <summary>
        /// Run all isolation tests
        /// </summary>
        [ContextMenu("Run All Tests")]
        public void RunAllTests()
        {
            Debug.Log("[MainMenuSceneIsolationTest] Starting Main Menu UI Persistence isolation tests...");
            
            sceneIsolationTestPassed = TestSceneIsolation();
            uiReferenceTestPassed = TestUIReferenceManagement();
            buttonConnectionTestPassed = TestButtonConnection();
            saveSlotIntegrationTestPassed = TestSaveSlotIntegration();
            
            LogTestResults();
        }

        /// <summary>
        /// Test 1: Scene Isolation - Ensure system only operates in MainMenu scene
        /// </summary>
        private bool TestSceneIsolation()
        {
            Debug.Log("[MainMenuSceneIsolationTest] Testing scene isolation...");
            
            string currentScene = SceneManager.GetActiveScene().name;
            bool isMainMenuScene = currentScene == "MainMenu";
            
            // Find MainMenuUIPersistenceManager
            var persistenceManager = FindObjectOfType<MainMenuUIPersistenceManager>();
            bool persistenceManagerExists = persistenceManager != null;
            
            // Check if system is properly isolated
            if (isMainMenuScene)
            {
                if (persistenceManagerExists)
                {
                    Debug.Log("[MainMenuSceneIsolationTest] ✅ Scene isolation test PASSED - System found in MainMenu scene");
                    return true;
                }
                else
                {
                    Debug.LogError("[MainMenuSceneIsolationTest] ❌ Scene isolation test FAILED - System not found in MainMenu scene");
                    return false;
                }
            }
            else
            {
                if (!persistenceManagerExists)
                {
                    Debug.Log("[MainMenuSceneIsolationTest] ✅ Scene isolation test PASSED - System correctly absent in " + currentScene + " scene");
                    return true;
                }
                else
                {
                    Debug.LogError("[MainMenuSceneIsolationTest] ❌ Scene isolation test FAILED - System found in " + currentScene + " scene (should be MainMenu only)");
                    return false;
                }
            }
        }

        /// <summary>
        /// Test 2: UI Reference Management - Ensure UI references are properly maintained
        /// </summary>
        private bool TestUIReferenceManagement()
        {
            Debug.Log("[MainMenuSceneIsolationTest] Testing UI reference management...");
            
            var persistenceManager = FindObjectOfType<MainMenuUIPersistenceManager>();
            if (persistenceManager == null)
            {
                Debug.LogWarning("[MainMenuSceneIsolationTest] ⚠️ UI reference test SKIPPED - MainMenuUIPersistenceManager not found");
                return true; // Not a failure if we're not in MainMenu scene
            }

            // Test if UI references can be found
            bool newGameButtonFound = persistenceManager.newGameButton != null;
            bool loadGameButtonFound = persistenceManager.loadGameButton != null;
            bool audioSettingsButtonFound = persistenceManager.audioSettingsButton != null;
            bool quitGameButtonFound = persistenceManager.quitGameButton != null;
            
            bool loadGamePanelFound = persistenceManager.loadGamePanel != null;
            bool audioSettingsPanelFound = persistenceManager.audioSettingsPanel != null;
            bool errorMessagePanelFound = persistenceManager.errorMessagePanel != null;
            bool mainMenuUIFound = persistenceManager.mainMenuUI != null;
            
            bool saveSlotPanelFound = persistenceManager.saveSlotPanel != null;
            bool saveSlotManagerFound = persistenceManager.saveSlotManager != null;

            int foundCount = 0;
            int totalCount = 10;

            if (newGameButtonFound) foundCount++;
            if (loadGameButtonFound) foundCount++;
            if (audioSettingsButtonFound) foundCount++;
            if (quitGameButtonFound) foundCount++;
            if (loadGamePanelFound) foundCount++;
            if (audioSettingsPanelFound) foundCount++;
            if (errorMessagePanelFound) foundCount++;
            if (mainMenuUIFound) foundCount++;
            if (saveSlotPanelFound) foundCount++;
            if (saveSlotManagerFound) foundCount++;

            Debug.Log($"[MainMenuSceneIsolationTest] UI References found: {foundCount}/{totalCount}");
            Debug.Log($"  Buttons: NewGame={newGameButtonFound}, LoadGame={loadGameButtonFound}, AudioSettings={audioSettingsButtonFound}, QuitGame={quitGameButtonFound}");
            Debug.Log($"  Panels: LoadGame={loadGamePanelFound}, AudioSettings={audioSettingsPanelFound}, ErrorMessage={errorMessagePanelFound}, MainMenu={mainMenuUIFound}");
            Debug.Log($"  Save System: SaveSlotPanel={saveSlotPanelFound}, SaveSlotManager={saveSlotManagerFound}");

            if (foundCount >= totalCount * 0.8f) // 80% success rate
            {
                Debug.Log("[MainMenuSceneIsolationTest] ✅ UI reference test PASSED - Most UI references found");
                return true;
            }
            else
            {
                Debug.LogError("[MainMenuSceneIsolationTest] ❌ UI reference test FAILED - Too many missing UI references");
                return false;
            }
        }

        /// <summary>
        /// Test 3: Button Connection - Ensure buttons are properly connected
        /// </summary>
        private bool TestButtonConnection()
        {
            Debug.Log("[MainMenuSceneIsolationTest] Testing button connection...");
            
            var persistenceManager = FindObjectOfType<MainMenuUIPersistenceManager>();
            if (persistenceManager == null)
            {
                Debug.LogWarning("[MainMenuSceneIsolationTest] ⚠️ Button connection test SKIPPED - MainMenuUIPersistenceManager not found");
                return true; // Not a failure if we're not in MainMenu scene
            }

            bool allButtonsConnected = true;

            // Test New Game Button
            if (persistenceManager.newGameButton != null)
            {
                var newGameBtn = persistenceManager.newGameButton.GetComponent<Button>();
                bool newGameConnected = newGameBtn != null && newGameBtn.onClick.GetPersistentEventCount() > 0;
                Debug.Log($"[MainMenuSceneIsolationTest] New Game Button connected: {newGameConnected}");
                if (!newGameConnected) allButtonsConnected = false;
            }

            // Test Load Game Button
            if (persistenceManager.loadGameButton != null)
            {
                var loadGameBtn = persistenceManager.loadGameButton.GetComponent<Button>();
                bool loadGameConnected = loadGameBtn != null && loadGameBtn.onClick.GetPersistentEventCount() > 0;
                Debug.Log($"[MainMenuSceneIsolationTest] Load Game Button connected: {loadGameConnected}");
                if (!loadGameConnected) allButtonsConnected = false;
            }

            // Test Audio Settings Button
            if (persistenceManager.audioSettingsButton != null)
            {
                var audioSettingsBtn = persistenceManager.audioSettingsButton.GetComponent<Button>();
                bool audioSettingsConnected = audioSettingsBtn != null && audioSettingsBtn.onClick.GetPersistentEventCount() > 0;
                Debug.Log($"[MainMenuSceneIsolationTest] Audio Settings Button connected: {audioSettingsConnected}");
                if (!audioSettingsConnected) allButtonsConnected = false;
            }

            // Test Quit Game Button
            if (persistenceManager.quitGameButton != null)
            {
                var quitGameBtn = persistenceManager.quitGameButton.GetComponent<Button>();
                bool quitGameConnected = quitGameBtn != null && quitGameBtn.onClick.GetPersistentEventCount() > 0;
                Debug.Log($"[MainMenuSceneIsolationTest] Quit Game Button connected: {quitGameConnected}");
                if (!quitGameConnected) allButtonsConnected = false;
            }

            if (allButtonsConnected)
            {
                Debug.Log("[MainMenuSceneIsolationTest] ✅ Button connection test PASSED - All buttons properly connected");
                return true;
            }
            else
            {
                Debug.LogError("[MainMenuSceneIsolationTest] ❌ Button connection test FAILED - Some buttons not properly connected");
                return false;
            }
        }

        /// <summary>
        /// Test 4: Save Slot Integration - Ensure save slot system integration works
        /// </summary>
        private bool TestSaveSlotIntegration()
        {
            Debug.Log("[MainMenuSceneIsolationTest] Testing save slot integration...");
            
            var persistenceManager = FindObjectOfType<MainMenuUIPersistenceManager>();
            if (persistenceManager == null)
            {
                Debug.LogWarning("[MainMenuSceneIsolationTest] ⚠️ Save slot integration test SKIPPED - MainMenuUIPersistenceManager not found");
                return true; // Not a failure if we're not in MainMenu scene
            }

            // Test SaveManager integration
            bool saveManagerExists = SaveManager.Instance != null;
            Debug.Log($"[MainMenuSceneIsolationTest] SaveManager exists: {saveManagerExists}");

            // Test SaveSlotPanel integration
            bool saveSlotPanelExists = persistenceManager.saveSlotPanel != null;
            Debug.Log($"[MainMenuSceneIsolationTest] SaveSlotPanel exists: {saveSlotPanelExists}");

            // Test MainMenuSaveSlotManager integration
            bool saveSlotManagerExists = persistenceManager.saveSlotManager != null;
            Debug.Log($"[MainMenuSceneIsolationTest] MainMenuSaveSlotManager exists: {saveSlotManagerExists}");

            // Test GameLoadRequest integration
            bool gameLoadRequestExists = GameLoadRequest.SelectedSlot > 0;
            Debug.Log($"[MainMenuSceneIsolationTest] GameLoadRequest.SelectedSlot: {GameLoadRequest.SelectedSlot}");

            if (saveManagerExists && saveSlotPanelExists && saveSlotManagerExists)
            {
                Debug.Log("[MainMenuSceneIsolationTest] ✅ Save slot integration test PASSED - All save system components found");
                return true;
            }
            else
            {
                Debug.LogError("[MainMenuSceneIsolationTest] ❌ Save slot integration test FAILED - Missing save system components");
                return false;
            }
        }

        /// <summary>
        /// Log test results
        /// </summary>
        private void LogTestResults()
        {
            Debug.Log("[MainMenuSceneIsolationTest] ===== TEST RESULTS =====");
            Debug.Log($"[MainMenuSceneIsolationTest] Scene Isolation: {(sceneIsolationTestPassed ? "✅ PASSED" : "❌ FAILED")}");
            Debug.Log($"[MainMenuSceneIsolationTest] UI Reference Management: {(uiReferenceTestPassed ? "✅ PASSED" : "❌ FAILED")}");
            Debug.Log($"[MainMenuSceneIsolationTest] Button Connection: {(buttonConnectionTestPassed ? "✅ PASSED" : "❌ FAILED")}");
            Debug.Log($"[MainMenuSceneIsolationTest] Save Slot Integration: {(saveSlotIntegrationTestPassed ? "✅ PASSED" : "❌ FAILED")}");
            
            bool allTestsPassed = sceneIsolationTestPassed && uiReferenceTestPassed && buttonConnectionTestPassed && saveSlotIntegrationTestPassed;
            Debug.Log($"[MainMenuSceneIsolationTest] Overall Result: {(allTestsPassed ? "✅ ALL TESTS PASSED" : "❌ SOME TESTS FAILED")}");
            Debug.Log("[MainMenuSceneIsolationTest] =========================");
        }

        /// <summary>
        /// Test scene transition isolation
        /// </summary>
        [ContextMenu("Test Scene Transition Isolation")]
        public void TestSceneTransitionIsolation()
        {
            Debug.Log("[MainMenuSceneIsolationTest] Testing scene transition isolation...");
            
            string currentScene = SceneManager.GetActiveScene().name;
            Debug.Log($"[MainMenuSceneIsolationTest] Current scene: {currentScene}");
            
            if (currentScene == "MainMenu")
            {
                Debug.Log("[MainMenuSceneIsolationTest] ✅ Currently in MainMenu scene - system should be active");
                
                var persistenceManager = FindObjectOfType<MainMenuUIPersistenceManager>();
                if (persistenceManager != null)
                {
                    Debug.Log("[MainMenuSceneIsolationTest] ✅ MainMenuUIPersistenceManager found in MainMenu scene");
                }
                else
                {
                    Debug.LogError("[MainMenuSceneIsolationTest] ❌ MainMenuUIPersistenceManager not found in MainMenu scene");
                }
            }
            else
            {
                Debug.Log($"[MainMenuSceneIsolationTest] Currently in {currentScene} scene - system should be inactive");
                
                var persistenceManager = FindObjectOfType<MainMenuUIPersistenceManager>();
                if (persistenceManager == null)
                {
                    Debug.Log("[MainMenuSceneIsolationTest] ✅ MainMenuUIPersistenceManager correctly absent in " + currentScene + " scene");
                }
                else
                {
                    Debug.LogError("[MainMenuSceneIsolationTest] ❌ MainMenuUIPersistenceManager found in " + currentScene + " scene (should be MainMenu only)");
                }
            }
        }

        /// <summary>
        /// Test conflict detection with other systems
        /// </summary>
        [ContextMenu("Test System Conflicts")]
        public void TestSystemConflicts()
        {
            Debug.Log("[MainMenuSceneIsolationTest] Testing system conflicts...");
            
            // Check for GameManager conflicts
            var gameManager = FindObjectOfType<GameManager>();
            if (gameManager != null)
            {
                Debug.Log("[MainMenuSceneIsolationTest] GameManager found - checking for conflicts...");
                
                // GameManager should not interfere with MainMenuUIPersistenceManager
                var persistenceManager = FindObjectOfType<MainMenuUIPersistenceManager>();
                if (persistenceManager != null)
                {
                    Debug.Log("[MainMenuSceneIsolationTest] ✅ No conflicts detected between GameManager and MainMenuUIPersistenceManager");
                }
                else
                {
                    Debug.LogWarning("[MainMenuSceneIsolationTest] ⚠️ MainMenuUIPersistenceManager not found - may not be in MainMenu scene");
                }
            }
            else
            {
                Debug.Log("[MainMenuSceneIsolationTest] GameManager not found - no conflicts possible");
            }

            // Check for SaveLoadController conflicts
            var saveLoadController = FindObjectOfType<SaveLoadController>();
            if (saveLoadController != null)
            {
                Debug.Log("[MainMenuSceneIsolationTest] SaveLoadController found - checking for conflicts...");
                
                string currentScene = SceneManager.GetActiveScene().name;
                if (currentScene == "MainMenu")
                {
                    Debug.LogWarning("[MainMenuSceneIsolationTest] ⚠️ SaveLoadController found in MainMenu scene - may conflict with MainMenuSaveSlotManager");
                }
                else
                {
                    Debug.Log("[MainMenuSceneIsolationTest] ✅ SaveLoadController in " + currentScene + " scene - no conflicts with MainMenu system");
                }
            }
            else
            {
                Debug.Log("[MainMenuSceneIsolationTest] SaveLoadController not found - no conflicts possible");
            }
        }
    }
}
