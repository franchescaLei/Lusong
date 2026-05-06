using UnityEngine;
using System.IO;

namespace SaveSystem
{
    /// <summary>
    /// Test script to verify save persistence across play mode sessions
    /// </summary>
    public class SavePersistenceTester : MonoBehaviour
    {
        [Header("Test Keys")]
        public KeyCode testSaveKey = KeyCode.F5;
        public KeyCode testLoadKey = KeyCode.F6;
        public KeyCode checkFilesKey = KeyCode.F7;

        void Update()
        {
            if (Input.GetKeyDown(testSaveKey))
            {
                TestSaveAndVerify();
            }
            
            if (Input.GetKeyDown(testLoadKey))
            {
                TestLoad();
            }
            
            if (Input.GetKeyDown(checkFilesKey))
            {
                CheckSaveFiles();
            }
        }

        public void TestSaveAndVerify()
        {
            Debug.Log("[SavePersistenceTester] Testing save and verification...");
            
            if (SaveManager.Instance == null)
            {
                Debug.LogError("[SavePersistenceTester] SaveManager.Instance is null!");
                return;
            }
            
            // Save to slot 1
            bool saveSuccess = SaveManager.Instance.SaveGame(1);
            Debug.Log($"[SavePersistenceTester] Save result: {saveSuccess}");
            
            if (saveSuccess)
            {
                // Immediately check if file exists
                bool exists = SaveManager.Instance.SaveExists(1);
                Debug.Log($"[SavePersistenceTester] File exists immediately after save: {exists}");
                
                // Check the actual file system
                CheckSaveFiles();
            }
        }

        public void TestLoad()
        {
            Debug.Log("[SavePersistenceTester] Testing load...");
            
            if (SaveManager.Instance == null)
            {
                Debug.LogError("[SavePersistenceTester] SaveManager.Instance is null!");
                return;
            }
            
            bool exists = SaveManager.Instance.SaveExists(1);
            Debug.Log($"[SavePersistenceTester] Save exists before load: {exists}");
            
            if (exists)
            {
                bool loadSuccess = SaveManager.Instance.LoadGame(1);
                Debug.Log($"[SavePersistenceTester] Load result: {loadSuccess}");
            }
        }

        public void CheckSaveFiles()
        {
            Debug.Log("[SavePersistenceTester] Checking save files...");
            
            // Get the persistent data path
            string persistentPath = GetPersistentDataPath();
            Debug.Log($"[SavePersistenceTester] Checking directory: {persistentPath}");
            
            if (Directory.Exists(persistentPath))
            {
                var files = Directory.GetFiles(persistentPath, "*.json");
                Debug.Log($"[SavePersistenceTester] Found {files.Length} JSON files:");
                
                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    Debug.Log($"[SavePersistenceTester]   - {Path.GetFileName(file)} ({fileInfo.Length} bytes, Modified: {fileInfo.LastWriteTime})");
                }
            }
            else
            {
                Debug.LogWarning($"[SavePersistenceTester] Directory does not exist: {persistentPath}");
            }
        }

        private string GetPersistentDataPath()
        {
            #if UNITY_EDITOR
            return Path.Combine(Application.dataPath, "..", "Saves");
            #else
            return Application.persistentDataPath;
            #endif
        }

        void OnGUI()
        {
            GUI.Label(new Rect(10, 10, 300, 20), $"Press {testSaveKey} to Test Save, {testLoadKey} to Test Load");
            GUI.Label(new Rect(10, 30, 300, 20), $"Press {checkFilesKey} to Check Files");
        }
    }
}
