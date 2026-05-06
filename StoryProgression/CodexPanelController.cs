using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class CodexPanelController : MonoBehaviour
{
    public enum Tab { Quests, Fishdex, Encounters, Achievements, Tutorial }

    // ------------------ Root & Common UI ------------------
    [Header("Root & Common UI")]
    public GameObject root;                 // whole panel; defaults to self if null
    public Image displayImage;              // Big poster image (USED ONLY for Quests/Encounters)
    public Button prevButton;
    public Button nextButton;
    public Button tabQuestsButton;
    public Button tabFishdexButton;
    public Button tabEncountersButton;
    public Button tabAchievementsButton;
    public Button tabTutorialButton;
    public TMP_Text pageLabel;              // optional "1 / N"

    // ------------------ Panel Management ------------------
    [Header("Panel Management")]
    public GameObject questsPanel;          // Main panel for quests content
    public GameObject fishdexPanel;         // Main panel for fishdex content
    public GameObject encountersPanel;      // Main panel for encounters content
    public GameObject achievementsPanel;    // Main panel for achievements content
    public GameObject tutorialPanel;        // Main panel for tutorial content

    // ------------------ Quests (static posters) ------------------
    [Header("Quests (static posters)")]
    [Tooltip("Quest IDs must match QuestManager.GetStage(id). Order = browse order.")]
    public string[] questIds;
    [Tooltip("Posters for each quest, same order/length as questIds.")]
    public Sprite[] questSprites;
    [Tooltip("Shown if quest is not yet unlocked.")]
    public Sprite questUnknown;
    [Tooltip("Badge image that shows 'Completed' when quest is finished.")]
    public GameObject questCompletionBadge;
    [Tooltip("Optional: button that sets the currently viewed quest as active for the HUD panel.")]
    public Button setActiveQuestButton;     // assign in inspector (Quests tab)

    // ------------------ Fishdex (via database + dual panels) ------------------
    [Header("Fishdex (database)")]
    public FishDatabase fishDb;             // drag your FishDatabase asset here (order preserved)

    [Header("Fishdex Panels (toggle)")]
    public GameObject fishCaughtPanel;      // Panel with fields (Name/Desc/Image)
    public GameObject fishUnknownPanel;     // Static "not caught" panel

    [Header("Fishdex Caught Panel Fields")]
    public Image fishCaughtImage;        // image inside fishCaughtPanel
    public TMP_Text fishNameText;           // name label inside fishCaughtPanel
    public TMP_Text fishDescText;           // description label inside fishCaughtPanel
    public TMP_Text fishLocationText;       // location label inside fishCaughtPanel

    // (Optional) If you want an "unknown fish" sprite shown somewhere in fishUnknownPanel,
    // keep it inside that panel; this controller does not change it.

    // internal list populated from fishDb on enable
    readonly List<FishData> _fishList = new List<FishData>();

    // ------------------ Encounters (mythic sightings) ------------------
    [Header("Encounters (mythic sightings)")]
    [Tooltip("IDs used by EncounterTracker.Mark(id). Order: Bakunawa, Sirena, Shokoy")]
    public string[] encounterIds = new string[] { "Bakunawa", "Sirena", "Shokoy" };
    [Tooltip("Images for each encounter in the same order as encounterIds.")]
    public Sprite[] encounterSprites;
    [Tooltip("Banner shown for unencountered creatures")]
    public Sprite encounterUnknown;
    [Tooltip("Image component inside EncountersPanel for displaying encounter posters")]
    public Image encounterDisplayImage;

    // ------------------ Achievements (static posters) ------------------
    [Header("Achievements (static posters)")]
    [Tooltip("Achievement IDs must match AchievementTracker.IsUnlocked(id). Order = browse order.")]
    public string[] achievementIds;
    [Tooltip("Unlocked sprites for each achievement, same order/length as achievementIds.")]
    public Sprite[] achievementSprites;
    [Tooltip("Locked sprites for each achievement, same order/length as achievementIds.")]
    public Sprite[] achievementLockedSprites;
    [Tooltip("Image component inside the achievements panel to display achievement sprites.")]
    public Image achievementsPanelImage;

    // ------------------ Tutorial (static posters) ------------------
    [Header("Tutorial (static posters)")]
    [Tooltip("Tutorial images in display order. No unlock logic needed.")]
    public Sprite[] tutorialSprites;
    [Tooltip("Image component inside the tutorial panel to display tutorial sprites.")]
    public Image tutorialPanelImage;

    // ------------------ Runtime ------------------
    int index = 0;
    Tab activeTab = Tab.Quests;

    void Awake()
    {
        if (!root) root = gameObject;

        if (tabQuestsButton) tabQuestsButton.onClick.AddListener(() => { PlaySfx("CodexTab"); SwitchTab(Tab.Quests, true); });
        if (tabFishdexButton) tabFishdexButton.onClick.AddListener(() => { PlaySfx("CodexTab"); SwitchTab(Tab.Fishdex, true); });
        if (tabEncountersButton) tabEncountersButton.onClick.AddListener(() => { PlaySfx("CodexTab"); SwitchTab(Tab.Encounters, true); });
        if (tabAchievementsButton) tabAchievementsButton.onClick.AddListener(() => { PlaySfx("CodexTab"); SwitchTab(Tab.Achievements, true); });
        if (tabTutorialButton) tabTutorialButton.onClick.AddListener(() => { PlaySfx("CodexTab"); SwitchTab(Tab.Tutorial, true); });

        if (prevButton) prevButton.onClick.AddListener(() => { PlaySfx("CodexPrev"); Prev(); });
        if (nextButton) nextButton.onClick.AddListener(() => { PlaySfx("CodexNext"); Next(); });

        if (setActiveQuestButton) setActiveQuestButton.onClick.AddListener(SetActiveQuestForCurrentSelection);
    }

    void OnEnable()
    {
        LoadFishFromDatabase();     // auto-pull FishData from FishDatabase (keeps asset order)
        ValidateAchievementArrays(); // validate achievement sprite arrays
        
        // CRITICAL: Check if GameLoadRequest.SelectedSlot is properly set before switching to fishdex
        if (GameLoadRequest.SelectedSlot <= 0)
        {
            Debug.LogWarning($"[CodexPanelController] GameLoadRequest.SelectedSlot is {GameLoadRequest.SelectedSlot}, starting with Quests tab to avoid fishdex issues");
            SwitchTab(Tab.Quests, true);
        }
        else
        {
            Debug.Log($"[CodexPanelController] GameLoadRequest.SelectedSlot is {GameLoadRequest.SelectedSlot}, proceeding with normal initialization");
            SwitchTab(Tab.Quests, true);
        }
    }

    // =============== Public hooks ===============
    public void ClosePanel() 
    {
        // SFX: close codex panel
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("ClosePanel");
            
        root.SetActive(false); 
    }

    // Public helper: call this from a "Set Active" button in Quests tab
    public void SetActiveQuestForCurrentSelection()
    {
        if (activeTab != Tab.Quests) return;
        if (questIds == null || index < 0 || index >= (questIds.Length)) return;
        var id = questIds[index];
        if (!string.IsNullOrEmpty(id)) QuestActivePanelUI.Instance?.SetActiveQuest(id);
    }

    // Called when the panel is opened (e.g., from load game) to refresh active quest
    public void RefreshActiveQuest()
    {
        if (QuestActivePanelUI.Instance != null)
        {
            string activeQuestId = QuestProgressTracker.GetString("ActiveQuestId", "");
            if (!string.IsNullOrEmpty(activeQuestId))
            {
                QuestActivePanelUI.Instance.SetActiveQuest(activeQuestId);
            }
        }
    }

    void PlaySfx(string effectName)
    {
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect(effectName);
    }

    /// <summary>Optional: jump straight to an encounter page (e.g., after a sighting).</summary>
    public void OpenToEncounter(string id)
    {
        int i = System.Array.IndexOf(encounterIds, id);
        if (i < 0) i = 0;
        activeTab = Tab.Encounters;
        index = Mathf.Clamp(i, 0, Mathf.Max(0, GetCount() - 1));
        gameObject.SetActive(true);
        Refresh();
    }

    /// <summary>Optional: external callers (e.g., FishCatchUI) can force a refresh.</summary>
    public void ForceRefresh() => Refresh();
    
    /// <summary>Force complete reinitialization of the codex panel (useful for slot changes).</summary>
    public void ForceReinitialize()
    {
        Debug.Log($"[CodexPanelController] Force reinitializing codex panel for slot change. Current GameLoadRequest.SelectedSlot: {GameLoadRequest.SelectedSlot}");
        
        // Reload fish data from database
        LoadFishFromDatabase();
        
        // Reset to quests tab
        SwitchTab(Tab.Quests, true);
        
        // Force refresh all data
        Refresh();
        
        Debug.Log("[CodexPanelController] Codex panel reinitialization complete");
    }
    
    /// <summary>Delayed refresh to ensure GameLoadRequest.SelectedSlot is properly set</summary>
    public void DelayedRefresh()
    {
        StartCoroutine(DelayedRefreshCoroutine());
    }
    
    private System.Collections.IEnumerator DelayedRefreshCoroutine()
    {
        // Wait a few frames for GameLoadRequest.SelectedSlot to be properly set
        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame();
        
        Debug.Log($"[CodexPanelController] Delayed refresh - GameLoadRequest.SelectedSlot is now {GameLoadRequest.SelectedSlot}");
        
        // Force refresh all data now that the slot should be properly set
        Refresh();
    }
    
    /// <summary>Debug method to manually mark encounters for testing.</summary>
    public void MarkEncounterForTesting(string encounterId)
    {
        EncounterTracker.Mark(encounterId);
        Debug.Log($"[Codex] Manually marked {encounterId} as encountered for testing");
        Refresh();
    }

    // =============== Tab / Nav ===============
    public void SwitchTab(Tab tab, bool resetIndex = false)
    {
        activeTab = tab;
        if (resetIndex) index = 0;

        // Activate the selected panel and deactivate all others
        SetActivePanel(tab);

        Refresh();
    }

    void SetActivePanel(Tab activeTab)
    {
        // Deactivate all panels first
        if (questsPanel) questsPanel.SetActive(false);
        if (fishdexPanel) fishdexPanel.SetActive(false);
        if (encountersPanel) encountersPanel.SetActive(false);
        if (achievementsPanel) achievementsPanel.SetActive(false);
        if (tutorialPanel) tutorialPanel.SetActive(false);

        // Hide Set Active button when not in Quests tab
        if (setActiveQuestButton && activeTab != Tab.Quests)
        {
            setActiveQuestButton.gameObject.SetActive(false);
            setActiveQuestButton.interactable = false;
        }

        // Activate only the selected panel
        switch (activeTab)
        {
            case Tab.Quests:
                if (questsPanel) questsPanel.SetActive(true);
                break;
            case Tab.Fishdex:
                if (fishdexPanel) fishdexPanel.SetActive(true);
                break;
            case Tab.Encounters:
                if (encountersPanel) encountersPanel.SetActive(true);
                break;
            case Tab.Achievements:
                if (achievementsPanel) achievementsPanel.SetActive(true);
                break;
            case Tab.Tutorial:
                if (tutorialPanel) tutorialPanel.SetActive(true);
                break;
        }
    }

    public void Prev()
    {
        if (index > 0) { index--; Refresh(); }
    }

    public void Next()
    {
        int count = GetCount();
        if (index < count - 1) { index++; Refresh(); }
    }

    // =============== Core refresh ===============
    void Refresh()
    {
        int count = GetCount();

        // Prev/Next interactability
        if (prevButton) prevButton.interactable = index > 0;
        if (nextButton) nextButton.interactable = index < Mathf.Max(0, count - 1);

        // Page label
        if (pageLabel) pageLabel.text = (count > 0) ? $"{index + 1} / {count}" : "0 / 0";

        // Switch per-tab visuals
        switch (activeTab)
        {
            case Tab.Quests:
                ShowQuestsVisual(count);
                break;
            case Tab.Fishdex:
                ShowFishdexVisual(count);
                break;
            case Tab.Encounters:
                ShowEncountersVisual(count);
                break;
            case Tab.Achievements:
                ShowAchievementsVisual(count);
                break;
            case Tab.Tutorial:
                ShowTutorialVisual(count);
                break;
        }
    }

    // ----- Quests -----
    void ShowQuestsVisual(int count)
    {
        // Ensure Fishdex panels are hidden when not in Fishdex
        ToggleFishdexPanels(false, false);

        // Use displayImage for quest posters
        Sprite s = (count > 0 && index < count) ? GetQuestSprite(index) : null;
        if (displayImage)
        {
            displayImage.sprite = s;
            displayImage.enabled = (s != null);
        }

        // Show/hide quest completion badge based on quest completion status
        if (questCompletionBadge)
        {
            bool isCompleted = (count > 0 && index < count) ? IsQuestCompleted(index) : false;
            questCompletionBadge.SetActive(isCompleted);
        }

        // Set Active button visibility (only for unlocked/known quests, not completed, and only in Quests tab)
        if (setActiveQuestButton)
        {
            bool show = false;
            if (activeTab == Tab.Quests && count > 0 && index < count && questIds != null && index < questIds.Length)
            {
                bool unlocked = IsQuestUnlocked(index);
                bool completed = IsQuestCompleted(index);
                show = unlocked && !completed;
            }
            setActiveQuestButton.gameObject.SetActive(show);
            setActiveQuestButton.interactable = show;
        }
    }

    Sprite GetQuestSprite(int i)
    {
        bool unlocked = IsQuestUnlocked(i);
        return unlocked ? questSprites[i] : questUnknown;
    }

    bool IsQuestUnlocked(int i)
    {
        if (i == 0) return true; // Quest 1 always visible
        if (questIds == null || i >= questIds.Length) return false;

        var qm = QuestManager.Instance;
        if (qm == null) return false;

        string id = questIds[i];
        if (string.IsNullOrEmpty(id)) return false;

        // Your QuestManager exposes GetStage(id). Treat stage >= 1 as unlocked.
        return qm.GetStage(id) >= 1;
    }

    bool IsQuestCompleted(int i)
    {
        if (questIds == null || i >= questIds.Length) return false;

        var qm = QuestManager.Instance;
        if (qm == null) return false;

        string id = questIds[i];
        if (string.IsNullOrEmpty(id)) return false;

        int currentStage = qm.GetStage(id);

        // Check if quest has a definition with maxStage
        var questDef = qm.questDefinitions.Find(def => def != null && def.id == id);
        if (questDef != null)
        {
            // Quest is completed when it reaches its maximum stage
            return currentStage >= questDef.maxStage;
        }

        // If no definition found, don't consider quest completed (return false)
        // This prevents quests from showing as completed immediately when they start
        return false;
    }

    // ----- Fishdex -----
    void ShowFishdexVisual(int count)
    {
        // Hide Set Active button when not in Quests tab
        if (setActiveQuestButton)
        {
            setActiveQuestButton.gameObject.SetActive(false);
            setActiveQuestButton.interactable = false;
        }

        // Do NOT touch displayImage for Fishdex; we only use the two panels.
        if (displayImage) { displayImage.sprite = null; displayImage.enabled = false; }

        if (count <= 0 || index >= count)
        {
            ToggleFishdexPanels(false, true); // show unknown as a fallback
            return;
        }

        var f = _fishList[index];
        bool caught = (f != null) && FishdexTracker.HasCaught(f);

        ToggleFishdexPanels(caught, !caught);

        if (caught && f != null)
        {
            // Fill the caught panel fields
            if (fishCaughtImage) { fishCaughtImage.sprite = f.fishSprite; fishCaughtImage.preserveAspect = true; }
            if (fishNameText) fishNameText.text = f.fishName;
            if (fishDescText) fishDescText.text = string.IsNullOrEmpty(f.shortDescription) ? "—" : f.shortDescription;
            if (fishLocationText) fishLocationText.text = string.IsNullOrEmpty(f.location) ? "Unknown Location" : f.location;
        }
    }

    void ToggleFishdexPanels(bool showCaught, bool showUnknown)
    {
        if (fishCaughtPanel && fishCaughtPanel.activeSelf != showCaught)
            fishCaughtPanel.SetActive(showCaught);

        if (fishUnknownPanel && fishUnknownPanel.activeSelf != showUnknown)
            fishUnknownPanel.SetActive(showUnknown);
    }

    void LoadFishFromDatabase()
    {
        _fishList.Clear();

        if (!fishDb)
        {
            Debug.LogWarning("[Codex] No FishDatabase assigned. Fishdex will be empty.");
            return;
        }

        if (fishDb.allFish == null || fishDb.allFish.Count == 0)
        {
            Debug.LogWarning("[Codex] FishDatabase has no entries.");
            return;
        }

        foreach (var f in fishDb.allFish)
            if (f) _fishList.Add(f);
    }
    
    void ValidateAchievementArrays()
    {
        if (achievementIds == null || achievementIds.Length == 0)
        {
            Debug.LogWarning("[Codex] No achievement IDs configured.");
            return;
        }
        
        int expectedLength = achievementIds.Length;
        
        // Check unlocked sprites array
        if (achievementSprites == null || achievementSprites.Length != expectedLength)
        {
            Debug.LogWarning($"[Codex] Achievement unlocked sprites array length mismatch. Expected: {expectedLength}, Got: {achievementSprites?.Length ?? 0}");
        }
        
        // Check locked sprites array
        if (achievementLockedSprites == null || achievementLockedSprites.Length != expectedLength)
        {
            Debug.LogWarning($"[Codex] Achievement locked sprites array length mismatch. Expected: {expectedLength}, Got: {achievementLockedSprites?.Length ?? 0}");
        }
        
        // Check for null sprites
        if (achievementSprites != null)
        {
            for (int i = 0; i < achievementSprites.Length; i++)
            {
                if (achievementSprites[i] == null)
                    Debug.LogWarning($"[Codex] Achievement unlocked sprite at index {i} is null.");
            }
        }
        
        if (achievementLockedSprites != null)
        {
            for (int i = 0; i < achievementLockedSprites.Length; i++)
            {
                if (achievementLockedSprites[i] == null)
                    Debug.LogWarning($"[Codex] Achievement locked sprite at index {i} is null.");
            }
        }
    }
    

    // ----- Encounters -----
    void ShowEncountersVisual(int count)
    {
        // Hide Set Active button when not in Quests tab
        if (setActiveQuestButton)
        {
            setActiveQuestButton.gameObject.SetActive(false);
            setActiveQuestButton.interactable = false;
        }

        // Hide Fishdex panels when not in Fishdex
        ToggleFishdexPanels(false, false);

        // Use encounterDisplayImage for encounter posters
        Sprite s = (count > 0 && index < count) ? GetEncounterSprite(index) : null;
        if (encounterDisplayImage)
        {
            encounterDisplayImage.sprite = s;
            encounterDisplayImage.enabled = (s != null);
        }
    }
    
    Sprite GetEncounterSprite(int i)
    {
        bool unlocked = IsEncounterUnlocked(i);
        return unlocked ? encounterSprites[i] : encounterUnknown;
    }
    
    bool IsEncounterUnlocked(int i)
    {
        if (i == 0) return true; // Bakunawa always visible
        if (encounterIds == null || i >= encounterIds.Length) return false;
        
        string id = encounterIds[i];
        if (string.IsNullOrEmpty(id)) return false;
        
        return EncounterTracker.Has(id);
    }
    


    // ----- Achievements -----
    void ShowAchievementsVisual(int count)
    {
        // Hide Set Active button when not in Quests tab
        if (setActiveQuestButton)
        {
            setActiveQuestButton.gameObject.SetActive(false);
            setActiveQuestButton.interactable = false;
        }

        // Ensure Fishdex panels are hidden when not in Fishdex
        ToggleFishdexPanels(false, false);

        // Hide display image for achievements (we use achievements panel image instead)
        if (displayImage) { displayImage.sprite = null; displayImage.enabled = false; }

        // Use achievements panel image for achievement sprites
        Sprite s = (count > 0 && index < count) ? GetAchievementSprite(index) : null;
        if (achievementsPanelImage)
        {
            achievementsPanelImage.sprite = s;
            achievementsPanelImage.enabled = (s != null);
        }
    }

    Sprite GetAchievementSprite(int i)
    {
        bool unlocked = IsAchievementUnlocked(i);
        
        // Use individual locked/unlocked sprites for each achievement
        if (unlocked)
        {
            // Return unlocked sprite if available
            if (achievementSprites != null && i < achievementSprites.Length && achievementSprites[i] != null)
                return achievementSprites[i];
        }
        else
        {
            // Return locked sprite if available
            if (achievementLockedSprites != null && i < achievementLockedSprites.Length && achievementLockedSprites[i] != null)
                return achievementLockedSprites[i];
        }
        
        // Fallback: if no specific sprite is available, return null
        return null;
    }

    bool IsAchievementUnlocked(int i)
    {
        if (achievementIds == null || i >= achievementIds.Length) return false;

        string id = achievementIds[i];
        if (string.IsNullOrEmpty(id)) return false;

        // Use AchievementTracker to check if achievement is unlocked
        return AchievementTracker.IsUnlocked(id);
    }


    // ----- Tutorial -----
    void ShowTutorialVisual(int count)
    {
        // Hide Set Active button when not in Quests tab
        if (setActiveQuestButton)
        {
            setActiveQuestButton.gameObject.SetActive(false);
            setActiveQuestButton.interactable = false;
        }

        // Hide Fishdex panels when not in Fishdex
        ToggleFishdexPanels(false, false);

        // Hide display image for tutorial (we use tutorial panel image instead)
        if (displayImage) { displayImage.sprite = null; displayImage.enabled = false; }

        // Use tutorial panel image for tutorial sprites
        Sprite s = (count > 0 && index < count) ? GetTutorialSprite(index) : null;
        if (tutorialPanelImage)
        {
            tutorialPanelImage.sprite = s;
            tutorialPanelImage.enabled = (s != null);
        }
    }

    Sprite GetTutorialSprite(int i)
    {
        if (tutorialSprites == null || i < 0 || i >= tutorialSprites.Length) return null;
        return tutorialSprites[i];
    }

    // =============== Count helper ===============
    int GetCount()
    {
        switch (activeTab)
        {
            case Tab.Quests: return Mathf.Min(questIds?.Length ?? 0, questSprites?.Length ?? 0);
            case Tab.Fishdex: return _fishList.Count;
            case Tab.Encounters: return Mathf.Min(encounterIds?.Length ?? 0, encounterSprites?.Length ?? 0);
            case Tab.Achievements: return Mathf.Min(achievementIds?.Length ?? 0, achievementSprites?.Length ?? 0);
            case Tab.Tutorial: return tutorialSprites?.Length ?? 0; // Simple array length
            default: return 0;
        }
    }
}
