using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SaveSystem
{
    /// <summary>
    /// Debug script to help test save/load functionality
    /// </summary>
    public class SaveLoadDebugger : MonoBehaviour
    {
        [Header("Debug UI")]
        public Button testSaveButton;
        public Button testLoadButton;
        public Button clearSavesButton;
        public TextMeshProUGUI debugText;
        public TextMeshProUGUI saveInfoText;

        [Header("Test Data")]
        public int testCoins = 100;
        public int testDay = 5;
        public float testTimeOfDay = 0.5f;

        void Start()
        {
            SetupButtons();
            UpdateDebugInfo();
        }

        void SetupButtons()
        {
            if (testSaveButton != null)
                testSaveButton.onClick.AddListener(TestSave);
            
            if (testLoadButton != null)
                testLoadButton.onClick.AddListener(TestLoad);
            
            if (clearSavesButton != null)
                clearSavesButton.onClick.AddListener(ClearAllSaves);
        }

        void Update()
        {
            UpdateDebugInfo();
        }

        void UpdateDebugInfo()
        {
            if (debugText == null) return;

            var gm = GameManager.Instance;
            var sm = SaveManager.Instance;
            
            string info = "=== SAVE/LOAD DEBUG INFO ===\n";
            
            if (gm != null)
            {
                info += $"GameManager: FOUND\n";
                info += $"  Day: {gm.currentDay}\n";
                info += $"  Time: {gm.timeOfDay:F2}\n";
                info += $"  Lives: {gm.currentLives}/{gm.maxLives}\n";
                info += $"  Pollution: {gm.pollutionLevel:F1}\n";
                info += $"  Karma: {gm.karmaLevel:F1}\n";
            }
            else
            {
                info += "GameManager: NOT FOUND\n";
            }

            if (sm != null)
            {
                info += $"SaveManager: FOUND\n";
                info += $"  Max Slots: {sm.maxSaveSlots}\n";
                
                for (int i = 1; i <= sm.maxSaveSlots; i++)
                {
                    bool exists = sm.SaveExists(i);
                    var metadata = sm.GetSaveMetadata(i);
                    info += $"  Slot {i}: {(exists ? "EXISTS" : "EMPTY")}";
                    if (metadata != null)
                    {
                        info += $" - {metadata.dayLabel} {metadata.timeLabel}";
                    }
                    info += "\n";
                }
            }
            else
            {
                info += "SaveManager: NOT FOUND\n";
            }

            var coinsManager = PlayerCoinsManager.Instance;
            if (coinsManager != null)
            {
                info += $"PlayerCoinsManager: FOUND - Coins: {coinsManager.Coins}\n";
            }
            else
            {
                info += "PlayerCoinsManager: NOT FOUND\n";
            }

            info += $"\nTime Scale: {Time.timeScale}\n";
            info += $"Persistent Data Path: {Application.persistentDataPath}\n";

            debugText.text = info;
        }

        public void TestSave()
        {
            Debug.Log("[SaveLoadDebugger] Testing save...");
            
            // Set some test data
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.currentDay = testDay;
                gm.timeOfDay = testTimeOfDay;
                gm.currentLives = 2;
                gm.pollutionLevel = 25f;
                gm.karmaLevel = 10f;
                Debug.Log($"[SaveLoadDebugger] Set test data - Day: {testDay}, Time: {testTimeOfDay}");
            }

            var coinsManager = PlayerCoinsManager.Instance;
            if (coinsManager != null)
            {
                coinsManager.SetCoins(testCoins);
                Debug.Log($"[SaveLoadDebugger] Set test coins: {testCoins}");
            }

            // Save to slot 1
            var sm = SaveManager.Instance;
            if (sm != null)
            {
                bool success = sm.SaveGame(1);
                if (success)
                {
                    Debug.Log("[SaveLoadDebugger] Test save successful!");
                    if (saveInfoText != null)
                        saveInfoText.text = "Last Save: SUCCESS";
                }
                else
                {
                    Debug.LogError("[SaveLoadDebugger] Test save failed!");
                    if (saveInfoText != null)
                        saveInfoText.text = "Last Save: FAILED";
                }
            }
            else
            {
                Debug.LogError("[SaveLoadDebugger] SaveManager not found!");
            }
        }

        public void TestLoad()
        {
            Debug.Log("[SaveLoadDebugger] Testing load...");
            
            var sm = SaveManager.Instance;
            if (sm != null)
            {
                bool success = sm.LoadGame(1);
                if (success)
                {
                    Debug.Log("[SaveLoadDebugger] Test load successful!");
                    if (saveInfoText != null)
                        saveInfoText.text = "Last Load: SUCCESS";
                }
                else
                {
                    Debug.LogError("[SaveLoadDebugger] Test load failed!");
                    if (saveInfoText != null)
                        saveInfoText.text = "Last Load: FAILED";
                }
            }
            else
            {
                Debug.LogError("[SaveLoadDebugger] SaveManager not found!");
            }
        }

        public void ClearAllSaves()
        {
            Debug.Log("[SaveLoadDebugger] Clearing all saves...");
            
            var sm = SaveManager.Instance;
            if (sm != null)
            {
                for (int i = 1; i <= sm.maxSaveSlots; i++)
                {
                    sm.DeleteSave(i);
                }
                Debug.Log("[SaveLoadDebugger] All saves cleared!");
                if (saveInfoText != null)
                    saveInfoText.text = "All saves cleared";
            }
            else
            {
                Debug.LogError("[SaveLoadDebugger] SaveManager not found!");
            }
        }
    }
}
