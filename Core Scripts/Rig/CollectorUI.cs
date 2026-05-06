using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Unified UI system for interacting with deployed collectors (both trash and oil)
/// </summary>
public class CollectorUI : MonoBehaviour
{
    [Header("UI References")]
    public GameObject collectorPanel;
    public TextMeshProUGUI collectorNameText;
    public TextMeshProUGUI deployedTimeText;
    public TextMeshProUGUI itemAmountText;
    public Slider fillProgressSlider;
    public Button collectItemsButton;
    public Button retrieveButton;
    public Button closeButton;
    
    [Header("Interaction Prompt")]
    public GameObject interactionPrompt;
    public TextMeshProUGUI promptText;
    
    public static CollectorUI Instance { get; private set; }
    
    private CollectorInstance currentCollector;
    
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    
    void Start()
    {
        // Don't deactivate collectorPanel in Start() - let it stay in whatever state it was set to
        // if (collectorPanel != null)
        //     collectorPanel.SetActive(false);
      
        SetupButtonListeners();
    }
    
    void OnEnable()
    {
        // Refresh button setup when GameObject becomes active
        // This ensures buttons work consistently like FishingMinigameUI
        RefreshButtonSetup();
    }
    
    void Update()
    {
        if (currentCollector != null)
        {
            UpdateUI();
        }
    }
    
    private void SetupButtonListeners()
    {
        if (collectItemsButton != null)
            collectItemsButton.onClick.AddListener(OnCollectItemsClicked);
            
        if (retrieveButton != null)
            retrieveButton.onClick.AddListener(OnRetrieveClicked);
            
        if (closeButton != null)
            closeButton.onClick.AddListener(OnCloseClicked);
    }
    
    /// <summary>
    /// Refreshes button setup to ensure listeners are properly connected
    /// Similar to FishingMinigameUI's approach for consistent button behavior
    /// </summary>
    private void RefreshButtonSetup()
    {
        // Clear existing listeners to prevent duplicates
        if (collectItemsButton != null)
        {
            collectItemsButton.onClick.RemoveAllListeners();
            collectItemsButton.onClick.AddListener(OnCollectItemsClicked);
        }
        
        if (retrieveButton != null)
        {
            retrieveButton.onClick.RemoveAllListeners();
            retrieveButton.onClick.AddListener(OnRetrieveClicked);
        }
        
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(OnCloseClicked);
        }
        
        Debug.Log("[CollectorUI] Button setup refreshed - listeners reconnected");
    }
    
    /// <summary>
    /// Ensures collector panel reference is valid, reassigning if necessary
    /// </summary>
    private void EnsureCollectorPanelReference()
    {
        if (collectorPanel == null)
        {
            Debug.Log("[CollectorUI] collectorPanel is null, attempting to reassign...");
            
            // Try to find the panel as a child of this GameObject
            var childPanel = transform.Find("CollectorPanel");
            if (childPanel != null)
            {
                collectorPanel = childPanel.gameObject;
                Debug.Log("[CollectorUI] Found collector panel as child GameObject");
                return;
            }
            
            // Try to find by name in the scene
            var possibleNames = new[] { "CollectorPanel", "CollectorUIPanel", "CollectorPanelCanvas" };
            foreach (var name in possibleNames)
            {
                var foundPanel = GameObject.Find(name);
                if (foundPanel != null)
                {
                    collectorPanel = foundPanel;
                    Debug.Log($"[CollectorUI] Found collector panel with name: {name}");
                    return;
                }
            }
            
            // Try to find any child GameObject that might be the panel
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (child.name.ToLower().Contains("panel"))
                {
                    collectorPanel = child.gameObject;
                    Debug.Log($"[CollectorUI] Found potential collector panel: {child.name}");
                    return;
                }
            }
            
            Debug.LogWarning("[CollectorUI] Could not find collector panel! Make sure it exists in the scene.");
        }
    }
    
    
    public void ShowCollectorPanel(CollectorInstance collector)
    {
        if (collector == null) 
        {
            Debug.LogWarning("[CollectorUI] ShowCollectorPanel called with null collector!");
            return;
        }
        
        currentCollector = collector;
        
        // Ensure collector panel reference is valid
        EnsureCollectorPanelReference();
        
        if (collectorPanel != null)
        {
            collectorPanel.SetActive(true);
            
            // Refresh button setup to ensure listeners are properly connected
            RefreshButtonSetup();
            
            UpdateUI();
            Debug.Log($"[CollectorUI] Collector panel activated for {GetCollectorDisplayName(collector)}");
        }
        else
        {
            Debug.LogError("[CollectorUI] collectorPanel is null! Make sure it's assigned in the inspector.");
        }
        
        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);
    }
    
    public void HideCollectorPanel()
    {
        // Ensure collector panel reference is valid
        EnsureCollectorPanelReference();
        
        if (collectorPanel != null)
            collectorPanel.SetActive(false);
            
        currentCollector = null;
    }
    
    
    private void UpdateUI()
    {
        if (currentCollector == null) return;
        
        // Update collector name
        if (collectorNameText != null)
            collectorNameText.text = GetCollectorDisplayName(currentCollector);
        
        // Update deployed time (using game time)
        if (deployedTimeText != null)
        {
            float deployedGameHours = currentCollector.GetDeployedGameHours();
            deployedTimeText.text = $"{deployedGameHours:F1} hours";
        }
        
        // Update item amount
        if (itemAmountText != null)
        {
            string itemType = currentCollector.collectorType == CollectorInstance.CollectorType.Trash ? "trash" : 
                             currentCollector.collectorType == CollectorInstance.CollectorType.Oil ? "oil" : "fish";
            itemAmountText.text = $"Amount of collected {itemType}: {currentCollector.CurrentItemCount}/{currentCollector.MaxCapacity}";
        }
        
        // Update progress slider
        if (fillProgressSlider != null)
            fillProgressSlider.value = currentCollector.FillPercentage;
        
        // Update button states
        if (collectItemsButton != null)
            collectItemsButton.interactable = currentCollector.CurrentItemCount > 0;
        
        if (retrieveButton != null)
            retrieveButton.interactable = true;
    }
    
    private string GetCollectorDisplayName(CollectorInstance collector)
    {
        if (collector == null) return "Collector";
        
        if (collector.collectorType == CollectorInstance.CollectorType.Trash && collector.trashData != null)
            return collector.trashData.displayName;
        else if (collector.collectorType == CollectorInstance.CollectorType.Oil && collector.oilData != null)
            return collector.oilData.displayName;
        else if (collector.collectorType == CollectorInstance.CollectorType.Fishing && collector.fishingData != null)
            return collector.fishingData.displayName;
        
        return "Collector";
    }
    
    
    private void OnCollectItemsClicked()
    {
        Debug.Log("[CollectorUI] Collect button clicked!");
        
        if (currentCollector == null) 
        {
            Debug.LogWarning("[CollectorUI] Collect button clicked but currentCollector is null!");
            return;
        }
        
        // Get the amount of items before collecting
        int itemCount = currentCollector.CurrentItemCount;
        Debug.Log($"[CollectorUI] About to collect {itemCount} items from {GetCollectorDisplayName(currentCollector)}");
        
        // Transfer items to player inventory
        currentCollector.TransferItemsToPlayer();
        
        // Show feedback
        if (GameManager.Instance != null)
        {
            string itemType = currentCollector.collectorType == CollectorInstance.CollectorType.Trash ? "trash" : 
                             currentCollector.collectorType == CollectorInstance.CollectorType.Oil ? "oil" : "fish";
            GameManager.Instance.SendMessage("Toast", 
                $"Collected {itemCount} {itemType} items!", 
                SendMessageOptions.DontRequireReceiver);
        }
        
        // Update UI
        UpdateUI();
        
        Debug.Log("[CollectorUI] Collect operation completed successfully");
    }
    
    private void OnRetrieveClicked()
    {
        Debug.Log("[CollectorUI] Retrieve button clicked - calling GameManager.ExitCollectorView");
        
        if (currentCollector == null) return;
        
        // Return collector to rig inventory
        currentCollector.ReturnToInventory();
        
        // Use GameManager's exit method to properly restore game state
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ExitCollectorView();
            
            // Show feedback
            string itemType = currentCollector.collectorType == CollectorInstance.CollectorType.Trash ? "trash" : 
                             currentCollector.collectorType == CollectorInstance.CollectorType.Oil ? "oil" : "fish";
            GameManager.Instance.SendMessage("Toast", 
                $"{itemType.Substring(0, 1).ToUpper() + itemType.Substring(1)} collector retrieved to rig inventory!", 
                SendMessageOptions.DontRequireReceiver);
        }
        else
        {
            Debug.LogError("[CollectorUI] GameManager.Instance is null! Falling back to HideCollectorPanel");
            HideCollectorPanel();
        }
    }
    
    private void OnCloseClicked()
    {
        // SFX: close collector UI
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("ClosePanel");

        Debug.Log("[CollectorUI] Close button clicked - calling GameManager.ExitCollectorView");
        
        // Use GameManager's exit method to properly restore game state
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ExitCollectorView();
        }
        else
        {
            Debug.LogError("[CollectorUI] GameManager.Instance is null! Falling back to HideCollectorPanel");
            HideCollectorPanel();
        }
    }
    
    /// <summary>
    /// Show interaction prompt when player is near collector
    /// </summary>
    public void ShowInteractionPrompt(string message = "Press to interact with collector")
    {
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(true);
            if (promptText != null)
                promptText.text = message;
        }
    }
    
    /// <summary>
    /// Hide interaction prompt
    /// </summary>
    public void HideInteractionPrompt()
    {
        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);
    }
}
