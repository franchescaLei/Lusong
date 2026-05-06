using System.Collections.Generic;
using UnityEngine;

namespace SaveSystem
{
    /// <summary>
    /// Bridge component to safely access QuestManager private data
    /// </summary>
    public class QuestDataBridge : MonoBehaviour
    {
        public static QuestDataBridge Instance { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Get all quest stages from QuestManager
        /// </summary>
        public Dictionary<string, int> GetAllQuestStages()
        {
            var questStages = new Dictionary<string, int>();
            var questManager = QuestManager.Instance;
            
            if (questManager == null) return questStages;

            // Get quest stages from QuestManager's quest definitions
            foreach (var questDef in questManager.questDefinitions)
            {
                if (questDef == null || string.IsNullOrEmpty(questDef.id)) continue;
                
                int stage = questManager.GetStage(questDef.id);
                questStages[questDef.id] = stage;
            }

            return questStages;
        }

        /// <summary>
        /// Set all quest stages in QuestManager
        /// </summary>
        public void SetAllQuestStages(Dictionary<string, int> questStages)
        {
            var questManager = QuestManager.Instance;
            if (questManager == null) return;

            foreach (var kvp in questStages)
            {
                questManager.SetStage(kvp.Key, kvp.Value, silent: true);
            }
        }

        /// <summary>
        /// Get all unlocked encounters
        /// </summary>
        public List<string> GetAllUnlockedEncounters()
        {
            var encounters = new List<string>();
            
            // Known encounter IDs - you may need to expand this list
            var knownEncounters = new[]
            {
                "Shokoy",
                "Sirena", 
                "Berberoka",
                "Bakunawa"
            };

            foreach (var encounter in knownEncounters)
            {
                if (EncounterTracker.Has(encounter))
                {
                    encounters.Add(encounter);
                }
            }

            return encounters;
        }

        /// <summary>
        /// Set all unlocked encounters
        /// </summary>
        public void SetAllUnlockedEncounters(List<string> encounters)
        {
            // Clear existing encounters first
            var knownEncounters = new[]
            {
                "Shokoy",
                "Sirena",
                "Berberoka", 
                "Bakunawa"
            };

            foreach (var encounter in knownEncounters)
            {
                EncounterTracker.Clear(encounter);
            }

            // Set new encounters
            foreach (var encounter in encounters)
            {
                EncounterTracker.Mark(encounter);
            }
        }

        /// <summary>
        /// Get all caught fish from FishDexTracker
        /// </summary>
        public List<string> GetAllCaughtFish()
        {
            var caughtFish = new List<string>();
            
            // We need to check all possible fish data
            // This is a simplified approach - you may need to expand this
            var fishDatabase = FindFirstObjectByType<FishDatabase>();
            if (fishDatabase != null)
            {
                // Access fish database to get all fish types
                // This will depend on your FishDatabase implementation
                CollectCaughtFishFromDatabase(fishDatabase, caughtFish);
            }

            return caughtFish;
        }

        /// <summary>
        /// Set all caught fish in FishDexTracker
        /// </summary>
        public void SetAllCaughtFish(List<string> caughtFish)
        {
            // Clear existing fish dex entries
            // This would require access to FishDexTracker's internal data
            // For now, we'll implement a simplified version
            
            // Mark all fish as caught
            foreach (var fishName in caughtFish)
            {
                // We need to find the FishData for this fish name
                var fishData = FindFishDataByName(fishName);
                if (fishData != null)
                {
                    FishdexTracker.MarkCaught(fishData);
                }
            }
        }

        private void CollectCaughtFishFromDatabase(FishDatabase fishDatabase, List<string> caughtFish)
        {
            // This method would need to be implemented based on your FishDatabase structure
            // For now, we'll use a reflection-based approach to access the fish data
            try
            {
                var fishListField = typeof(FishDatabase).GetField("fishList", 
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                if (fishListField != null)
                {
                    var fishList = fishListField.GetValue(fishDatabase) as System.Collections.IList;
                    if (fishList != null)
                    {
                        foreach (var fish in fishList)
                        {
                            if (fish is FishData fishData && FishdexTracker.HasCaught(fishData))
                            {
                                caughtFish.Add(fishData.fishName);
                            }
                        }
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[QuestDataBridge] Could not access fish database: {e.Message}");
            }
        }

        private FishData FindFishDataByName(string fishName)
        {
            // Find FishData by name - this is a simplified approach
            var fishDatabase = FindFirstObjectByType<FishDatabase>();
            if (fishDatabase == null) return null;

            try
            {
                var fishListField = typeof(FishDatabase).GetField("fishList",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                if (fishListField != null)
                {
                    var fishList = fishListField.GetValue(fishDatabase) as System.Collections.IList;
                    if (fishList != null)
                    {
                        foreach (var fish in fishList)
                        {
                            if (fish is FishData fishData && fishData.fishName == fishName)
                            {
                                return fishData;
                            }
                        }
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[QuestDataBridge] Could not find fish data for {fishName}: {e.Message}");
            }

            return null;
        }
    }
}
