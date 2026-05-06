using System.Collections.Generic;
using UnityEngine;

namespace SaveSystem
{
    /// <summary>
    /// Bridge component to manage NPC meeting state and integrate with save system
    /// </summary>
    public class NPCDataBridge : MonoBehaviour
    {
        public static NPCDataBridge Instance { get; private set; }

        // All NPC keys that track meeting status
        private static readonly string[] NPC_KEYS = new string[]
        {
            "AndengIntroDone",
            "CardingIntroDone", 
            "JopayIntroDone",
            "KulasIntroDone",
            "KylaIntroDone",
            "MayorIntroDone",
            "ResearcherIntroDone",
            "ApoDaluyongIntroDone"
        };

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

        static string SlotPrefix
        {
            get
            {
                int slot = 1;
                try { slot = Mathf.Clamp(GameLoadRequest.SelectedSlot, 1, 3); }
                catch { slot = 1; }
                return $"S{slot}_";
            }
        }

        static string GetNPCKey(string npcId) => $"{SlotPrefix}NPC_{npcId}_Met";

        /// <summary>
        /// Check if an NPC has been met (from PlayerPrefs)
        /// </summary>
        public bool HasMetNPC(string npcKey)
        {
            if (string.IsNullOrEmpty(npcKey)) return false;

            // Check PlayerPrefs (which gets restored from save data)
            return PlayerPrefs.GetInt(GetNPCKey(npcKey), 0) == 1;
        }

        /// <summary>
        /// Mark an NPC as met (updates PlayerPrefs)
        /// </summary>
        public void MarkNPCAsMet(string npcKey)
        {
            if (string.IsNullOrEmpty(npcKey)) return;

            // Update PlayerPrefs immediately
            string fullKey = GetNPCKey(npcKey);
            PlayerPrefs.SetInt(fullKey, 1);
            PlayerPrefs.Save();
            
            Debug.Log($"[NPCDataBridge] Marked NPC as met: {npcKey} (key: {fullKey})");
        }

        /// <summary>
        /// Get all NPC keys that should be tracked
        /// </summary>
        public string[] GetAllNPCKeys() => NPC_KEYS;

        /// <summary>
        /// Collect all NPC meeting data for saving
        /// </summary>
        public List<string> CollectMetNPCs()
        {
            var metNPCs = new List<string>();
            
            foreach (var npcKey in NPC_KEYS)
            {
                if (PlayerPrefs.GetInt(GetNPCKey(npcKey), 0) == 1)
                {
                    metNPCs.Add(npcKey);
                }
            }

            Debug.Log($"[NPCDataBridge] Collected {metNPCs.Count} met NPCs: {string.Join(", ", metNPCs)}");
            return metNPCs;
        }

        /// <summary>
        /// Restore NPC meeting data from save
        /// </summary>
        public void RestoreMetNPCs(List<string> metNPCs)
        {
            if (metNPCs == null) return;

            // Clear existing PlayerPrefs
            foreach (var npcKey in NPC_KEYS)
            {
                PlayerPrefs.DeleteKey(GetNPCKey(npcKey));
            }

            // Restore from save data
            foreach (var npcKey in metNPCs)
            {
                PlayerPrefs.SetInt(GetNPCKey(npcKey), 1);
            }

            PlayerPrefs.Save();
            Debug.Log($"[NPCDataBridge] Restored {metNPCs.Count} met NPCs: {string.Join(", ", metNPCs)}");
        }
    }
}
