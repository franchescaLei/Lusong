using UnityEngine;
using System.IO;

namespace SaveSystem
{
    /// <summary>
    /// Debug script to test and verify save system functionality
    /// </summary>
    public class SaveSystemDebugger : MonoBehaviour
    {
        [Header("Debug Keys")]
        public KeyCode testSaveKey = KeyCode.F1;
        public KeyCode testLoadKey = KeyCode.F2;
        public KeyCode listFilesKey = KeyCode.F3;
        public KeyCode refreshSlotsKey = KeyCode.F4;

        void Update()
        {
            if (Input.GetKeyDown(testSaveKey))
            {
                TestSave();
            }
            
            if (Input.GetKeyDown(testLoadKey))
            {
                TestLoad();
            }
            
            if (Input.GetKeyDown(listFilesKey))
            {
                ListSaveFiles();
            }
            
            if (Input.GetKeyDown(refreshSlotsKey))
            {
                RefreshSaveSlots();
            }
        }

        public void TestSave()
        {
            Debug.Log("[SaveSystemDebugger] Testing save...");
            
            if (SaveManager.Instance == null)
            {
                Debug.LogError("[SaveSystemDebugger] SaveManager.Instance is null!");
                return;
            }
            
            bool success = SaveManager.Instance.SaveGame(1);
            Debug.Log($"[SaveSystemDebugger] Save result: {success}");
            
            if (success)
            {
                // Verify the file was created
                string savePath = Path.Combine(Application.persistentDataPath, "save_slot_0.json");
                bool fileExists = File.Exists(savePath);
                Debug.Log($"[SaveSystemDebugger] File exists after save: {fileExists}");
                
                if (fileExists)
                {
                    var fileInfo = new FileInfo(savePath);
                    Debug.Log($"[SaveSystemDebugger] File size: {fileInfo.Length} bytes");
                }
            }
        }

        public void TestLoad()
        {
            Debug.Log("[SaveSystemDebugger] Testing load...");
            
            if (SaveManager.Instance == null)
            {
                Debug.LogError("[SaveSystemDebugger] SaveManager.Instance is null!");
                return;
            }
            
            bool exists = SaveManager.Instance.SaveExists(1);
            Debug.Log($"[SaveSystemDebugger] Save exists: {exists}");
            
            if (exists)
            {
                bool success = SaveManager.Instance.LoadGame(1);
                Debug.Log($"[SaveSystemDebugger] Load result: {success}");
            }
        }

        public void ListSaveFiles()
        {
            Debug.Log("[SaveSystemDebugger] Listing save files...");
            Debug.Log($"[SaveSystemDebugger] Persistent data path: {Application.persistentDataPath}");
            
            if (Directory.Exists(Application.persistentDataPath))
            {
                var files = Directory.GetFiles(Application.persistentDataPath);
                Debug.Log($"[SaveSystemDebugger] Found {files.Length} files:");
                
                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    Debug.Log($"[SaveSystemDebugger]   - {Path.GetFileName(file)} ({fileInfo.Length} bytes)");
                }
            }
            else
            {
                Debug.LogWarning("[SaveSystemDebugger] Save directory does not exist!");
            }
        }

        public void RefreshSaveSlots()
        {
            Debug.Log("[SaveSystemDebugger] Refreshing save slots...");
            
            var saveSlotPanel = FindObjectOfType<SaveSlotPanel>();
            if (saveSlotPanel != null)
            {
                saveSlotPanel.RefreshSlots();
                Debug.Log("[SaveSystemDebugger] Save slots refreshed");
            }
            else
            {
                Debug.LogWarning("[SaveSystemDebugger] SaveSlotPanel not found");
            }
        }

        void OnGUI()
        {
            GUI.Label(new Rect(10, 10, 300, 20), $"Press {testSaveKey} to Test Save, {testLoadKey} to Test Load");
            GUI.Label(new Rect(10, 30, 300, 20), $"Press {listFilesKey} to List Files, {refreshSlotsKey} to Refresh Slots");
        }
    }
}
