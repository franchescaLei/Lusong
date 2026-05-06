using System.Collections.Generic;
using UnityEngine;

namespace SaveSystem
{
    /// <summary>
    /// Bridge component to safely access inventory managers' private data
    /// </summary>
    public class InventoryDataBridge : MonoBehaviour
    {
        public static InventoryDataBridge Instance { get; private set; }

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
        /// Clear all inventory data
        /// </summary>
        public void ClearAllInventories()
        {
            ClearBoatInventory();
            ClearRigEngines();
            ClearRigGear();
        }

        /// <summary>
        /// Clear boat inventory
        /// </summary>
        public void ClearBoatInventory()
        {
            var inventoryManager = InventoryManager.I;
            if (inventoryManager == null) return;

            try
            {
                // Access private collections through reflection
                var itemsField = typeof(InventoryManager).GetField("items", 
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                var byGridIdField = typeof(InventoryManager).GetField("byGridId",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                if (itemsField != null)
                {
                    var items = itemsField.GetValue(inventoryManager) as System.Collections.IList;
                    if (items != null) items.Clear();
                }

                if (byGridIdField != null)
                {
                    var byGridId = byGridIdField.GetValue(inventoryManager) as System.Collections.IDictionary;
                    if (byGridId != null) byGridId.Clear();
                }

                // Trigger change event - we can't invoke from outside, so we'll skip this
                // The inventory manager will handle its own change events
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[InventoryDataBridge] Failed to clear boat inventory: {e.Message}");
            }
        }

        /// <summary>
        /// Clear rig engines
        /// </summary>
        public void ClearRigEngines()
        {
            var engineManager = EngineInventoryManager.I;
            if (engineManager == null) return;

            try
            {
                var itemsField = typeof(EngineInventoryManager).GetField("items",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                var byGridIdField = typeof(EngineInventoryManager).GetField("byGridId",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                if (itemsField != null)
                {
                    var items = itemsField.GetValue(engineManager) as System.Collections.IList;
                    if (items != null) items.Clear();
                }

                if (byGridIdField != null)
                {
                    var byGridId = byGridIdField.GetValue(engineManager) as System.Collections.IDictionary;
                    if (byGridId != null) byGridId.Clear();
                }

                // Trigger change event - we can't invoke from outside, so we'll skip this
                // The engine manager will handle its own change events
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[InventoryDataBridge] Failed to clear rig engines: {e.Message}");
            }
        }

        /// <summary>
        /// Clear rig gear
        /// </summary>
        public void ClearRigGear()
        {
            var gearManager = RigGearInventoryManager.I;
            if (gearManager == null) return;

            try
            {
                var itemsField = typeof(RigGearInventoryManager).GetField("items",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                var byGridIdField = typeof(RigGearInventoryManager).GetField("byGridId",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                if (itemsField != null)
                {
                    var items = itemsField.GetValue(gearManager) as System.Collections.IList;
                    if (items != null) items.Clear();
                }

                if (byGridIdField != null)
                {
                    var byGridId = byGridIdField.GetValue(gearManager) as System.Collections.IDictionary;
                    if (byGridId != null) byGridId.Clear();
                }

                // Trigger change event - we can't invoke from outside, so we'll skip this
                // The gear manager will handle its own change events
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[InventoryDataBridge] Failed to clear rig gear: {e.Message}");
            }
        }

        /// <summary>
        /// Restore boat inventory items
        /// </summary>
        public void RestoreBoatInventory(List<InventoryItemData> items)
        {
            var inventoryManager = InventoryManager.I;
            if (inventoryManager == null) return;

            try
            {
                var itemsField = typeof(InventoryManager).GetField("items",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                var byGridIdField = typeof(InventoryManager).GetField("byGridId",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                if (itemsField == null || byGridIdField == null) return;

                var itemsList = itemsField.GetValue(inventoryManager) as System.Collections.IList;
                var byGridIdDict = byGridIdField.GetValue(inventoryManager) as System.Collections.IDictionary;

                if (itemsList == null || byGridIdDict == null) return;

                // Track used gridIds to avoid collisions when restoring
                var usedIds = new HashSet<int>();
                foreach (System.Collections.DictionaryEntry kv in byGridIdDict)
                {
                    if (kv.Key is int k) usedIds.Add(k);
                }
                int nextId = usedIds.Count > 0 ? Mathf.Max(0, MaxValue(usedIds)) + 1 : 0;

                foreach (var itemData in items)
                {
                    // Resolve FishData: prefer idKey, fallback to name
                    FishData fishData = null;
                    if (!string.IsNullOrEmpty(itemData.fishIdKey))
                    {
                        fishData = FindFishDataByIdKey(itemData.fishIdKey);
                    }
                    if (fishData == null)
                    {
                        fishData = FindFishDataByName(itemData.fishId);
                    }
                    if (fishData == null) continue;

                    // Create InventoryItem
                    var inventoryItem = new InventoryItem
                    {
                        data = fishData,
                        juvenile = itemData.juvenile,
                        rotSteps = itemData.rotSteps,
                        gridId = itemData.gridId,
                        size = itemData.size,
                        anchor = itemData.anchor
                    };
                    
                    // Preserve footprint cells; if none, fallback to anchor as a single cell
                    if (itemData.cells != null && itemData.cells.Count > 0)
                    {
                        inventoryItem.cells.AddRange(itemData.cells);
                    }
                    else
                    {
                        // Fallback: use anchor as the single cell
                        inventoryItem.cells.Add(itemData.anchor);
                    }

                    // Ensure a unique, valid gridId
                    int gid = inventoryItem.gridId;
                    if (gid < 0 || usedIds.Contains(gid))
                    {
                        // assign a new unique id
                        gid = nextId;
                        nextId++;
                        while (usedIds.Contains(gid)) gid++;
                        inventoryItem.gridId = gid;
                    }
                    usedIds.Add(gid);

                    // Add to collections
                    itemsList.Add(inventoryItem);
                    byGridIdDict[gid] = inventoryItem;
                }

                // Force inventory refresh by calling onChanged if available
                try
                {
                    var onChangedField = typeof(InventoryManager).GetField("onChanged",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    
                    if (onChangedField != null)
                    {
                        var onChanged = onChangedField.GetValue(inventoryManager) as System.Action;
                        onChanged?.Invoke();
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[InventoryDataBridge] Could not invoke onChanged: {ex.Message}");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[InventoryDataBridge] Failed to restore boat inventory: {e.Message}");
            }
        }

        private static int MaxValue(HashSet<int> set)
        {
            int max = 0;
            foreach (var v in set) if (v > max) max = v;
            return max;
        }

        private FishData FindFishDataByIdKey(string idKey)
        {
            if (string.IsNullOrEmpty(idKey)) return null;
            try
            {
                var allFish = Resources.FindObjectsOfTypeAll<FishData>();
                foreach (var fish in allFish)
                {
                    if (fish != null && fish.idKey == idKey)
                    {
                        return fish;
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[InventoryDataBridge] Could not find FishData for idKey {idKey}: {e.Message}");
            }
            return null;
        }

        /// <summary>
        /// Restore rig engines
        /// </summary>
        public void RestoreRigEngines(List<EngineItemData> items)
        {
            var engineManager = EngineInventoryManager.I;
            if (engineManager == null) return;

            try
            {
                // Disable PlayerPrefs auto-saving during restore to prevent conflicts
                DisableEngineManagerAutoSave(engineManager, true);
                var itemsField = typeof(EngineInventoryManager).GetField("items",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                var byGridIdField = typeof(EngineInventoryManager).GetField("byGridId",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                if (itemsField == null || byGridIdField == null) return;

                var itemsList = itemsField.GetValue(engineManager) as System.Collections.IList;
                var byGridIdDict = byGridIdField.GetValue(engineManager) as System.Collections.IDictionary;

                if (itemsList == null || byGridIdDict == null) return;

                foreach (var itemData in items)
                {
                    // Find EngineData by idKey
                    var engineData = FindEngineDataByIdKey(itemData.idKey);
                    if (engineData == null) continue;

                    // Create EngineInventoryItem
                    var engineItem = new EngineInventoryItem
                    {
                        data = engineData,
                        gridId = itemData.gridId,
                        rotSteps = itemData.rotSteps,
                        anchor = Vector2Int.zero,
                        size = new Vector2Int(1, 1),
                        distanceTraveled = itemData.distanceTraveled
                    };
                    engineItem.cells.AddRange(itemData.cells);

                    // Add to collections
                    itemsList.Add(engineItem);
                    byGridIdDict[itemData.gridId] = engineItem;
                }

                // Force trigger change events to notify UI systems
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
                    Debug.LogWarning($"[InventoryDataBridge] Could not invoke engine manager onChanged: {ex.Message}");
                }
                
                // Re-enable PlayerPrefs auto-saving after restore
                DisableEngineManagerAutoSave(engineManager, false);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[InventoryDataBridge] Failed to restore rig engines: {e.Message}");
                
                // Ensure auto-save is re-enabled even on error
                try { DisableEngineManagerAutoSave(engineManager, false); } catch { }
            }
        }

        /// <summary>
        /// Restore rig gear
        /// </summary>
        public void RestoreRigGear(List<GearItemData> items)
        {
            var gearManager = RigGearInventoryManager.I;
            if (gearManager == null) return;

            try
            {
                // Disable PlayerPrefs auto-saving during restore to prevent conflicts
                DisableGearManagerAutoSave(gearManager, true);
                var itemsField = typeof(RigGearInventoryManager).GetField("items",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                var byGridIdField = typeof(RigGearInventoryManager).GetField("byGridId",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                if (itemsField == null || byGridIdField == null) return;

                var itemsList = itemsField.GetValue(gearManager) as System.Collections.IList;
                var byGridIdDict = byGridIdField.GetValue(gearManager) as System.Collections.IDictionary;

                if (itemsList == null || byGridIdDict == null) return;

                foreach (var itemData in items)
                {
                    // Find RigUsableData by idKey
                    var gearData = FindGearDataByIdKey(itemData.idKey);
                    if (gearData == null) continue;

                    // Create RigGearInventoryItem
                    var gearItem = new RigGearInventoryItem
                    {
                        data = gearData,
                        gridId = itemData.gridId,
                        rotSteps = itemData.rotSteps,
                        usesRemaining = itemData.usesRemaining
                    };
                    gearItem.cells.AddRange(itemData.cells);

                    // Add to collections
                    itemsList.Add(gearItem);
                    byGridIdDict[itemData.gridId] = gearItem;
                }

                // Force trigger change events to notify UI systems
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
                    Debug.LogWarning($"[InventoryDataBridge] Could not invoke gear manager onChanged: {ex.Message}");
                }
                
                // Re-enable PlayerPrefs auto-saving after restore
                DisableGearManagerAutoSave(gearManager, false);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[InventoryDataBridge] Failed to restore rig gear: {e.Message}");
                
                // Ensure auto-save is re-enabled even on error
                try { DisableGearManagerAutoSave(gearManager, false); } catch { }
            }
        }

        private FishData FindFishDataByName(string fishName)
        {
            // Try to find FishDatabase in the scene
            var fishDatabase = FindFirstObjectByType<FishDatabase>();
            if (fishDatabase != null)
            {
                try
                {
                    // Try common field names for FishDatabase
                    var fields = typeof(FishDatabase).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                    foreach (var field in fields)
                    {
                        if (field.FieldType == typeof(System.Collections.Generic.List<FishData>))
                        {
                            var fishList = field.GetValue(fishDatabase) as System.Collections.Generic.List<FishData>;
                            if (fishList != null)
                            {
                                foreach (var fish in fishList)
                                {
                                    if (fish != null && fish.fishName == fishName)
                                    {
                                        return fish;
                                    }
                                }
                            }
                        }
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[InventoryDataBridge] Could not access fish database: {e.Message}");
                }
            }

            // Fallback: search all FishData assets in the project
            try
            {
                var allFishData = Resources.FindObjectsOfTypeAll<FishData>();
                foreach (var fish in allFishData)
                {
                    if (fish != null && fish.fishName == fishName)
                    {
                        return fish;
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[InventoryDataBridge] Could not find fish data for {fishName}: {e.Message}");
            }

            Debug.LogWarning($"[InventoryDataBridge] Could not find FishData for: {fishName}");
            return null;
        }

        private EngineData FindEngineDataByIdKey(string idKey)
        {
            if (string.IsNullOrEmpty(idKey)) return null;
            
            try
            {
                // Search in Resources folders (same pattern as EngineInventoryManager)
                var allEngines = Resources.LoadAll<EngineData>("Engines");
                foreach (var engine in allEngines)
                {
                    if (engine != null && engine.idKey == idKey)
                    {
                        return engine;
                    }
                }
                
                // Fallback: search all EngineData assets in the project
                var allEngineAssets = Resources.FindObjectsOfTypeAll<EngineData>();
                foreach (var engine in allEngineAssets)
                {
                    if (engine != null && engine.idKey == idKey)
                    {
                        return engine;
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[InventoryDataBridge] Error finding EngineData for {idKey}: {e.Message}");
            }
            
            Debug.LogWarning($"[InventoryDataBridge] Could not find EngineData for idKey: {idKey}");
            return null;
        }

        private RigUsableData FindGearDataByIdKey(string idKey)
        {
            if (string.IsNullOrEmpty(idKey)) return null;
            
            try
            {
                // Search in Resources folders (same pattern as RigGearInventoryManager)
                var allGear = Resources.LoadAll<RigUsableData>("Gear");
                foreach (var gear in allGear)
                {
                    if (gear != null && gear.idKey == idKey)
                    {
                        return gear;
                    }
                }
                
                // Fallback: search all RigUsableData assets in the project
                var allGearAssets = Resources.FindObjectsOfTypeAll<RigUsableData>();
                foreach (var gear in allGearAssets)
                {
                    if (gear != null && gear.idKey == idKey)
                    {
                        return gear;
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[InventoryDataBridge] Error finding RigUsableData for {idKey}: {e.Message}");
            }
            
            Debug.LogWarning($"[InventoryDataBridge] Could not find RigUsableData for idKey: {idKey}");
            return null;
        }

        /// <summary>
        /// Temporarily disable/enable auto-saving in EngineInventoryManager to prevent conflicts during load
        /// </summary>
        private void DisableEngineManagerAutoSave(EngineInventoryManager manager, bool disable)
        {
            try
            {
                // We can't easily disable the Save() calls in EngineInventoryManager without modifying it,
                // so instead we'll temporarily clear the PlayerPrefs key and restore it later
                if (disable)
                {
                    // Store current PlayerPrefs data and clear it to prevent conflicts
                    if (PlayerPrefs.HasKey("BINHI_Engines_v1"))
                    {
                        string backup = PlayerPrefs.GetString("BINHI_Engines_v1");
                        PlayerPrefs.SetString("BINHI_Engines_v1_BACKUP", backup);
                        PlayerPrefs.DeleteKey("BINHI_Engines_v1");
                    }
                }
                else
                {
                    // Restore original PlayerPrefs data if we had one
                    if (PlayerPrefs.HasKey("BINHI_Engines_v1_BACKUP"))
                    {
                        string backup = PlayerPrefs.GetString("BINHI_Engines_v1_BACKUP");
                        PlayerPrefs.SetString("BINHI_Engines_v1", backup);
                        PlayerPrefs.DeleteKey("BINHI_Engines_v1_BACKUP");
                    }
                }
                PlayerPrefs.Save();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[InventoryDataBridge] Could not manage engine auto-save: {e.Message}");
            }
        }

        /// <summary>
        /// Temporarily disable/enable auto-saving in RigGearInventoryManager to prevent conflicts during load
        /// </summary>
        private void DisableGearManagerAutoSave(RigGearInventoryManager manager, bool disable)
        {
            try
            {
                // We can't easily disable the Save() calls in RigGearInventoryManager without modifying it,
                // so instead we'll temporarily clear the PlayerPrefs key and restore it later
                if (disable)
                {
                    // Store current PlayerPrefs data and clear it to prevent conflicts
                    if (PlayerPrefs.HasKey("BINHI_Gear_v1"))
                    {
                        string backup = PlayerPrefs.GetString("BINHI_Gear_v1");
                        PlayerPrefs.SetString("BINHI_Gear_v1_BACKUP", backup);
                        PlayerPrefs.DeleteKey("BINHI_Gear_v1");
                    }
                }
                else
                {
                    // Restore original PlayerPrefs data if we had one
                    if (PlayerPrefs.HasKey("BINHI_Gear_v1_BACKUP"))
                    {
                        string backup = PlayerPrefs.GetString("BINHI_Gear_v1_BACKUP");
                        PlayerPrefs.SetString("BINHI_Gear_v1", backup);
                        PlayerPrefs.DeleteKey("BINHI_Gear_v1_BACKUP");
                    }
                }
                PlayerPrefs.Save();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[InventoryDataBridge] Could not manage gear auto-save: {e.Message}");
            }
        }
    }
}
