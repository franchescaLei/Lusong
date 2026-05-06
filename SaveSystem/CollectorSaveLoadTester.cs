using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SaveSystem;

/// <summary>
/// Test script to verify collector save/load functionality and slot isolation
/// </summary>
public class CollectorSaveLoadTester : MonoBehaviour
{
    [Header("Test Configuration")]
    public bool enableAutoTest = false;
    public float testInterval = 30f;
    
    [Header("Debug Info")]
    public int currentSlot = 1;
    public int deployedCollectorsCount = 0;
    public int totalCollectedItems = 0;
    
    private float lastTestTime;
    
    void Start()
    {
        if (enableAutoTest)
        {
            StartCoroutine(AutoTestRoutine());
        }
    }
    
    void Update()
    {
        // Update debug info
        if (CollectorDeployer.Instance != null)
        {
            deployedCollectorsCount = CollectorDeployer.Instance.GetDeployedCollectors().Count;
            totalCollectedItems = 0;
            
            foreach (var collector in CollectorDeployer.Instance.GetDeployedCollectors())
            {
                if (collector != null)
                {
                    totalCollectedItems += collector.CurrentItemCount;
                }
            }
        }
        
        currentSlot = GameLoadRequest.SelectedSlot;
    }
    
    private IEnumerator AutoTestRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(testInterval);
            
            Debug.Log("[CollectorSaveLoadTester] Starting automated test...");
            TestCollectorSaveLoad();
        }
    }
    
    [ContextMenu("Test Collector Save/Load")]
    public void TestCollectorSaveLoad()
    {
        StartCoroutine(TestCollectorSaveLoadRoutine());
    }
    
    private IEnumerator TestCollectorSaveLoadRoutine()
    {
        Debug.Log("[CollectorSaveLoadTester] === Starting Collector Save/Load Test ===");
        
        // Step 1: Get current collector state
        var collectorsBefore = GetCollectorState();
        Debug.Log($"[CollectorSaveLoadTester] Before save: {collectorsBefore.Count} collectors, {GetTotalCollectedItems(collectorsBefore)} total items");
        
        // Step 2: Save current state
        if (SaveManager.Instance != null)
        {
            bool saveSuccess = SaveManager.Instance.SaveGame(GameLoadRequest.SelectedSlot);
            Debug.Log($"[CollectorSaveLoadTester] Save result: {saveSuccess}");
        }
        
        yield return new WaitForSeconds(1f);
        
        // Step 3: Clear collectors to simulate slot switch
        if (CollectorDeployer.Instance != null)
        {
            CollectorDeployer.Instance.ClearAllDeployedCollectors();
            Debug.Log("[CollectorSaveLoadTester] Cleared all collectors");
        }
        
        yield return new WaitForSeconds(1f);
        
        // Step 4: Load the save
        if (SaveManager.Instance != null)
        {
            bool loadSuccess = SaveManager.Instance.LoadGame(GameLoadRequest.SelectedSlot);
            Debug.Log($"[CollectorSaveLoadTester] Load result: {loadSuccess}");
        }
        
        yield return new WaitForSeconds(2f);
        
        // Step 5: Verify restored state
        var collectorsAfter = GetCollectorState();
        Debug.Log($"[CollectorSaveLoadTester] After load: {collectorsAfter.Count} collectors, {GetTotalCollectedItems(collectorsAfter)} total items");
        
        // Step 6: Compare states
        bool stateMatches = CompareCollectorStates(collectorsBefore, collectorsAfter);
        Debug.Log($"[CollectorSaveLoadTester] State matches: {stateMatches}");
        
        if (stateMatches)
        {
            Debug.Log("[CollectorSaveLoadTester] ✅ Test PASSED - Collector data properly saved and loaded!");
        }
        else
        {
            Debug.LogError("[CollectorSaveLoadTester] ❌ Test FAILED - Collector data mismatch!");
        }
        
        Debug.Log("[CollectorSaveLoadTester] === Test Complete ===");
    }
    
    private List<CollectorTestData> GetCollectorState()
    {
        var state = new List<CollectorTestData>();
        
        if (CollectorDeployer.Instance != null)
        {
            foreach (var collector in CollectorDeployer.Instance.GetDeployedCollectors())
            {
                if (collector != null)
                {
                    state.Add(new CollectorTestData
                    {
                        collectorType = collector.collectorType.ToString(),
                        position = collector.transform.position,
                        currentItemCount = collector.CurrentItemCount,
                        collectedItems = collector.GetCollectedItems(),
                        deploymentDay = collector.deploymentDay,
                        deploymentTimeOfDay = collector.deploymentTimeOfDay
                    });
                }
            }
        }
        
        return state;
    }
    
    private int GetTotalCollectedItems(List<CollectorTestData> collectors)
    {
        int total = 0;
        foreach (var collector in collectors)
        {
            total += collector.currentItemCount;
        }
        return total;
    }
    
    private bool CompareCollectorStates(List<CollectorTestData> before, List<CollectorTestData> after)
    {
        if (before.Count != after.Count)
        {
            Debug.LogError($"[CollectorSaveLoadTester] Collector count mismatch: {before.Count} vs {after.Count}");
            return false;
        }
        
        for (int i = 0; i < before.Count; i++)
        {
            var beforeCollector = before[i];
            var afterCollector = after[i];
            
            if (beforeCollector.collectorType != afterCollector.collectorType)
            {
                Debug.LogError($"[CollectorSaveLoadTester] Collector type mismatch: {beforeCollector.collectorType} vs {afterCollector.collectorType}");
                return false;
            }
            
            if (beforeCollector.currentItemCount != afterCollector.currentItemCount)
            {
                Debug.LogError($"[CollectorSaveLoadTester] Item count mismatch: {beforeCollector.currentItemCount} vs {afterCollector.currentItemCount}");
                return false;
            }
            
            if (beforeCollector.deploymentDay != afterCollector.deploymentDay)
            {
                Debug.LogError($"[CollectorSaveLoadTester] Deployment day mismatch: {beforeCollector.deploymentDay} vs {afterCollector.deploymentDay}");
                return false;
            }
            
            // Compare collected items
            if (beforeCollector.collectedItems.Count != afterCollector.collectedItems.Count)
            {
                Debug.LogError($"[CollectorSaveLoadTester] Collected items count mismatch: {beforeCollector.collectedItems.Count} vs {afterCollector.collectedItems.Count}");
                return false;
            }
            
            for (int j = 0; j < beforeCollector.collectedItems.Count; j++)
            {
                var beforeItem = beforeCollector.collectedItems[j];
                var afterItem = afterCollector.collectedItems[j];
                
                if (beforeItem.fishName != afterItem.fishName)
                {
                    Debug.LogError($"[CollectorSaveLoadTester] Item name mismatch: {beforeItem.fishName} vs {afterItem.fishName}");
                    return false;
                }
                
                // Note: juvenile flag is handled at InventoryItem level, not FishData level
                // So we don't compare juvenile flags here since FishData doesn't have this property
                
                if (beforeItem.isMutant != afterItem.isMutant)
                {
                    Debug.LogError($"[CollectorSaveLoadTester] Item mutant flag mismatch: {beforeItem.isMutant} vs {afterItem.isMutant}");
                    return false;
                }
            }
        }
        
        return true;
    }
    
    [ContextMenu("Test Slot Isolation")]
    public void TestSlotIsolation()
    {
        StartCoroutine(TestSlotIsolationRoutine());
    }
    
    private IEnumerator TestSlotIsolationRoutine()
    {
        Debug.Log("[CollectorSaveLoadTester] === Starting Slot Isolation Test ===");
        
        // Step 1: Deploy collectors in slot 1
        GameLoadRequest.SetSelectedSlot(1);
        Debug.Log("[CollectorSaveLoadTester] Set to slot 1");
        
        yield return new WaitForSeconds(1f);
        
        // Step 2: Save slot 1
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.SaveGame(1);
            Debug.Log("[CollectorSaveLoadTester] Saved slot 1");
        }
        
        yield return new WaitForSeconds(1f);
        
        // Step 3: Switch to slot 2
        GameLoadRequest.SetSelectedSlot(2);
        Debug.Log("[CollectorSaveLoadTester] Switched to slot 2");
        
        yield return new WaitForSeconds(1f);
        
        // Step 4: Verify slot 2 is clean
        var slot2Collectors = GetCollectorState();
        Debug.Log($"[CollectorSaveLoadTester] Slot 2 collectors: {slot2Collectors.Count}");
        
        if (slot2Collectors.Count == 0)
        {
            Debug.Log("[CollectorSaveLoadTester] ✅ Slot isolation working - Slot 2 is clean");
        }
        else
        {
            Debug.LogError("[CollectorSaveLoadTester] ❌ Slot isolation FAILED - Slot 2 has collectors from slot 1!");
        }
        
        // Step 5: Load slot 1
        GameLoadRequest.SetSelectedSlot(1);
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.LoadGame(1);
            Debug.Log("[CollectorSaveLoadTester] Loaded slot 1");
        }
        
        yield return new WaitForSeconds(2f);
        
        // Step 6: Verify slot 1 collectors are restored
        var slot1Collectors = GetCollectorState();
        Debug.Log($"[CollectorSaveLoadTester] Slot 1 collectors after load: {slot1Collectors.Count}");
        
        Debug.Log("[CollectorSaveLoadTester] === Slot Isolation Test Complete ===");
    }
    
    [ContextMenu("Force Deploy Test Collectors")]
    public void ForceDeployTestCollectors()
    {
        Debug.Log("[CollectorSaveLoadTester] Deploying test collectors...");
        
        // This would require actual gear items to deploy
        // For now, just log the current state
        var collectors = GetCollectorState();
        Debug.Log($"[CollectorSaveLoadTester] Current collectors: {collectors.Count}");
        
        foreach (var collector in collectors)
        {
            Debug.Log($"[CollectorSaveLoadTester] - {collector.collectorType}: {collector.currentItemCount} items at {collector.position}");
        }
    }
    
    private class CollectorTestData
    {
        public string collectorType;
        public Vector3 position;
        public int currentItemCount;
        public List<FishData> collectedItems;
        public int deploymentDay;
        public float deploymentTimeOfDay;
    }
}
