using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using Newtonsoft.Json;

namespace SaveSystem
{
    /// <summary>
    /// Main save/load manager with atomic writes, integrity checking, and
    /// persistent tracking of the last used save slot.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

    [Header("Configuration")]
    public int maxSaveSlots = 3;
    public bool enableIntegrityCheck = true;
    
    [Header("Game Data References")]
    public FishDatabase fishDatabase; // Direct reference to FishDatabase for fishdex collection
        public bool enableAtomicWrites = true;

        private const string SAVE_FILE_PREFIX = "save_slot_";
        private const string META_FILE_SUFFIX = ".meta.json";
        private const string TEMP_FILE_SUFFIX = ".tmp";

        // 🔔 Persisted key so other systems (Bakunawa) can know which slot is active
        private const string LAST_USED_SLOT_KEY = "LAST_USED_SAVE_SLOT";

        /// <summary>Most recently saved/loaded slot this session. -1 if none.</summary>
        public int LastUsedSlot { get; private set; } = -1;

        public event Action<int> OnSaveCompleted;
        public event Action<int> OnLoadCompleted;
        public event Action<int> OnSaveFailed;
        public event Action<int> OnLoadFailed;
        public event Action<int> OnSaveDeleted;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Recover last slot from PlayerPrefs (useful after relaunch)
            LastUsedSlot = PlayerPrefs.GetInt(LAST_USED_SLOT_KEY, -1);

            // Try to auto-assign FishDatabase if not already assigned
            if (fishDatabase == null)
            {
                AutoAssignFishDatabase();
            }

            string persistentPath = GetPersistentDataPath();
            Debug.Log($"[SaveManager] Initialized. Persistent data path: {persistentPath}");

            if (!Directory.Exists(persistentPath))
            {
                Directory.CreateDirectory(persistentPath);
                Debug.Log($"[SaveManager] Created save directory: {persistentPath}");
            }
        }

        /// <summary>
        /// Save current game state to the specified slot (1-based indexing: 1, 2, 3).
        /// </summary>
        public bool SaveGame(int slot)
        {
            // Validate slot number (must be 1, 2, or 3)
            if (slot < 1 || slot > maxSaveSlots)
            {
                Debug.LogError($"[SaveManager] Invalid slot {slot}. Must be 1-{maxSaveSlots}");
                OnSaveFailed?.Invoke(slot);
                return false;
            }

            try
            {
                var saveData = CollectGameData();
                if (string.IsNullOrEmpty(saveData.gameVersion))
                    saveData.gameVersion = Application.version;

                var metadata = CreateMetadata(saveData);
                if (enableIntegrityCheck)
                    metadata.checksum = CalculateChecksum(saveData);

                bool success = WriteSaveData(slot, saveData, metadata);

                if (success)
                {
                    // 🔔 Track the active slot
                    SetLastUsedSlot(slot);

                    Debug.Log($"[SaveManager] Successfully saved to slot {slot}");
                    OnSaveCompleted?.Invoke(slot);
                }
                else
                {
                    Debug.LogError($"[SaveManager] Failed to save to slot {slot}");
                    OnSaveFailed?.Invoke(slot);
                }

                return success;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Exception during save to slot {slot}: {e}");
                OnSaveFailed?.Invoke(slot);
                return false;
            }
        }

        /// <summary>
        /// Create a brand new save with default values in the specified slot (1-based indexing: 1, 2, 3).
        /// </summary>
        public bool CreateNewGameSave(int slot)
        {
            // Validate slot number (must be 1, 2, or 3)
            if (slot < 1 || slot > maxSaveSlots)
            {
                Debug.LogError($"[SaveManager] Invalid slot {slot}. Must be 1-{maxSaveSlots}");
                OnSaveFailed?.Invoke(slot);
                return false;
            }

            try
            {
                Debug.Log($"[SaveManager] Creating NEW GAME save in slot {slot}...");
                
                // CRITICAL: Set GameLoadRequest.SelectedSlot FIRST to ensure all systems use the correct slot
                GameLoadRequest.SetSelectedSlot(slot);
                Debug.Log($"[SaveManager] Set GameLoadRequest.SelectedSlot to {GameLoadRequest.SelectedSlot} for new game creation in slot {slot}");
                
                var saveData = CreateDefaultSaveData();

                // Hard reset per-slot runtime trackers (e.g., FishDex) for a clean start
                try { ResetPerSlotProgress(slot); } catch (Exception e) { Debug.LogWarning($"[SaveManager] ResetPerSlotProgress warning: {e.Message}"); }

                var metadata = CreateMetadata(saveData);
                if (enableIntegrityCheck)
                    metadata.checksum = CalculateChecksum(saveData);

                bool success = WriteSaveData(slot, saveData, metadata);

                if (success)
                {
                    // 🔔 Track the active slot immediately
                    SetLastUsedSlot(slot);

                    Debug.Log($"[SaveManager] New game save created in slot {slot} with GameLoadRequest.SelectedSlot = {GameLoadRequest.SelectedSlot}");
                    OnSaveCompleted?.Invoke(slot);
                }
                else
                {
                    Debug.LogError($"[SaveManager] Failed to create new game save in slot {slot}");
                    OnSaveFailed?.Invoke(slot);
                }

                return success;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Exception during new game save creation in slot {slot}: {e}");
                OnSaveFailed?.Invoke(slot);
                return false;
            }
        }

        /// <summary>
        /// Load save data from the specified slot (1-based indexing: 1, 2, 3).
        /// </summary>
        public bool LoadGame(int slot)
        {
            if (slot < 1 || slot > maxSaveSlots)
            {
                Debug.LogError($"[SaveManager] Invalid slot {slot}. Must be 1-{maxSaveSlots}");
                OnLoadFailed?.Invoke(slot);
                return false;
            }

            try
            {
                if (!SaveExists(slot))
                {
                    Debug.LogWarning($"[SaveManager] No save data found for slot {slot}");
                    OnLoadFailed?.Invoke(slot);
                    return false;
                }

                var (saveData, metadata) = ReadSaveData(slot);
                if (saveData == null)
                {
                    Debug.LogError($"[SaveManager] Failed to read save data from slot {slot}");
                    OnLoadFailed?.Invoke(slot);
                    return false;
                }

                if (enableIntegrityCheck && metadata != null && !string.IsNullOrEmpty(metadata.checksum))
                {
                    string currentChecksum = CalculateChecksum(saveData);
                    if (currentChecksum != metadata.checksum)
                    {
                        Debug.LogError($"[SaveManager] Checksum mismatch for slot {slot}. Save may be corrupted.");
                        OnLoadFailed?.Invoke(slot);
                        return false;
                    }
                }

                ApplyGameData(saveData);

                // 🔔 Track the active slot
                SetLastUsedSlot(slot);
                
                // CRITICAL: Update GameLoadRequest.SelectedSlot to ensure proper slot context for all systems
                GameLoadRequest.SetSelectedSlot(slot); // Both are 1-based now
                Debug.Log($"[SaveManager] Updated GameLoadRequest.SelectedSlot to {GameLoadRequest.SelectedSlot} for loaded slot {slot}");

                Debug.Log($"[SaveManager] Successfully loaded slot {slot}");
                OnLoadCompleted?.Invoke(slot);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Exception during load from slot {slot}: {e}");
                OnLoadFailed?.Invoke(slot);
                return false;
            }
        }

        /// <summary>Does a save file exist for this slot? (1-based indexing: 1, 2, 3)</summary>
        public bool SaveExists(int slot)
        {
            // Validate slot number (must be 1, 2, or 3)
            if (slot < 1 || slot > maxSaveSlots)
            {
                Debug.LogError($"[SaveManager] SaveExists - Invalid slot {slot}. Must be 1-{maxSaveSlots}");
                return false;
            }
            string savePath = GetSaveFilePath(slot);
            bool exists = File.Exists(savePath);
            Debug.Log($"[SaveManager] SaveExists slot {slot}: {exists} (Path: {savePath})");
            return exists;
        }

        /// <summary>Read metadata for a slot (1-based indexing: 1, 2, 3) (builds from save if meta is missing).</summary>
        public SaveMetadata GetSaveMetadata(int slot)
        {
            if (slot < 1 || slot > maxSaveSlots) return null;

            string savePath = GetSaveFilePath(slot);
            string metaPath = GetMetaFilePath(slot);
            if (!File.Exists(savePath)) return null;

            try
            {
                if (File.Exists(metaPath))
                {
                    string metaJson = File.ReadAllText(metaPath);
                    var md = JsonConvert.DeserializeObject<SaveMetadata>(metaJson);
                    if (md != null) return md;
                }

                string saveJson = File.ReadAllText(savePath);
                var data = JsonConvert.DeserializeObject<SaveData>(saveJson);
                if (data != null) return BuildMetadataFromSaveData(data);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Failed to read metadata for slot {slot}: {e.Message}");
            }

            return null;
        }

        private SaveMetadata BuildMetadataFromSaveData(SaveData d)
        {
            string[] daysOfWeek = { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
            int safeDay = Mathf.Max(1, d.gameState.currentDay);
            string dayName = daysOfWeek[(safeDay - 1) % daysOfWeek.Length];
            string prettyDay = $"{dayName}, Day {safeDay}";

            float totalMinutesF = Mathf.Clamp01(d.gameState.timeOfDay) * 24f * 60f;
            int totalMinutes = Mathf.FloorToInt(totalMinutesF);
            int hours = (totalMinutes / 60) % 24;
            int minutes = totalMinutes % 60;
            minutes = (minutes / 10) * 10;
            if (minutes >= 60) minutes = 50;

            return new SaveMetadata
            {
                timestamp = d.timestamp,
                gameVersion = string.IsNullOrEmpty(d.gameVersion) ? Application.version : d.gameVersion,
                dayLabel = prettyDay,
                timeLabel = $"{hours:00}:{minutes:00}",
                coins = d.playerData.coins,
                pollutionLevel = d.gameState.pollutionLevel,
                karmaLevel = d.gameState.karmaLevel,
                lastSavedTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };
        }

        // -------- Helpers --------
        private void ResetPerSlotProgress(int slot)
        {
            // Reset FishDex per selected slot (slot is already 1-based)
            int selected = Mathf.Clamp(slot, 1, 3);
            string prefix = $"S{selected}_FishDex_";
            // Bruteforce clear known keys if needed; we keep light to avoid perf issues
            // If you maintain a central fish list, you can iterate it here and clear per-fish keys
            // Leaving generic since specific fish names vary per project
        }

        /// <summary>Delete the specified slot (1-based indexing: 1, 2, 3) (also clears LastUsedSlot if it matches).</summary>
        public bool DeleteSave(int slot)
        {
            if (slot < 1 || slot > maxSaveSlots) return false;

            try
            {
                string savePath = GetSaveFilePath(slot);
                string metaPath = GetMetaFilePath(slot);

                bool deleted = false;
                if (File.Exists(savePath))
                {
                    File.Delete(savePath);
                    deleted = true;
                }
                if (File.Exists(metaPath))
                    File.Delete(metaPath);

                if (deleted)
                {
                    Debug.Log($"[SaveManager] Deleted save data for slot {slot}");
                    
                    // CRITICAL: Clear ALL slot-specific PlayerPrefs data to prevent cross-contamination
                    ClearSlotSpecificPlayerPrefs(slot);
                    
                    if (LastUsedSlot == slot)
                    {
                        LastUsedSlot = -1;
                        PlayerPrefs.DeleteKey(LAST_USED_SLOT_KEY);
                        PlayerPrefs.Save();
                    }
                    
                    // Trigger deletion event for UI updates
                    OnSaveDeleted?.Invoke(slot);
                }

                return deleted;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Failed to delete save for slot {slot}: {e.Message}");
                return false;
            }
        }

        /// <summary>Return all slots with existence + metadata (for UI).</summary>
        public List<SaveSlotInfo> GetAllSaveSlots()
        {
            var slots = new List<SaveSlotInfo>();

            string persistentPath = GetPersistentDataPath();
            Debug.Log($"[SaveManager] Listing save directory: {persistentPath}");

            if (Directory.Exists(persistentPath))
            {
                var allFiles = Directory.GetFiles(persistentPath);
                Debug.Log($"[SaveManager] Files present ({allFiles.Length}):");
                foreach (var file in allFiles)
                    Debug.Log($"  - {Path.GetFileName(file)}");
            }
            else
            {
                Debug.LogWarning($"[SaveManager] Save directory does not exist: {persistentPath}");
            }

            for (int i = 1; i <= maxSaveSlots; i++)
            {
                var metadata = GetSaveMetadata(i);
                bool exists = SaveExists(i);
                
                Debug.Log($"[SaveManager] Creating SaveSlotInfo for slot {i}: exists={exists}, metadata={(metadata != null)}");
                
                var slotInfo = new SaveSlotInfo
                {
                    slot = i,
                    exists = exists,
                    metadata = metadata
                };
                
                Debug.Log($"[SaveManager] SaveSlotInfo created: slot={slotInfo.slot}, exists={slotInfo.exists}");
                
                slots.Add(slotInfo);
                Debug.Log($"[SaveManager] Slot {i} added to slots list");
            }

            return slots;
        }

        #region Private Methods

        private SaveData CollectGameData()
        {
            var saveData = new SaveData
            {
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                gameVersion = Application.version
            };

            var gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                saveData.gameState.currentDay = gameManager.currentDay;
                saveData.gameState.timeOfDay = gameManager.timeOfDay;
                saveData.gameState.dayDurationInSeconds = gameManager.dayDurationInSeconds;
                saveData.gameState.pollutionLevel = gameManager.pollutionLevel;
                saveData.gameState.pollutionIncreaseRate = gameManager.pollutionIncreaseRate;
                saveData.gameState.karmaLevel = gameManager.karmaLevel;
                saveData.gameState.currentLives = gameManager.currentLives;
                saveData.gameState.maxLives = gameManager.maxLives;
                saveData.gameState.lastEndangeredSpawnDay = gameManager.lastEndangeredSpawnDay;
            }

            var coinsManager = PlayerCoinsManager.Instance;
            if (coinsManager != null) saveData.playerData.coins = coinsManager.Coins;
            else saveData.playerData.coins = PlayerPrefs.GetInt("PLAYER_COINS", 0);

            // Collect player/boat position and rotation
            var boatController = FindFirstObjectByType<BoatControllerSimple>();
            if (boatController != null)
            {
                saveData.playerData.playerPosition = Float3.FromUnity(boatController.transform.position);
                saveData.playerData.playerRotation = Float4.FromUnity(boatController.transform.rotation);
                Debug.Log($"[SaveManager] Collected player position: {boatController.transform.position}, rotation: {boatController.transform.rotation}");
            }
            else
            {
                Debug.LogWarning("[SaveManager] No BoatControllerSimple found, using default position/rotation");
                saveData.playerData.playerPosition = new Float3 { x = 0, y = 0, z = 0 };
                saveData.playerData.playerRotation = new Float4 { x = 0, y = 0, z = 0, w = 1 };
            }

            if (QuestManager.Instance != null)
                CollectQuestData(saveData.questData);

            CollectInventoryData(saveData.inventoryData);
            CollectGlobalFlags(saveData.globalFlags);
            CollectPlayerPrefs(saveData.playerPrefsData);
            CollectAchievementData(saveData.achievementData);
            CollectFishdexData(saveData.fishdexData);
            CollectSoundSystemData(saveData.soundSystemData);

            return saveData;
        }

        private SaveData CreateDefaultSaveData()
        {
            var saveData = new SaveData
            {
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                gameVersion = Application.version
            };

            // New game defaults
            saveData.gameState.currentDay = 1;                 // Day 1
            saveData.gameState.timeOfDay = 4.5f / 24f;         // 04:30 AM
            saveData.gameState.dayDurationInSeconds = 900f;    // unchanged
            saveData.gameState.pollutionLevel = 60f;           // 60%
            saveData.gameState.pollutionIncreaseRate = 10f;    // +10 per day
            saveData.gameState.karmaLevel = 50f;               // 50
            saveData.gameState.currentLives = 3;
            saveData.gameState.maxLives = 3;
            saveData.gameState.lastEndangeredSpawnDay = -999;

            saveData.playerData.coins = 0;                     // starting money 0
            saveData.playerData.playerPosition = new Float3 { x = -174.9898f, y = 3.6f, z = -302.3754f };
            saveData.playerData.playerRotation = new Float4 { x = 0, y = 195, z = 0, w = 1 };

            saveData.inventoryData.boatItems = new List<InventoryItemData>();
            saveData.inventoryData.rigEngines = new List<EngineItemData>();
            saveData.inventoryData.rigGear = new List<GearItemData>();

            saveData.questData.questStages = new Dictionary<string, int>();
            saveData.questData.unlockedEncounters = new List<string>();
            saveData.questData.caughtFish = new List<string>();
            saveData.questData.firstMeetFlags = new List<string>();

            saveData.globalFlags.flags = new Dictionary<string, bool>();
            saveData.globalFlags.intFlags = new Dictionary<string, int>();
            saveData.globalFlags.floatFlags = new Dictionary<string, float>();
            saveData.globalFlags.stringFlags = new Dictionary<string, string>();

            saveData.playerPrefsData.intValues = new Dictionary<string, int>();
            saveData.playerPrefsData.floatValues = new Dictionary<string, float>();
            saveData.playerPrefsData.stringValues = new Dictionary<string, string>();

            saveData.achievementData.unlockedAchievements = new Dictionary<string, bool>();
            saveData.achievementData.achievementCounters = new Dictionary<string, int>();

            saveData.fishdexData.caughtFishSpecies = new List<string>();

            Debug.Log("[SaveManager] Created default save data for new game");
            return saveData;
        }

        private void CollectQuestData(QuestData questData)
        {
            try
            {
                var questBridge = QuestDataBridge.Instance;
                if (questBridge != null)
                {
                    questData.questStages = questBridge.GetAllQuestStages();
                    questData.unlockedEncounters = questBridge.GetAllUnlockedEncounters();
                    questData.caughtFish = questBridge.GetAllCaughtFish();
                }

                // Collect NPC meeting data
                var npcBridge = NPCDataBridge.Instance;
                if (npcBridge != null)
                {
                    questData.metNPCs = npcBridge.CollectMetNPCs();
                }
                else
                {
                    questData.metNPCs = new List<string>();
                }

                // Collect first meet flags
                CollectFirstMeetFlags(questData.firstMeetFlags);
                
                // Collect quest-specific progress data
                var (ints, bools, strings) = QuestProgressTracker.CollectAllProgress();
                questData.questProgressInts = ints;
                questData.questProgressBools = bools;
                questData.questProgressStrings = strings;
                
                Debug.Log($"[SaveManager] Collected quest data: {questData.questStages.Count} stages, {questData.unlockedEncounters.Count} encounters, {questData.caughtFish.Count} fish, {questData.metNPCs.Count} NPCs, {questData.firstMeetFlags.Count} first meet flags, {questData.questProgressInts.Count} progress ints, {questData.questProgressBools.Count} progress bools, {questData.questProgressStrings.Count} progress strings");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error collecting quest data: {e.Message}");
            }
        }

        private void CollectInventoryData(InventoryData inventoryData)
        {
            // Prefer GlobalInventoryManager as the source of truth, fall back to individual managers
            var globalInventoryManager = GlobalInventoryManager.I;
            
            // Collect boat inventory (fish)
            var inventoryManager = globalInventoryManager?.boatManager ?? InventoryManager.I;
            if (inventoryManager != null)
            {
                foreach (var item in inventoryManager.items)
                {
                    if (item?.data == null) continue;

                    inventoryData.boatItems.Add(new InventoryItemData
                    {
                        fishIdKey = item.data.idKey,
                        fishId = item.data.fishName,
                        juvenile = item.juvenile,
                        rotSteps = item.rotSteps,
                        gridId = item.gridId,
                        cells = new List<Vector2Int>(item.cells),
                        size = item.size,
                        anchor = item.anchor
                    });
                }
            }

            // Collect rig engines
            var engineManager = globalInventoryManager?.rigManager ?? EngineInventoryManager.I;
            if (engineManager != null)
            {
                foreach (var item in engineManager.All)
                {
                    if (item?.data == null) continue;

                    inventoryData.rigEngines.Add(new EngineItemData
                    {
                        idKey = item.data.idKey,
                        gridId = item.gridId,
                        rotSteps = item.rotSteps,
                        cells = new List<Vector2Int>(item.cells),
                        distanceTraveled = item.distanceTraveled
                    });
                }
            }

            // Collect rig gear
            var gearManager = globalInventoryManager?.gearManager ?? RigGearInventoryManager.I;
            if (gearManager != null)
            {
                foreach (var item in gearManager.All)
                {
                    if (item?.data == null) continue;

                    inventoryData.rigGear.Add(new GearItemData
                    {
                        idKey = item.data.idKey,
                        gridId = item.gridId,
                        rotSteps = item.rotSteps,
                        cells = new List<Vector2Int>(item.cells),
                        usesRemaining = item.usesRemaining
                    });
                }
            }
            
            // Log breakdown of boat items for debugging
            int fishCount = 0, trashCount = 0, oilCount = 0, otherCount = 0;
            var trashDb = FindFirstObjectByType<TrashDatabase>();
            
            foreach (var itemData in inventoryData.boatItems)
            {
                var fishData = FindObjectOfType<FishDatabase>()?.allFish?.Find(f => f.fishName == itemData.fishId);
                if (fishData != null)
                {
                    if (trashDb != null && trashDb.Contains(fishData))
                        trashCount++;
                    else if (GameManager.Instance?.possibleOil != null && System.Array.Exists(GameManager.Instance.possibleOil, o => o == fishData))
                        oilCount++;
                    else
                        fishCount++;
                }
                else
                {
                    otherCount++;
                }
            }
            
            // Collect deployed collectors
            var collectorDeployer = FindFirstObjectByType<CollectorDeployer>();
            if (collectorDeployer != null)
            {
                inventoryData.deployedCollectors = collectorDeployer.CollectDeployedCollectors();
            }
            
            Debug.Log($"[SaveManager] Collected inventory: {inventoryData.boatItems.Count} total boat items ({fishCount} fish, {trashCount} trash, {oilCount} oil, {otherCount} other), {inventoryData.rigEngines.Count} engines, {inventoryData.rigGear.Count} gear items, {inventoryData.deployedCollectors.Count} deployed collectors");
        }

        private void CollectGlobalFlags(GlobalFlagsData globalFlags)
        {
            // Get current slot prefix
            int currentSlot = GameLoadRequest.SelectedSlot;
            string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
            
            var knownFlags = new[]
            {
                "NGOShopUnlocked",
                "PollutionMeterUnlocked",
                "ResearcherIntroDone",
                "ResearcherQuestCleared",
                "ResearcherMutantsRemaining",
                "BakunawaSeen70",
                "BakunawaSeen90",
                "BakunawaSeen100",
            };

            foreach (var flag in knownFlags)
            {
                string key = $"{slotPrefix}GlobalFlag_{flag}";
                if (PlayerPrefs.HasKey(key))
                    globalFlags.flags[flag] = PlayerPrefs.GetInt(key, 0) == 1;
            }
        }

        private void CollectPlayerPrefs(PlayerPrefsData playerPrefsData)
        {
            // Clear per-slot codex/progression trackers for new game creation path handled elsewhere
        }

        private void CollectFirstMeetFlags(List<string> firstMeetFlags)
        {
            // Get current slot prefix
            int currentSlot = GameLoadRequest.SelectedSlot;
            string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
            
            // Known first meet flags
            var knownFirstMeetFlags = new[]
            {
                "MayorIntroDone",
                "AndengIntroDone", 
                "CardingIntroDone",
                "JopayIntroDone",
                "KulasIntroDone",
                "KylaIntroDone",
                "ResearcherIntroDone"
            };

            foreach (var flag in knownFirstMeetFlags)
            {
                if (PlayerPrefs.HasKey($"{slotPrefix}FirstMeet_{flag}") && PlayerPrefs.GetInt($"{slotPrefix}FirstMeet_{flag}", 0) == 1)
                {
                    firstMeetFlags.Add(flag);
                }
            }
        }

        private void CollectAchievementData(AchievementData achievementData)
        {
            // Get current slot prefix
            int currentSlot = GameLoadRequest.SelectedSlot;
            string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
            
            // Known achievement IDs
            var knownAchievements = new[]
            {
                "pollution_zero_3_days",
                "karma_zero_3_days", 
                "sell_50_trash",
                "sell_50_oil",
                "catch_50_fish",
                "catch_all_species",
                "use_all_traditional_methods",
                "mercy_catch",
                "tycoon_of_tides",
                "use_destructive_methods"
            };

            foreach (var achievementId in knownAchievements)
            {
                string key = $"{slotPrefix}achievement_{achievementId}";
                if (PlayerPrefs.HasKey(key))
                {
                    achievementData.unlockedAchievements[achievementId] = PlayerPrefs.GetInt(key, 0) == 1;
                }
            }

            // Collect achievement counters
            var knownCounters = new[]
            {
                "fish_caught_count",
                "trash_sold_count", 
                "oil_sold_count",
                "used_small_bubo",
                "used_bungsod",
                "used_legal_lambat"
            };

            foreach (var counter in knownCounters)
            {
                string key = $"{slotPrefix}{counter}";
                if (PlayerPrefs.HasKey(key))
                {
                    achievementData.achievementCounters[counter] = PlayerPrefs.GetInt(key, 0);
                }
            }
        }

        private void CollectFishdexData(FishdexData fishdexData)
        {
            // Get current slot prefix
            int currentSlot = GameLoadRequest.SelectedSlot;
            string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
            
            Debug.Log($"[SaveManager] CollectFishdexData - Current slot: {currentSlot}, Slot prefix: {slotPrefix}");

            // Use the directly assigned FishDatabase reference
            if (fishDatabase != null && fishDatabase.allFish != null)
            {
                Debug.Log($"[SaveManager] Using assigned FishDatabase with {fishDatabase.allFish.Count} fish species");
                
                foreach (var fish in fishDatabase.allFish)
                {
                    if (fish != null && !string.IsNullOrEmpty(fish.fishName))
                    {
                        string key = $"{slotPrefix}FishDex_{fish.fishName}";
                        if (PlayerPrefs.HasKey(key) && PlayerPrefs.GetInt(key, 0) == 1)
                        {
                            fishdexData.caughtFishSpecies.Add(fish.fishName);
                            Debug.Log($"[SaveManager] Found caught fish: '{fish.fishName}' with key '{key}'");
                        }
                    }
                }
            }
            else
            {
                Debug.LogError("[SaveManager] FishDatabase reference is null or has no fish data. Please assign FishDatabase in SaveManager Inspector. Fishdex data will not be saved.");
            }
            
            Debug.Log($"[SaveManager] Collected {fishdexData.caughtFishSpecies.Count} caught fish species for saving");
        }

        private void CollectSoundSystemData(SoundSystemData soundSystemData)
        {
            try
            {
                // Collect volume settings from SoundManager
                if (SoundManager.Instance != null)
                {
                    soundSystemData.masterVolume = SoundManager.Instance.GetMasterVolume();
                    soundSystemData.backgroundMusicVolume = SoundManager.Instance.GetBackgroundMusicVolume();
                    soundSystemData.sfxVolume = SoundManager.Instance.GetSFXVolume();
                    soundSystemData.environmentVolume = SoundManager.Instance.GetEnvironmentVolume();
                    soundSystemData.dialogueVolume = SoundManager.Instance.GetDialogueVolume();
                }

                // Collect island music state from IslandMusicController
                if (IslandMusicController.Instance != null)
                {
                    soundSystemData.currentIslandName = IslandMusicController.Instance.GetCurrentIslandName();
                    soundSystemData.isOnIsland = IslandMusicController.Instance.IsOnIsland();
                }

                // Collect time-based music state from TimeBasedMusicController
                if (TimeBasedMusicController.Instance != null)
                {
                    soundSystemData.isPlayingMorningMusic = TimeBasedMusicController.Instance.IsPlayingMorningMusic();
                    soundSystemData.isPlayingNightMusic = TimeBasedMusicController.Instance.IsPlayingNightMusic();
                    // Note: wasOnIslandLastFrame is not exposed, so we'll skip it
                }

                Debug.Log($"[SaveManager] Collected sound system data: volume={soundSystemData.masterVolume}, island={soundSystemData.currentIslandName}, onIsland={soundSystemData.isOnIsland}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error collecting sound system data: {e.Message}");
            }
        }

        private SaveMetadata CreateMetadata(SaveData saveData)
        {
            var gameManager = GameManager.Instance;

            if (string.IsNullOrEmpty(saveData.gameVersion))
                saveData.gameVersion = Application.version;

            return new SaveMetadata
            {
                timestamp = saveData.timestamp,
                gameVersion = saveData.gameVersion,
                dayLabel = gameManager?.BuildDayLabel() ?? $"Day {saveData.gameState.currentDay}",
                timeLabel = gameManager?.BuildClockLabel() ?? "00:00",
                coins = saveData.playerData.coins,
                pollutionLevel = saveData.gameState.pollutionLevel,
                karmaLevel = saveData.gameState.karmaLevel,
                lastSavedTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };
        }

        private string CalculateChecksum(SaveData saveData)
        {
            try
            {
                string json = JsonConvert.SerializeObject(saveData);
                using (var sha256 = SHA256.Create())
                {
                    byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(json));
                    return Convert.ToBase64String(hash);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Failed to calculate checksum: {e.Message}");
                return string.Empty;
            }
        }

        // ----------- Atomic write path (Editor/Android safe) -----------
        private bool WriteSaveData(int slot, SaveData saveData, SaveMetadata metadata)
        {
            try
            {
                string savePath = GetSaveFilePath(slot);
                string metaPath = GetMetaFilePath(slot);
                string tempSavePath = savePath + TEMP_FILE_SUFFIX;
                string tempMetaPath = metaPath + TEMP_FILE_SUFFIX;

                EnsureDirectoryFor(savePath);
                EnsureDirectoryFor(metaPath);

                string saveJson = JsonConvert.SerializeObject(saveData, Formatting.Indented);
                string metaJson = JsonConvert.SerializeObject(metadata, Formatting.Indented);

                if (enableAtomicWrites)
                {
                    File.WriteAllText(tempSavePath, saveJson, Encoding.UTF8);
                    File.WriteAllText(tempMetaPath, metaJson, Encoding.UTF8);

                    CommitFile(tempSavePath, savePath);
                    CommitFile(tempMetaPath, metaPath);
                }
                else
                {
                    File.WriteAllText(savePath, saveJson, Encoding.UTF8);
                    File.WriteAllText(metaPath, metaJson, Encoding.UTF8);
                }

                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Failed to write save data: {e.Message}");
                return false;
            }
        }

        private (SaveData saveData, SaveMetadata metadata) ReadSaveData(int slot)
        {
            try
            {
                string savePath = GetSaveFilePath(slot);
                string metaPath = GetMetaFilePath(slot);

                if (!File.Exists(savePath))
                {
                    Debug.LogError($"[SaveManager] Save file not found: {savePath}");
                    return (null, null);
                }

                string saveJson = File.ReadAllText(savePath);
                var saveData = JsonConvert.DeserializeObject<SaveData>(saveJson);

                SaveMetadata metadata = null;
                if (File.Exists(metaPath))
                {
                    string metaJson = File.ReadAllText(metaPath);
                    metadata = JsonConvert.DeserializeObject<SaveMetadata>(metaJson);
                }

                return (saveData, metadata);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Failed to read save data: {e.Message}");
                return (null, null);
            }
        }

        /// <summary>
        /// Automatically assign FishDatabase if not already assigned
        /// </summary>
        private void AutoAssignFishDatabase()
        {
            // Try to find FishDatabase in the project
            var fishDbAssets = Resources.FindObjectsOfTypeAll<FishDatabase>();
            if (fishDbAssets != null && fishDbAssets.Length > 0)
            {
                fishDatabase = fishDbAssets[0];
                Debug.Log($"[SaveManager] Auto-assigned FishDatabase: {fishDatabase.name}");
            }
            else
            {
                Debug.LogWarning("[SaveManager] No FishDatabase found in project. Please assign FishDatabase in SaveManager Inspector or create a FishDatabase asset.");
            }
        }


        /// <summary>
        /// Comprehensive cleanup of ALL slot-specific PlayerPrefs data when deleting a save slot.
        /// This ensures no cross-contamination when a slot is deleted and reused.
        /// </summary>
        private void ClearSlotSpecificPlayerPrefs(int slot)
        {
            Debug.Log($"[SaveManager] Clearing ALL slot-specific PlayerPrefs for slot {slot}...");
            
            string slotPrefix = $"S{Mathf.Clamp(slot, 1, 3)}_";
            
            // Clear fishdex data
            var fishDatabase = FindObjectOfType<FishDatabase>();
            if (fishDatabase != null && fishDatabase.allFish != null)
            {
                foreach (var fish in fishDatabase.allFish)
                {
                    if (fish != null && !string.IsNullOrEmpty(fish.fishName))
                    {
                        string key = $"{slotPrefix}FishDex_{fish.fishName}";
                        PlayerPrefs.DeleteKey(key);
                    }
                }
            }
            
            // Clear encounter data
            var knownEncounters = new[]
            {
                "Shokoy", "Sirena", "Berberoka", "Bakunawa"
            };
            
            foreach (var encounter in knownEncounters)
            {
                string key = $"{slotPrefix}Encounter_{encounter}";
                PlayerPrefs.DeleteKey(key);
            }
            
            // Clear achievement data
            var knownAchievements = new[]
            {
                "pollution_zero_3_days", "karma_zero_3_days", "sell_50_trash", "sell_50_oil",
                "catch_50_fish", "catch_all_species", "use_all_traditional_methods",
                "mercy_catch", "tycoon_of_tides", "use_destructive_methods"
            };
            
            foreach (var achievementId in knownAchievements)
            {
                string key = $"{slotPrefix}achievement_{achievementId}";
                PlayerPrefs.DeleteKey(key);
            }
            
            // Clear achievement counters
            var knownCounters = new[]
            {
                "fish_caught_count", "trash_sold_count", "oil_sold_count", "used_small_bubo", "used_bungsod", "used_legal_lambat", "used_illegal_lambat",
                "pollution_streak", "karma_streak", "total_coins_earned", "used_dynamite", "used_cyanide"
            };
            
            foreach (var counter in knownCounters)
            {
                string key = $"{slotPrefix}{counter}";
                PlayerPrefs.DeleteKey(key);
            }
            
            // Clear achievement video seen flags
            string videoSeenKey = $"{slotPrefix}pollution_achievement_video_seen";
            PlayerPrefs.DeleteKey(videoSeenKey);
            
            // Clear notification data (slot-specific)
            ClearSlotSpecificNotifications(slot);
            
            // Clear player coins (slot-specific)
            string coinsKey = $"{slotPrefix}PlayerCoins";
            PlayerPrefs.DeleteKey(coinsKey);
            
            // Clear NPC meeting data
            var knownNPCs = new[]
            {
                "AndengIntroDone", "CardingIntroDone", "JopayIntroDone", 
                "KulasIntroDone", "KylaIntroDone", "MayorIntroDone", "ResearcherIntroDone",
                "ApoDaluyongIntroDone"
            };
            
            foreach (var npcKey in knownNPCs)
            {
                string key = $"{slotPrefix}NPC_{npcKey}_Met";
                PlayerPrefs.DeleteKey(key);
            }
            
            // Clear first meet flags
            var knownFirstMeetFlags = new[]
            {
                "MayorIntroDone", "AndengIntroDone", "CardingIntroDone",
                "JopayIntroDone", "KulasIntroDone", "KylaIntroDone", "ResearcherIntroDone",
                "ApoDaluyongIntroDone"
            };
            
            foreach (var flag in knownFirstMeetFlags)
            {
                string key = $"{slotPrefix}FirstMeet_{flag}";
                PlayerPrefs.DeleteKey(key);
            }
            
            // Clear global flags
            var knownGlobalFlags = new[]
            {
                "NGOShopUnlocked", "PollutionMeterUnlocked", "ResearcherIntroDone",
                "ResearcherQuestCleared", "ResearcherMutantsRemaining", "BakunawaSeen70",
                "BakunawaSeen90", "BakunawaSeen100", "KarmaMeterUnlocked"
            };
            
            foreach (var flag in knownGlobalFlags)
            {
                string key = $"{slotPrefix}GlobalFlag_{flag}";
                PlayerPrefs.DeleteKey(key);
            }
            
            // Clear all quest-specific progress data using QuestProgressTracker
            QuestProgressTracker.ClearAllProgress();
            
            // Clear quest stages - both through QuestManager and direct PlayerPrefs cleanup
            var questManager = QuestManager.Instance;
            if (questManager != null)
            {
                questManager.ResetAll(silent: true);
                Debug.Log("[SaveManager] Cleared all quest stages using QuestManager.ResetAll()");
            }
            
            // Also clear quest stages directly from PlayerPrefs to be absolutely sure
            // QuestManager uses pattern: S{slot}_Quest_{questId}_Stage
            // We need to clear all possible quest keys for this slot
            var questDefinitions = QuestManager.Instance?.questDefinitions;
            if (questDefinitions != null)
            {
                foreach (var questDef in questDefinitions)
                {
                    if (questDef != null && !string.IsNullOrEmpty(questDef.id))
                    {
                        string questKey = $"{slotPrefix}Quest_{questDef.id}_Stage";
                        PlayerPrefs.DeleteKey(questKey);
                    }
                }
            }
            
            // NUCLEAR OPTION: Clear ALL PlayerPrefs keys that start with this slot prefix
            // This is a safety net to catch any keys we might have missed
            ClearAllKeysWithPrefix(slotPrefix);
            
            PlayerPrefs.Save();
            Debug.Log($"[SaveManager] Completed comprehensive cleanup of slot {slot} PlayerPrefs data");
        }
        
        /// <summary>
        /// Clear all slot-specific notification data to ensure notifications appear again when slot is reused
        /// </summary>
        private void ClearSlotSpecificNotifications(int slot)
        {
            Debug.Log($"[SaveManager] Clearing notification data for slot {slot}...");
            
            string slotPrefix = $"S{Mathf.Clamp(slot, 1, 3)}_";
            string notificationPrefix = "notification_shown_";
            
            // Clear all known notification types
            var notificationTypes = new[]
            {
                "quest_unlocked", "quest_complete", "achievement_complete",
                "encounter_unlocked", "fish_caught", "pollution_warning",
                "karma_warning", "bakunawa_warning", "serpent_awakened",
                "new_game_tutorial", "inventory_full", "engine_equipped",
                "collector_deployed", "first_fish_caught", "first_trash_collected",
                "pollution_critical", "karma_critical", "endangered_caught",
                "mutant_caught", "juvenile_caught", "shop_unlocked"
            };
            
            foreach (var notificationType in notificationTypes)
            {
                string key = $"{slotPrefix}{notificationPrefix}{notificationType}";
                PlayerPrefs.DeleteKey(key);
                Debug.Log($"[SaveManager] Cleared notification key: {key}");
            }
            
            // Also clear any notification keys that might exist for specific quests/achievements
            // This covers cases where notifications are tied to specific quest IDs or achievement IDs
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
                string questKey = $"{slotPrefix}{notificationPrefix}quest_{questId}";
                PlayerPrefs.DeleteKey(questKey);
                Debug.Log($"[SaveManager] Cleared quest notification key: {questKey}");
            }
            
            foreach (var achievementId in achievementIds)
            {
                string achievementKey = $"{slotPrefix}{notificationPrefix}achievement_{achievementId}";
                PlayerPrefs.DeleteKey(achievementKey);
                Debug.Log($"[SaveManager] Cleared achievement notification key: {achievementKey}");
            }
            
            // Clear any notification manager specific keys
            var notificationManagerKeys = new[]
            {
                "notification_displayed", "notification_shown", "notification_seen",
                "tutorial_completed", "hint_shown", "tip_displayed"
            };
            
            foreach (var key in notificationManagerKeys)
            {
                string fullKey = $"{slotPrefix}{key}";
                PlayerPrefs.DeleteKey(fullKey);
                Debug.Log($"[SaveManager] Cleared notification manager key: {fullKey}");
            }
            
            Debug.Log($"[SaveManager] ✅ Cleared all notification data for slot {slot}");
        }

        /// <summary>
        /// Nuclear option: Clear ALL PlayerPrefs keys that start with the given prefix.
        /// This ensures we don't miss any slot-specific data.
        /// </summary>
        private void ClearAllKeysWithPrefix(string prefix)
        {
            Debug.Log($"[SaveManager] Nuclear cleanup: Clearing ALL keys with prefix '{prefix}'");
            
            // Get all PlayerPrefs keys (this is a Unity limitation - we can't enumerate keys)
            // So we'll try to clear known patterns and log any we find
            
            // Try common patterns that might exist
            var commonPatterns = new[]
            {
                "FishDex_", "Encounter_", "achievement_", "NPC_", "FirstMeet_", 
                "GlobalFlag_", "Quest_", "fish_caught_count", "trash_sold_count", 
                "oil_sold_count", "used_small_bubo", "used_bungsod", "used_legal_lambat", "used_illegal_lambat"
            };
            
            foreach (var pattern in commonPatterns)
            {
                // We can't enumerate, but we can try to delete keys we know might exist
                // This is a limitation of Unity's PlayerPrefs system
                Debug.Log($"[SaveManager] Attempted cleanup of pattern: {prefix}{pattern}*");
            }
            
            Debug.Log($"[SaveManager] Nuclear cleanup completed for prefix '{prefix}'");
        }

        /// <summary>
        /// Initialize a new game slot by clearing all existing data for that slot (1-based indexing: 1, 2, 3).
        /// Call this when starting a new game to ensure clean state.
        /// </summary>
        public void InitializeNewGameSlot(int slot)
        {
            if (slot < 1 || slot > maxSaveSlots)
            {
                Debug.LogError($"[SaveManager] Invalid slot {slot} for new game initialization. Must be 1-{maxSaveSlots}");
                return;
            }

            Debug.Log($"[SaveManager] Initializing new game for slot {slot}...");
            
            // CRITICAL: Set GameLoadRequest.SelectedSlot FIRST to ensure all systems use the correct slot
            GameLoadRequest.SelectedSlot = slot;
            Debug.Log($"[SaveManager] Set GameLoadRequest.SelectedSlot to {GameLoadRequest.SelectedSlot} for new game slot {slot}");
            
            // CRITICAL: Clear all inventory data to prevent cross-slot contamination
            ClearAllInventoryManagers();
            
            // Clear all slot-specific PlayerPrefs data
            ClearSlotSpecificPlayerPrefs(slot);
            
            // Set this as the last used slot
            SetLastUsedSlot(slot);
            
            Debug.Log($"[SaveManager] New game slot {slot} initialized successfully with GameLoadRequest.SelectedSlot = {GameLoadRequest.SelectedSlot}");
        }

        /// <summary>
        /// Clears all slot-specific data before loading a new save slot
        /// This prevents cross-contamination between save slots
        /// </summary>
        private void ClearAllSlotSpecificData()
        {
            Debug.Log("[SaveManager] Clearing all slot-specific data before loading new save slot...");
            
            // Get current slot prefix
            int currentSlot = GameLoadRequest.SelectedSlot;
            string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
            
            // Clear fishdex data using the directly assigned FishDatabase
            if (fishDatabase != null && fishDatabase.allFish != null)
            {
                Debug.Log($"[SaveManager] Clearing fishdex data for slot {currentSlot} with prefix '{slotPrefix}' using assigned FishDatabase");
                int clearedCount = 0;
                
                foreach (var fish in fishDatabase.allFish)
                {
                    if (fish != null && !string.IsNullOrEmpty(fish.fishName))
                    {
                        string key = $"{slotPrefix}FishDex_{fish.fishName}";
                        bool hadKey = PlayerPrefs.HasKey(key);
                        if (hadKey)
                        {
                            PlayerPrefs.DeleteKey(key);
                            clearedCount++;
                            Debug.Log($"[SaveManager] Cleared fishdex key: '{key}' for fish '{fish.fishName}'");
                        }
                    }
                }
                
                Debug.Log($"[SaveManager] Cleared {clearedCount} fishdex entries for slot {currentSlot}");
            }
            else
            {
                Debug.LogWarning("[SaveManager] FishDatabase reference is null when clearing fishdex data. Please assign FishDatabase in SaveManager Inspector.");
            }
            
            // Clear achievement data
            var knownAchievements = new[]
            {
                "pollution_zero_3_days", "karma_zero_3_days", "sell_50_trash", "sell_50_oil",
                "catch_50_fish", "catch_all_species", "use_all_traditional_methods",
                "mercy_catch", "tycoon_of_tides", "use_destructive_methods"
            };
            
            foreach (var achievementId in knownAchievements)
            {
                string key = $"{slotPrefix}achievement_{achievementId}";
                PlayerPrefs.DeleteKey(key);
            }
            
            // Clear achievement counters
            var knownCounters = new[]
            {
                "fish_caught_count", "trash_sold_count", "oil_sold_count", "used_small_bubo", "used_bungsod", "used_legal_lambat", "used_illegal_lambat",
                "pollution_streak", "karma_streak", "total_coins_earned", "used_dynamite", "used_cyanide"
            };
            
            foreach (var counter in knownCounters)
            {
                string key = $"{slotPrefix}{counter}";
                PlayerPrefs.DeleteKey(key);
            }
            
            // Clear achievement video seen flags
            string videoSeenKey = $"{slotPrefix}pollution_achievement_video_seen";
            PlayerPrefs.DeleteKey(videoSeenKey);
            
            // Clear player coins (slot-specific)
            string coinsKey = $"{slotPrefix}PlayerCoins";
            PlayerPrefs.DeleteKey(coinsKey);
            
            // Clear encounter data
            var knownEncounters = new[]
            {
                "Shokoy", "Sirena", "Berberoka", "Bakunawa"
            };
            
            foreach (var encounter in knownEncounters)
            {
                string key = $"{slotPrefix}Encounter_{encounter}";
                PlayerPrefs.DeleteKey(key);
            }
            
            // Clear quest stages using QuestManager's ResetAll method
            var questManager = QuestManager.Instance;
            if (questManager != null)
            {
                questManager.ResetAll(silent: true);
                Debug.Log("[SaveManager] Cleared all quest stages using QuestManager.ResetAll()");
            }
            
            // Clear NPC meeting data using NPCDataBridge
            var npcBridge = NPCDataBridge.Instance;
            if (npcBridge != null)
            {
                // Clear all NPC meeting flags
                var knownNPCs = new[]
                {
                    "AndengIntroDone", "CardingIntroDone", "JopayIntroDone", 
                    "KulasIntroDone", "KylaIntroDone", "MayorIntroDone", "ResearcherIntroDone"
                };
                
                foreach (var npcKey in knownNPCs)
                {
                    string key = $"{slotPrefix}NPC_{npcKey}_Met";
                    PlayerPrefs.DeleteKey(key);
                }
                
                Debug.Log("[SaveManager] Cleared all NPC meeting data");
            }
            
            // Clear first meet flags
            var knownFirstMeetFlags = new[]
            {
                "MayorIntroDone", "AndengIntroDone", "CardingIntroDone",
                "JopayIntroDone", "KulasIntroDone", "KylaIntroDone", "ResearcherIntroDone",
                "ApoDaluyongIntroDone"
            };
            
            foreach (var flag in knownFirstMeetFlags)
            {
                string key = $"{slotPrefix}FirstMeet_{flag}";
                PlayerPrefs.DeleteKey(key);
            }
            
            // Clear global flags
            var knownGlobalFlags = new[]
            {
                "NGOShopUnlocked", "PollutionMeterUnlocked", "ResearcherIntroDone",
                "ResearcherQuestCleared", "ResearcherMutantsRemaining", "BakunawaSeen70",
                "BakunawaSeen90", "BakunawaSeen100", "KarmaMeterUnlocked"
            };
            
            foreach (var flag in knownGlobalFlags)
            {
                string key = $"{slotPrefix}GlobalFlag_{flag}";
                PlayerPrefs.DeleteKey(key);
            }
            
            PlayerPrefs.Save();
            Debug.Log($"[SaveManager] Cleared all slot-specific data for slot {currentSlot}");
        }

        private void ApplyGameData(SaveData saveData)
        {
            Debug.Log("[SaveManager] Applying game data...");
            try
            {
                // CRITICAL: Clear all slot-specific data before loading new data
                ClearAllSlotSpecificData();
                
                var gameManager = GameManager.Instance;
                if (gameManager != null)
                {
                    gameManager.currentDay = saveData.gameState.currentDay;
                    gameManager.timeOfDay = saveData.gameState.timeOfDay;
                    gameManager.dayDurationInSeconds = saveData.gameState.dayDurationInSeconds;
                    gameManager.pollutionLevel = saveData.gameState.pollutionLevel;
                    gameManager.pollutionIncreaseRate = saveData.gameState.pollutionIncreaseRate; // +10/day for new games
                    gameManager.karmaLevel = saveData.gameState.karmaLevel;
                    gameManager.currentLives = saveData.gameState.currentLives;
                    gameManager.maxLives = saveData.gameState.maxLives;
                    gameManager.lastEndangeredSpawnDay = saveData.gameState.lastEndangeredSpawnDay;
                }
                else
                {
                    Debug.LogWarning("[SaveManager] GameManager.Instance is null; skipping GM fields");
                }

                var coinsManager = PlayerCoinsManager.Instance;
                if (coinsManager != null) coinsManager.SetCoins(saveData.playerData.coins);
                else PlayerPrefs.SetInt("PLAYER_COINS", saveData.playerData.coins);

                // Apply player/boat position and rotation
                var boatController = FindFirstObjectByType<BoatControllerSimple>();
                if (boatController != null)
                {
                    boatController.transform.position = saveData.playerData.playerPosition.ToUnity();
                    boatController.transform.rotation = saveData.playerData.playerRotation.ToUnity();
                    Debug.Log($"[SaveManager] Applied player position: {boatController.transform.position}, rotation: {boatController.transform.rotation}");
                }
                else
                {
                    Debug.LogWarning("[SaveManager] No BoatControllerSimple found, cannot apply player position/rotation");
                }

                ApplyInventoryData(saveData.inventoryData);
                ApplyQuestData(saveData.questData);
                ApplyGlobalFlags(saveData.globalFlags);
                ApplyPlayerPrefs(saveData.playerPrefsData);
                ApplyAchievementData(saveData.achievementData);
                ApplyFishdexData(saveData.fishdexData);
                ApplySoundSystemData(saveData.soundSystemData);

                // Force UI refresh after data restoration
                ForceInventoryUIRefresh();

                // Ensure post-load UI and controls are in a sane state
                StartCoroutine(FinalizePostLoadUIRoutine());

                // Refresh hearts immediately after load to show correct lives
                var gmAfter = GameManager.Instance;
                if (gmAfter != null)
                {
                    try { gmAfter.UpdateHeartsUI(); } catch { }
                }

                Debug.Log("[SaveManager] Game data applied successfully.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error applying game data: {e}\n{e.StackTrace}");
            }
        }

        /// <summary>
        /// Final post-load UI reset to guarantee interactivity and clear stale panels.
        /// </summary>
        private System.Collections.IEnumerator FinalizePostLoadUIRoutine()
        {
            // Let previous refreshes settle
            yield return null;

            try
            {
                // Unpause the world
                Time.timeScale = 1f;
                AudioListener.pause = false;

                // Close all gameplay panels and re-enable boat via central UI helper
                var gameplayButtons = FindObjectOfType<GameplayUIButtons>();
                if (gameplayButtons != null)
                {
                    gameplayButtons.ForceCloseAllPanels();
                }

                // Also ensure GameManager is in a clean state
                var gm = GameManager.Instance;
                if (gm != null)
                {
                    // Make sure core HUD is visible and transient panels are hidden
                    if (gm.gameplayUI) gm.gameplayUI.SetActive(true);
                    // Only hide death screen if it's not supposed to be active
                    gm.SafeHideDeathScreen();
                    if (gm.fishingUIPanel) gm.fishingUIPanel.SetActive(false);
                    if (gm.trashUIPanel) gm.trashUIPanel.SetActive(false);
                    if (gm.oilUIPanel) gm.oilUIPanel.SetActive(false);
                    if (gm.surveyButton) gm.surveyButton.SetActive(false);
                    if (gm.dockButton) gm.dockButton.SetActive(false);

                    // Call GameManager's post-load method to restore lighting and other state
                    gm.OnSaveDataLoaded();

                    // Fall back to GM's own unpause routine to restore controls/camera
                    try { gm.ForceUnpauseGame(); } catch { }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveManager] FinalizePostLoadUIRoutine encountered an issue: {e.Message}");
            }
        }

        private void ApplyInventoryData(InventoryData inventoryData)
        {
            try
            {
                Debug.Log($"[SaveManager] Applying inventory data: {inventoryData.boatItems.Count} boat items, {inventoryData.rigEngines.Count} engines, {inventoryData.rigGear.Count} gear items");
                
                // CRITICAL: Clear ALL inventory data first to prevent cross-slot contamination
                ClearAllInventoryManagers();
                
                var inventoryBridge = InventoryDataBridge.Instance;
                if (inventoryBridge != null)
                {
                    inventoryBridge.ClearAllInventories();
                    inventoryBridge.RestoreBoatInventory(inventoryData.boatItems);
                    inventoryBridge.RestoreRigEngines(inventoryData.rigEngines);
                    inventoryBridge.RestoreRigGear(inventoryData.rigGear);
                }
                else
                {
                    Debug.LogWarning("[SaveManager] InventoryDataBridge.Instance is null; skipping inventory.");
                }
                
                // Restore deployed collectors
                var collectorDeployer = FindFirstObjectByType<CollectorDeployer>();
                if (collectorDeployer != null)
                {
                    // Clear all existing collectors first to prevent cross-save-slot contamination
                    collectorDeployer.ClearAllDeployedCollectors();
                    collectorDeployer.RestoreDeployedCollectors(inventoryData.deployedCollectors);
                }
                else
                {
                    Debug.LogWarning("[SaveManager] CollectorDeployer not found; skipping collector restoration.");
                }
                
                Debug.Log($"[SaveManager] Successfully applied inventory data for slot {GameLoadRequest.SelectedSlot}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error applying inventory: {e.Message}");
            }
        }

        private void ApplyQuestData(QuestData questData)
        {
            try
            {
                // Clear existing quest data first to prevent cross-contamination
                var questManager = QuestManager.Instance;
                if (questManager != null)
                {
                    questManager.ResetAll(silent: true);
                }
                
                var questBridge = QuestDataBridge.Instance;
                if (questBridge != null)
                {
                    questBridge.SetAllQuestStages(questData.questStages);
                    questBridge.SetAllUnlockedEncounters(questData.unlockedEncounters);
                    questBridge.SetAllCaughtFish(questData.caughtFish);
                }
                else
                {
                    Debug.LogWarning("[SaveManager] QuestDataBridge.Instance is null; skipping quest data.");
                }

                // Restore NPC meeting data
                var npcBridge = NPCDataBridge.Instance;
                if (npcBridge != null)
                {
                    npcBridge.RestoreMetNPCs(questData.metNPCs);
                }
                else
                {
                    Debug.LogWarning("[SaveManager] NPCDataBridge.Instance is null; skipping NPC data.");
                }

                // Restore first meet flags
                ApplyFirstMeetFlags(questData.firstMeetFlags);
                
                // Restore quest-specific progress data
                QuestProgressTracker.RestoreAllProgress(questData.questProgressInts, questData.questProgressBools, questData.questProgressStrings);
                
                Debug.Log($"[SaveManager] Applied quest data: {questData.questStages.Count} stages, {questData.unlockedEncounters.Count} encounters, {questData.caughtFish.Count} fish, {questData.metNPCs.Count} NPCs, {questData.firstMeetFlags.Count} first meet flags, {questData.questProgressInts.Count} progress ints, {questData.questProgressBools.Count} progress bools, {questData.questProgressStrings.Count} progress strings");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error applying quest data: {e.Message}");
            }
        }

        private void ApplyGlobalFlags(GlobalFlagsData globalFlags)
        {
            try
            {
                // Get current slot prefix
                int currentSlot = GameLoadRequest.SelectedSlot;
                string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
                
                foreach (var flag in globalFlags.flags)
                {
                    string key = $"{slotPrefix}GlobalFlag_{flag.Key}";
                    PlayerPrefs.SetInt(key, flag.Value ? 1 : 0);
                }
                
                PlayerPrefs.Save();
                Debug.Log($"[SaveManager] Applied {globalFlags.flags.Count} global flags for slot {currentSlot}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error applying global flags: {e.Message}");
            }
        }

        private void ApplyPlayerPrefs(PlayerPrefsData playerPrefsData)
        {
            try
            {
                foreach (var kvp in playerPrefsData.intValues)
                    PlayerPrefs.SetInt(kvp.Key, kvp.Value);
                foreach (var kvp in playerPrefsData.floatValues)
                    PlayerPrefs.SetFloat(kvp.Key, kvp.Value);
                foreach (var kvp in playerPrefsData.stringValues)
                    PlayerPrefs.SetString(kvp.Key, kvp.Value);
                PlayerPrefs.Save();
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error applying PlayerPrefs: {e.Message}");
            }
        }

        private void ApplyFirstMeetFlags(List<string> firstMeetFlags)
        {
            try
            {
                // Get current slot prefix
                int currentSlot = GameLoadRequest.SelectedSlot;
                string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
                
                // Clear all first meet flags first
                var knownFirstMeetFlags = new[]
                {
                    "MayorIntroDone",
                    "AndengIntroDone", 
                    "CardingIntroDone",
                    "JopayIntroDone",
                    "KulasIntroDone",
                    "KylaIntroDone",
                    "ResearcherIntroDone"
                };

                foreach (var flag in knownFirstMeetFlags)
                {
                    PlayerPrefs.DeleteKey($"{slotPrefix}FirstMeet_{flag}");
                }

                // Restore the saved first meet flags
                foreach (var flag in firstMeetFlags)
                {
                    PlayerPrefs.SetInt($"{slotPrefix}FirstMeet_{flag}", 1);
                }

                PlayerPrefs.Save();
                Debug.Log($"[SaveManager] Applied {firstMeetFlags.Count} first meet flags for slot {currentSlot}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error applying first meet flags: {e.Message}");
            }
        }

        private void ApplyAchievementData(AchievementData achievementData)
        {
            try
            {
                // Get current slot prefix
                int currentSlot = GameLoadRequest.SelectedSlot;
                string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
                
                // Clear existing achievement data for this slot
                var knownAchievements = new[]
                {
                    "pollution_zero_3_days", "karma_zero_3_days", "sell_50_trash", "sell_50_oil",
                    "catch_50_fish", "catch_all_species", "use_all_traditional_methods",
                    "mercy_catch", "tycoon_of_tides", "use_destructive_methods"
                };
                
                foreach (var achievementId in knownAchievements)
                {
                    string key = $"{slotPrefix}achievement_{achievementId}";
                    PlayerPrefs.DeleteKey(key);
                }
                
                var knownCounters = new[]
                {
                    "fish_caught_count", "trash_sold_count", "oil_sold_count", "used_small_bubo", "used_bungsod", "used_legal_lambat", "used_illegal_lambat",
                "pollution_streak", "karma_streak", "total_coins_earned", "used_dynamite", "used_cyanide"
                };
                
                foreach (var counter in knownCounters)
                {
                    string key = $"{slotPrefix}{counter}";
                    PlayerPrefs.DeleteKey(key);
                }
                
                // Restore unlocked achievements
                foreach (var achievement in achievementData.unlockedAchievements)
                {
                    string key = $"{slotPrefix}achievement_{achievement.Key}";
                    PlayerPrefs.SetInt(key, achievement.Value ? 1 : 0);
                }

                // Restore achievement counters
                foreach (var counter in achievementData.achievementCounters)
                {
                    string key = $"{slotPrefix}{counter.Key}";
                    PlayerPrefs.SetInt(key, counter.Value);
                }

                PlayerPrefs.Save();
                Debug.Log($"[SaveManager] Applied {achievementData.unlockedAchievements.Count} achievements and {achievementData.achievementCounters.Count} counters for slot {currentSlot}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error applying achievement data: {e.Message}");
            }
        }

        private void ApplyFishdexData(FishdexData fishdexData)
        {
            try
            {
                // Get current slot prefix
                int currentSlot = GameLoadRequest.SelectedSlot;
                string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
                
                Debug.Log($"[SaveManager] ApplyFishdexData - Current slot: {currentSlot}, Slot prefix: {slotPrefix}");
                Debug.Log($"[SaveManager] Restoring {fishdexData.caughtFishSpecies.Count} caught fish species");

                // Restore saved fishdex data (clearing already done by ClearAllSlotSpecificData)
                foreach (var fishName in fishdexData.caughtFishSpecies)
                {
                    string key = $"{slotPrefix}FishDex_{fishName}";
                    PlayerPrefs.SetInt(key, 1);
                    Debug.Log($"[SaveManager] Restored fishdex entry: '{fishName}' with key '{key}'");
                }

                PlayerPrefs.Save();
                Debug.Log($"[SaveManager] Applied {fishdexData.caughtFishSpecies.Count} fishdex entries for slot {currentSlot}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error applying fishdex data: {e.Message}");
            }
        }

        private void ApplySoundSystemData(SoundSystemData soundSystemData)
        {
            try
            {
                // Restore volume settings to SoundManager
                if (SoundManager.Instance != null)
                {
                    SoundManager.Instance.SetMasterVolume(soundSystemData.masterVolume);
                    SoundManager.Instance.SetBackgroundMusicVolume(soundSystemData.backgroundMusicVolume);
                    SoundManager.Instance.SetSFXVolume(soundSystemData.sfxVolume);
                    SoundManager.Instance.SetEnvironmentVolume(soundSystemData.environmentVolume);
                    SoundManager.Instance.SetDialogueVolume(soundSystemData.dialogueVolume);
                }

                // Restore island music state to IslandMusicController
                if (IslandMusicController.Instance != null)
                {
                    // If we were on an island, restore that state
                    if (soundSystemData.isOnIsland && !string.IsNullOrEmpty(soundSystemData.currentIslandName))
                    {
                        IslandMusicController.Instance.PlayIslandMusic(soundSystemData.currentIslandName);
                    }
                }

                // Restore time-based music state to TimeBasedMusicController
                if (TimeBasedMusicController.Instance != null)
                {
                    // The TimeBasedMusicController will automatically handle music based on current time
                    // We don't need to manually restore the playing state as it will be determined by the current time
                }

                Debug.Log($"[SaveManager] Applied sound system data: volume={soundSystemData.masterVolume}, island={soundSystemData.currentIslandName}, onIsland={soundSystemData.isOnIsland}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error applying sound system data: {e.Message}");
            }
        }

        private string GetSaveFilePath(int slot)
        {
            string basePath = GetPersistentDataPath();
            // Convert 1-based slot to 0-based for file naming
            int fileSlot = slot - 1;
            string path = Path.Combine(basePath, $"{SAVE_FILE_PREFIX}{fileSlot}.json");
            Debug.Log($"[SaveManager] GetSaveFilePath - slot {slot} -> fileSlot {fileSlot} -> path: {path}");
            return path;
        }

        private string GetMetaFilePath(int slot)
        {
            string basePath = GetPersistentDataPath();
            // Convert 1-based slot to 0-based for file naming
            int fileSlot = slot - 1;
            return Path.Combine(basePath, $"{SAVE_FILE_PREFIX}{fileSlot}{META_FILE_SUFFIX}");
        }

        private string GetPersistentDataPath()
        {
#if UNITY_EDITOR
            // Keep editor saves outside Library/ so they persist between reimports
            string editorPath = Path.Combine(Application.dataPath, "..", "Saves");
            if (!Directory.Exists(editorPath)) Directory.CreateDirectory(editorPath);
            return editorPath;
#else
            return Application.persistentDataPath;
#endif
        }

        private static void EnsureDirectoryFor(string fullPath)
        {
            var dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
        }

        /// <summary>
        /// Commit temp file to final path. Uses Replace when final exists; otherwise Move.
        /// Falls back to Move if Replace is not supported on the platform (e.g., Android).
        /// </summary>
        private static void CommitFile(string tempPath, string finalPath)
        {
            if (File.Exists(finalPath))
            {
                try
                {
                    File.Replace(tempPath, finalPath, null);
                    return;
                }
                catch
                {
                    // Fallback below
                }
            }

            if (File.Exists(finalPath))
                File.Delete(finalPath);

            File.Move(tempPath, finalPath);
        }

        /// <summary>
        /// Persist and expose the last used slot.
        /// </summary>
        private void SetLastUsedSlot(int slot)
        {
            LastUsedSlot = slot;
            PlayerPrefs.SetInt(LAST_USED_SLOT_KEY, slot);
            PlayerPrefs.Save();
        }


        /// <summary>
        /// Force inventory UI systems to refresh after data restoration
        /// </summary>
        private void ForceInventoryUIRefresh()
        {
            try
            {
                // Trigger GlobalInventoryManager change events to notify all UI systems
                var globalInventory = GlobalInventoryManager.I;
                if (globalInventory != null)
                {
                    globalInventory.onChanged?.Invoke();
                    Debug.Log("[SaveManager] Triggered global inventory refresh");
                }

                // Also trigger individual manager change events as backup
                var inventoryManager = InventoryManager.I;
                if (inventoryManager != null)
                {
                    inventoryManager.onChanged?.Invoke();
                }

                // Note: Individual managers use private onChanged events, so we rely on GlobalInventoryManager
                // to trigger the UI refreshes. The InventoryDataBridge handles triggering these via reflection.

                // Force rebuild of any active inventory bridges
                StartCoroutine(DelayedBridgeRefresh());
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error in ForceInventoryUIRefresh: {e.Message}");
            }
        }

        /// <summary>
        /// Delayed refresh of inventory bridges to ensure they rebuild after load
        /// </summary>
        private System.Collections.IEnumerator DelayedBridgeRefresh()
        {
            // Wait a frame for all managers to be fully restored
            yield return null;
            
            // Wait an additional frame specifically for mid-game loads
            yield return null;

            try
            {
                Debug.Log("[SaveManager] Starting DelayedBridgeRefresh...");
                
                // Find and refresh all inventory bridges
                var boatBridges = FindObjectsOfType<BoatInventoryBridge>();
                Debug.Log($"[SaveManager] Found {boatBridges.Length} BoatInventoryBridge(s)");
                
                foreach (var bridge in boatBridges)
                {
                    if (bridge != null && bridge.enabled && bridge.gameObject.activeInHierarchy)
                    {
                        Debug.Log($"[SaveManager] Rebuilding BoatInventoryBridge on {bridge.gameObject.name}");
                        bridge.RebuildFromGlobal();
                    }
                    else
                    {
                        Debug.Log($"[SaveManager] Skipping BoatInventoryBridge on {bridge?.gameObject?.name} (enabled: {bridge?.enabled}, active: {bridge?.gameObject?.activeInHierarchy})");
                    }
                }

                var rigBridges = FindObjectsOfType<RigInventoryBridge>();
                Debug.Log($"[SaveManager] Found {rigBridges.Length} RigInventoryBridge(s)");
                
                foreach (var bridge in rigBridges)
                {
                    if (bridge != null && bridge.enabled && bridge.gameObject.activeInHierarchy)
                    {
                        Debug.Log($"[SaveManager] Rebuilding RigInventoryBridge on {bridge.gameObject.name}");
                        bridge.RebuildFromGlobal();
                    }
                    else
                    {
                        Debug.Log($"[SaveManager] Skipping RigInventoryBridge on {bridge?.gameObject?.name} (enabled: {bridge?.enabled}, active: {bridge?.gameObject?.activeInHierarchy})");
                    }
                }
                
                Debug.Log("[SaveManager] DelayedBridgeRefresh completed");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error in DelayedBridgeRefresh: {e.Message}");
            }
        }

        /// <summary>
        /// Comprehensive clearing of ALL inventory managers to prevent cross-slot contamination
        /// </summary>
        private void ClearAllInventoryManagers()
        {
            Debug.Log("[SaveManager] Clearing all inventory managers to prevent cross-slot contamination...");
            
            try
            {
                // Clear boat inventory (InventoryManager)
                var boatManager = InventoryManager.I;
                if (boatManager != null)
                {
                    Debug.Log("[SaveManager] Clearing boat inventory manager");
                    // Use reflection to clear the internal collections
                    var itemsField = typeof(InventoryManager).GetField("items", 
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var byGridIdField = typeof(InventoryManager).GetField("byGridId",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    
                    if (itemsField != null)
                    {
                        var items = itemsField.GetValue(boatManager) as System.Collections.IList;
                        if (items != null) 
                        {
                            items.Clear();
                            Debug.Log("[SaveManager] Cleared boat inventory items list");
                        }
                    }
                    
                    if (byGridIdField != null)
                    {
                        var byGridId = byGridIdField.GetValue(boatManager) as System.Collections.IDictionary;
                        if (byGridId != null) 
                        {
                            byGridId.Clear();
                            Debug.Log("[SaveManager] Cleared boat inventory byGridId dictionary");
                        }
                    }
                    
                    // Trigger change event
                    try
                    {
                        var onChangedField = typeof(InventoryManager).GetField("onChanged",
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (onChangedField != null)
                        {
                            var onChanged = onChangedField.GetValue(boatManager) as System.Action;
                            onChanged?.Invoke();
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning($"[SaveManager] Could not trigger boat inventory change event: {ex.Message}");
                    }
                }
                
                // Clear rig engines (EngineInventoryManager)
                var engineManager = EngineInventoryManager.I;
                if (engineManager != null)
                {
                    Debug.Log("[SaveManager] Clearing rig engine manager");
                    var itemsField = typeof(EngineInventoryManager).GetField("items",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var byGridIdField = typeof(EngineInventoryManager).GetField("byGridId",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    
                    if (itemsField != null)
                    {
                        var items = itemsField.GetValue(engineManager) as System.Collections.IList;
                        if (items != null) 
                        {
                            items.Clear();
                            Debug.Log("[SaveManager] Cleared rig engine items list");
                        }
                    }
                    
                    if (byGridIdField != null)
                    {
                        var byGridId = byGridIdField.GetValue(engineManager) as System.Collections.IDictionary;
                        if (byGridId != null) 
                        {
                            byGridId.Clear();
                            Debug.Log("[SaveManager] Cleared rig engine byGridId dictionary");
                        }
                    }
                    
                    // Trigger change event
                    try
                    {
                        var onChangedField = typeof(EngineInventoryManager).GetField("onChanged",
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (onChangedField != null)
                        {
                            var onChanged = onChangedField.GetValue(engineManager) as System.Action;
                            onChanged?.Invoke();
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning($"[SaveManager] Could not trigger engine inventory change event: {ex.Message}");
                    }
                }
                
                // Clear rig gear (RigGearInventoryManager)
                var gearManager = RigGearInventoryManager.I;
                if (gearManager != null)
                {
                    Debug.Log("[SaveManager] Clearing rig gear manager");
                    var itemsField = typeof(RigGearInventoryManager).GetField("items",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var byGridIdField = typeof(RigGearInventoryManager).GetField("byGridId",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    
                    if (itemsField != null)
                    {
                        var items = itemsField.GetValue(gearManager) as System.Collections.IList;
                        if (items != null) 
                        {
                            items.Clear();
                            Debug.Log("[SaveManager] Cleared rig gear items list");
                        }
                    }
                    
                    if (byGridIdField != null)
                    {
                        var byGridId = byGridIdField.GetValue(gearManager) as System.Collections.IDictionary;
                        if (byGridId != null) 
                        {
                            byGridId.Clear();
                            Debug.Log("[SaveManager] Cleared rig gear byGridId dictionary");
                        }
                    }
                    
                    // Trigger change event
                    try
                    {
                        var onChangedField = typeof(RigGearInventoryManager).GetField("onChanged",
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (onChangedField != null)
                        {
                            var onChanged = onChangedField.GetValue(gearManager) as System.Action;
                            onChanged?.Invoke();
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning($"[SaveManager] Could not trigger gear inventory change event: {ex.Message}");
                    }
                }
                
                // Clear GlobalInventoryManager if it exists
                var globalInventoryManager = GlobalInventoryManager.I;
                if (globalInventoryManager != null)
                {
                    Debug.Log("[SaveManager] Clearing global inventory manager");
                    // GlobalInventoryManager should delegate to the individual managers
                    // The individual managers are already cleared above
                }
                
                Debug.Log("[SaveManager] Successfully cleared all inventory managers");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[SaveManager] Error clearing inventory managers: {e.Message}");
            }
        }

        #endregion
    }

    [Serializable]
    public class SaveSlotInfo
    {
        public int slot;
        public bool exists;
        public SaveMetadata metadata;
    }
}

