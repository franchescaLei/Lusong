using System;
using System.Collections.Generic;
using UnityEngine;

namespace SaveSystem
{

    [Serializable]
    public struct Float3
    {
        public float x, y, z;
        public static Float3 FromUnity(Vector3 v) => new Float3 { x = v.x, y = v.y, z = v.z };
        public Vector3 ToUnity() => new Vector3(x, y, z);
    }

    [Serializable]
    public struct Float4
    {
        public float x, y, z, w;
        public static Float4 FromUnity(Quaternion q) => new Float4 { x = q.x, y = q.y, z = q.z, w = q.w };
        public Quaternion ToUnity() => new Quaternion(x, y, z, w);
    }

    /// <summary>
    /// Main save data structure containing all game state
    /// </summary>
    [Serializable]
    public class SaveData
    {
        [Header("Version & Metadata")]
        public int version = 1;
        public long timestamp;
        public string gameVersion; // set at runtime by SaveManager


        [Header("Game State")]
        public GameStateData gameState = new GameStateData();
        public PlayerData playerData = new PlayerData();
        public InventoryData inventoryData = new InventoryData();
        public QuestData questData = new QuestData();
        public GlobalFlagsData globalFlags = new GlobalFlagsData();
        public PlayerPrefsData playerPrefsData = new PlayerPrefsData();
        public AchievementData achievementData = new AchievementData();
        public FishdexData fishdexData = new FishdexData();
        public SoundSystemData soundSystemData = new SoundSystemData();
    }

    [Serializable]
    public class GameStateData
    {
        public int currentDay = 1;
        public float timeOfDay = 0f;
        public float dayDurationInSeconds = 900f;
        public float pollutionLevel = 10f;
        public float pollutionIncreaseRate = 0.5f;
        public float karmaLevel = 0f;
        public int currentLives = 3;
        public int maxLives = 3;
        public int lastEndangeredSpawnDay = -999;
    }

    [Serializable]
    public class PlayerData
    {
        public int coins = 0;
        public Float3 playerPosition; // default (0,0,0)
        public Float4 playerRotation; // default (0,0,0,0) -> treat as �not set�
    }


    [Serializable]
    public class InventoryData
    {
        public List<InventoryItemData> boatItems = new List<InventoryItemData>();
        public List<EngineItemData> rigEngines = new List<EngineItemData>();
        public List<GearItemData> rigGear = new List<GearItemData>();
        public List<CollectorData> deployedCollectors = new List<CollectorData>();
    }

    [Serializable]
    public class InventoryItemData
    {
        public string fishIdKey; // stable id
        public string fishId;
        public bool juvenile;
        public int rotSteps;
        public int gridId;
        public List<Vector2Int> cells = new List<Vector2Int>();
        public Vector2Int size = new Vector2Int(1, 1);
        public Vector2Int anchor = Vector2Int.zero;
    }

    [Serializable]
    public class EngineItemData
    {
        public string idKey;
        public int gridId;
        public int rotSteps;
        public List<Vector2Int> cells = new List<Vector2Int>();
        public float distanceTraveled = 0f; // Engine durability tracking
    }

    [Serializable]
    public class GearItemData
    {
        public string idKey;
        public int gridId;
        public int rotSteps;
        public List<Vector2Int> cells = new List<Vector2Int>();
        public int usesRemaining = -1;
    }

    [Serializable]
    public class CollectorData
    {
        public string collectorType; // "Trash", "Oil", "Fishing"
        public string dataIdKey; // ID of the collector data asset
        public Float3 position;
        public Float4 rotation;
        public int currentItemCount;
        public float deploymentTime;
        public int deploymentDay;
        public float deploymentTimeOfDay;
        public List<string> collectedItemIds = new List<string>(); // IDs of collected items
        public List<CollectedItemData> collectedItems = new List<CollectedItemData>(); // Full item data
        public string originalGearIdKey; // ID of the original gear item
        public int originalGearUsesRemaining;
        public int originalGearRotSteps;
    }

    [Serializable]
    public class CollectedItemData
    {
        public string fishName; // FishData.fishName
        public string fishIdKey; // FishData.idKey
        public bool isJuvenile; // FishData.juvenile
        public bool isMutant; // FishData.isMutant
        public string spriteName; // For restoration reference
    }

    [Serializable]
    public class QuestData
    {
        public Dictionary<string, int> questStages = new Dictionary<string, int>();
        public List<string> unlockedEncounters = new List<string>();
        public List<string> caughtFish = new List<string>();
        public List<string> metNPCs = new List<string>(); // Track which NPCs have been met
        public List<string> firstMeetFlags = new List<string>(); // Track first meet flags (e.g., "MayorIntroDone", "AndengIntroDone")
        
        // Quest-specific progress data (slot-specific)
        public Dictionary<string, int> questProgressInts = new Dictionary<string, int>(); // e.g., "ApoDaluyongNightFishRemaining", "KylaQuestTrashGiven"
        public Dictionary<string, bool> questProgressBools = new Dictionary<string, bool>(); // e.g., "ApoDaluyongQuestCleared", "KylaQuestCompleted"
        public Dictionary<string, string> questProgressStrings = new Dictionary<string, string>(); // e.g., "Codex_SongsOfTheNight_Progress"
    }

    [Serializable]
    public class GlobalFlagsData
    {
        public Dictionary<string, bool> flags = new Dictionary<string, bool>();
        public Dictionary<string, int> intFlags = new Dictionary<string, int>();
        public Dictionary<string, float> floatFlags = new Dictionary<string, float>();
        public Dictionary<string, string> stringFlags = new Dictionary<string, string>();
    }

    [Serializable]
    public class PlayerPrefsData
    {
        public Dictionary<string, int> intValues = new Dictionary<string, int>();
        public Dictionary<string, float> floatValues = new Dictionary<string, float>();
        public Dictionary<string, string> stringValues = new Dictionary<string, string>();
    }

    [Serializable]
    public class AchievementData
    {
        public Dictionary<string, bool> unlockedAchievements = new Dictionary<string, bool>();
        public Dictionary<string, int> achievementCounters = new Dictionary<string, int>(); // For tracking progress
    }

    [Serializable]
    public class FishdexData
    {
        public List<string> caughtFishSpecies = new List<string>(); // Fish species that have been caught
    }

    [Serializable]
    public class SoundSystemData
    {
        // Volume settings
        public float masterVolume = 1f;
        public float backgroundMusicVolume = 0.8f;
        public float sfxVolume = 1f;
        public float environmentVolume = 0.7f;
        public float dialogueVolume = 1f;
        
        // Current music state
        public string currentIslandName = "";
        public bool isOnIsland = false;
        public bool isPlayingMorningMusic = false;
        public bool isPlayingNightMusic = false;
        public bool wasOnIslandLastFrame = false;
        
        // Environment music state
        public bool playEnvironmentWhenUndocked = true;
        public bool muteEnvironmentInDockView = true;
    }

    /// <summary>
    /// Metadata for save slots (display info, integrity check)
    /// </summary>
    [Serializable]
    public class SaveMetadata
    {
        public int version = 1;
        public long timestamp;
        public string checksum;
        public string gameVersion;

        // Display information
        public string dayLabel;
        public string timeLabel;
        public int coins;
        public float pollutionLevel;
        public float karmaLevel;
        public string lastSavedTime;
    }
}
