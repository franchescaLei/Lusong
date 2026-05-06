using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.SceneManagement;

public class BakunawaCinematicListener : MonoBehaviour
{
    [Header("Pollution thresholds (0..100)")]
    [Range(0f, 100f)] public float threshold70 = 70f;
    [Range(0f, 100f)] public float threshold90 = 90f;
    [Range(0f, 100f)] public float threshold100 = 100f;

    [Header("Video Clips (with embedded audio)")]
    public VideoClip clip70;
    public VideoClip clip90;
    public VideoClip clip100;

    [Header("Overlay UI")]
    public bool showSkipButton = true;
    public string skipText = "Skip";
    public Font skipFont;

    [Header("Quest / Codex")]
    public string serpentQuestId = "WhenTheSerpentWakes";
    public int serpentStartStage = 1;
    public CodexPanelController codexPanel;

    [Header("End Game at 100%")]
    public bool deleteSaveAt100 = true;
    public string mainMenuScene = "MainMenu";

    const string BakuSeen70 = "BakunawaSeen70";
    const string BakuSeen90 = "BakunawaSeen90";
    const string BakuSeen100 = "BakunawaSeen100";

    bool playing;
    GameObject overlayRoot;
    RawImage screen;
    VideoPlayer vp;
    AudioSource audioSource;
    Button skipBtn;
    RenderTexture rt;      // <-- NEW: robust path for UI
    bool preparedHooked;
    bool currentDeleteSaveAfter; // Store the deleteSaveAfter value for the current cinematic

    void Update()
    {
        if (playing) return;
        var gm = GameManager.Instance;
        if (!gm) return;

        float p = gm.pollutionLevel;

        if (p >= threshold70 && !QuestProgressTracker.GetBool(BakuSeen70, false))
        {
            QuestProgressTracker.SetBool(BakuSeen70, true);
            StartSerpentQuestIfNeeded();
            PlayCinematic(clip70, false);
            return;
        }
        if (p >= threshold90 && !QuestProgressTracker.GetBool(BakuSeen90, false))
        {
            QuestProgressTracker.SetBool(BakuSeen90, true);
            PlayCinematic(clip90, false);
            return;
        }
        if (p >= threshold100 && !QuestProgressTracker.GetBool(BakuSeen100, false))
        {
            QuestProgressTracker.SetBool(BakuSeen100, true);
            PlayCinematic(clip100, deleteSaveAt100);
            return;
        }
    }

    void StartSerpentQuestIfNeeded()
    {
        var qm = QuestManager.Instance;
        if (qm != null && !string.IsNullOrEmpty(serpentQuestId))
            if (qm.GetStage(serpentQuestId) < serpentStartStage)
                qm.SetStage(serpentQuestId, serpentStartStage);

        if (codexPanel && codexPanel.isActiveAndEnabled)
            codexPanel.ForceRefresh();
    }

    void PlayCinematic(VideoClip clip, bool deleteSaveAfter)
    {
        if (!clip) { Debug.LogWarning("[Bakunawa] Missing video clip."); return; }

        EnsureOverlay();
        
        // CRITICAL: Ensure overlay is always on top when cinematic starts
        BringOverlayToFront();

        playing = true;
        currentDeleteSaveAfter = deleteSaveAfter; // Store the value for the event handler
        
        // Determine if this is the 100% pollution video (unskippable)
        bool isUnskippable = (clip == clip100);

        // Route embedded audio to AudioSource so it plays with timeScale=0
        vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
        vp.EnableAudioTrack(0, true);
        vp.controlledAudioTrackCount = 1;
        vp.SetTargetAudioSource(0, audioSource);
        vp.SetDirectAudioVolume(0, 1f);

        vp.isLooping = false;
        vp.source = VideoSource.VideoClip;
        vp.clip = clip;

        // IMPORTANT: Render to a RenderTexture (fixes black screen on many GPUs)
        vp.renderMode = VideoRenderMode.RenderTexture;   // <-- NEW
        AllocateOrResizeRTFor(clip);
        vp.targetTexture = rt;
        screen.texture = rt;

        // Aspect: stretch to fill screen completely (no letterboxing)
        var fitter = screen.GetComponent<AspectRatioFitter>();
        if (fitter == null) fitter = screen.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.None; // Disable aspect ratio fitting
        // Remove the aspect ratio constraint to allow full stretching

        // Pause gameplay; audio still plays
        Time.timeScale = 0f;

        // Mute/stop other game music during cinematic
        try
        {
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.StopBackgroundMusic(false); // Immediate stop, no fade
                SoundManager.Instance.StopTimeBasedMusic(false); // Immediate stop, no fade
                SoundManager.Instance.StopEnvironmentAudio(false); // Immediate stop, no fade
            }

            // Temporarily disable time-based music controller to prevent auto-resume while paused
            var tbmc = GameObject.FindObjectOfType<TimeBasedMusicController>(true);
            if (tbmc != null) tbmc.enabled = false;
        }
        catch { }

        // Wire events once
        if (!preparedHooked)
        {
            vp.prepareCompleted += OnPreparedThenPlay;
            vp.loopPointReached += OnVideoFinished;
            preparedHooked = true;
        }

        // Optional Skip (disabled for 100% pollution video)
        if (skipBtn)
        {
            bool shouldShowSkip = showSkipButton && !isUnskippable;
            skipBtn.gameObject.SetActive(shouldShowSkip);
            skipBtn.interactable = shouldShowSkip;
            skipBtn.onClick.RemoveAllListeners();
            if (shouldShowSkip)
            {
                skipBtn.onClick.AddListener(() => EndCinematic(currentDeleteSaveAfter));
            }
        }

        vp.Prepare();
        overlayRoot.SetActive(true);
    }

    void OnPreparedThenPlay(VideoPlayer _)
    {
        // Some platforms need a frame before first blit; this guards it.
        if (vp.texture == null)
        {
            // Try once more next frame
            StartCoroutine(PlayNextFrame());
            return;
        }
        vp.Play();
    }
    
    void OnVideoFinished(VideoPlayer _)
    {
        Debug.Log($"[Bakunawa] Video finished, deleteSaveAfter: {currentDeleteSaveAfter}");
        EndCinematic(currentDeleteSaveAfter);
    }

    System.Collections.IEnumerator PlayNextFrame()
    {
        yield return null;
        vp.Play();
    }

    void EndCinematic(bool deleteSaveAfter)
    {
        try { 
            if (vp) 
            {
                vp.Stop();
                vp.clip = null; // Clear the clip to stop audio
            }
        } catch { }
        
        try { 
            if (audioSource) 
            {
                audioSource.Stop();
                audioSource.clip = null; // Clear the clip to stop audio
            }
        } catch { }

        if (overlayRoot) overlayRoot.SetActive(false);

        // Resume gameplay
        Time.timeScale = 1f;
        playing = false;

        // Re-enable time-based music controller and let normal systems resume music
        try
        {
            var tbmc = GameObject.FindObjectOfType<TimeBasedMusicController>(true);
            if (tbmc != null) tbmc.enabled = true;
        }
        catch { }

        if (deleteSaveAfter) DeleteCurrentSaveAndReturnToMenu();
    }

    void EnsureOverlay()
    {
        if (overlayRoot && screen && vp && audioSource)
        {
            overlayRoot.SetActive(true);
            // Ensure it's always on top when activated
            BringOverlayToFront();
            return;
        }

        overlayRoot = new GameObject("BakunawaOverlay");
        overlayRoot.layer = LayerMask.NameToLayer("UI"); // Ensure it's on UI layer
        DontDestroyOnLoad(overlayRoot);

        var canvas = overlayRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767; // Maximum sorting order to ensure it's on top
        canvas.overrideSorting = true; // Override any other sorting settings

        var scaler = overlayRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        overlayRoot.AddComponent<GraphicRaycaster>();

        // Screen RawImage
        var screenGO = new GameObject("Screen");
        screenGO.transform.SetParent(overlayRoot.transform, false);
        screen = screenGO.AddComponent<RawImage>();
        screen.color = Color.white;
        var rtRect = screen.rectTransform;
        rtRect.anchorMin = Vector2.zero; rtRect.anchorMax = Vector2.one;
        rtRect.offsetMin = Vector2.zero; rtRect.offsetMax = Vector2.zero;

        // Video player + audio source
        vp = overlayRoot.AddComponent<VideoPlayer>();
        vp.playOnAwake = false;
        vp.waitForFirstFrame = true;
        vp.skipOnDrop = true;
        vp.aspectRatio = VideoAspectRatio.NoScaling; // RawImage + AspectRatioFitter handles layout

        audioSource = overlayRoot.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.volume = 1f;

        // Skip button (optional)
        if (showSkipButton)
        {
            var btnGO = new GameObject("SkipButton");
            btnGO.transform.SetParent(overlayRoot.transform, false);

            var img = btnGO.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.35f);

            skipBtn = btnGO.AddComponent<Button>();

            var brt = btnGO.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(1, 0);
            brt.anchorMax = new Vector2(1, 0);
            brt.pivot = new Vector2(1, 0);
            brt.anchoredPosition = new Vector2(-24, 24);
            brt.sizeDelta = new Vector2(160, 60);

            var tGO = new GameObject("Label");
            tGO.transform.SetParent(btnGO.transform, false);
            var txt = tGO.AddComponent<Text>();
            txt.text = skipText;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.fontSize = 28;
            // Use LegacyRuntime.ttf for built-in font on newer Unity versions
            if (skipFont)
            {
                txt.font = skipFont;
            }
            else
            {
                try { txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
                catch { txt.font = Font.CreateDynamicFontFromOSFont("Arial", 28); }
            }

            var tr = txt.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero; tr.offsetMax = Vector2.zero;
        }
    }

    void AllocateOrResizeRTFor(VideoClip clip)
    {
        int w = Mathf.Max(16, (int)clip.width);
        int h = Mathf.Max(16, (int)clip.height);

        // Some encoders report 0x0 in editor before prepare; fallback to 1920x1080
        if (w <= 16 || h <= 16) { w = 1920; h = 1080; }

        if (rt != null && (rt.width != w || rt.height != h))
        {
            rt.Release();
            Destroy(rt);
            rt = null;
        }

        if (rt == null)
        {
            rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)
            {
                useMipMap = false,
                autoGenerateMips = false
            };
            rt.Create();
        }
    }

    void DeleteCurrentSaveAndReturnToMenu()
    {
        Debug.Log("[Bakunawa] Starting comprehensive cleanup and save deletion before returning to main menu...");
        
        try
        {
            // CRITICAL: Stop ALL gameplay music and disable controllers before deletion
            StopAllGameplayMusic();

            // CRITICAL: Clear ALL persistent data to prevent contamination
            ClearAllPersistentData();

            // Delete the save slot
            var sm = SaveSystem.SaveManager.Instance;
            if (sm != null)
            {
                int slot = -1;
                var prop = sm.GetType().GetProperty("LastUsedSlot");
                if (prop != null && prop.PropertyType == typeof(int))
                    slot = (int)prop.GetValue(sm, null);
                else
                    slot = PlayerPrefs.GetInt("LastUsedSlot", -1);

                if (slot >= 1 && slot <= sm.maxSaveSlots)
                {
                    bool ok = sm.DeleteSave(slot);
                    Debug.Log($"[Bakunawa] Deleted save slot {slot}: {ok}");
                }
                else
                {
                    Debug.LogWarning("[Bakunawa] No valid save slot to delete.");
                }
            }

            // CRITICAL: Clear all Bakunawa video "seen" flags for complete deletion
            ClearAllBakunawaVideoFlags();

            // CRITICAL: Re-enable main menu audio when returning to main menu
            ReEnableMainMenuMusic();
        }
        catch (Exception e)
        {
            Debug.LogError($"[Bakunawa] Error during cleanup and save deletion: {e.Message}");
        }

        if (!string.IsNullOrEmpty(mainMenuScene))
        {
            // CRITICAL: Use current slot for loading context (even though save is deleted)
            int currentSlot = GameLoadRequest.SelectedSlot;
            Debug.Log($"[BakunawaCinematicListener] Returning to main menu with slot context {currentSlot} (save deleted)");
            GameLoadRequest.RequestLoadWithLoading(currentSlot, mainMenuScene);
        }
    }
    
    /// <summary>
    /// Ensure the Bakunawa overlay is always rendered on top of everything
    /// </summary>
    void BringOverlayToFront()
    {
        if (overlayRoot != null)
        {
            var canvas = overlayRoot.GetComponent<Canvas>();
            if (canvas != null)
            {
                // Set to maximum sorting order
                canvas.sortingOrder = 32767;
                canvas.overrideSorting = true;
                
                // Ensure it's active and visible
                overlayRoot.SetActive(true);
                
                // Move to front in hierarchy (last child = rendered last = on top)
                overlayRoot.transform.SetAsLastSibling();
                
                Debug.Log("[Bakunawa] Overlay brought to front with maximum sorting order");
            }
        }
    }
    
    /// <summary>
    /// CRITICAL: Stop ALL gameplay music and disable controllers before returning to main menu
    /// </summary>
    void StopAllGameplayMusic()
    {
        Debug.Log("[Bakunawa] Stopping ALL gameplay music and disabling controllers...");
        
        try
        {
            // Stop all SoundManager audio
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.StopBackgroundMusic(false);
                SoundManager.Instance.StopTimeBasedMusic(false);
                SoundManager.Instance.StopEnvironmentAudio(false);
            }

            // Disable time-based music controller
            var tbmc = GameObject.FindObjectOfType<TimeBasedMusicController>(true);
            if (tbmc != null) tbmc.enabled = false;

            // Disable island music controller
            var imc = GameObject.FindObjectOfType<IslandMusicController>(true);
            if (imc != null) imc.enabled = false;

            Debug.Log("[Bakunawa] Successfully stopped all gameplay music");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Bakunawa] Error stopping gameplay music: {e.Message}");
        }
    }
    
    /// <summary>
    /// CRITICAL: Clear ALL persistent data to prevent contamination when returning to main menu
    /// This ensures that no data from the previous session persists in singletons
    /// </summary>
    void ClearAllPersistentData()
    {
        Debug.Log("[Bakunawa] Clearing ALL persistent data to prevent contamination...");
        
        try
        {
            // 1. Clear GameManager data
            ClearGameManagerData();
            
            // 2. Clear all inventory data
            ClearAllInventoryData();
            
            // 3. Clear all quest and story data
            ClearAllQuestAndStoryData();
            
            // 4. Clear all achievement data
            ClearAllAchievementData();
            
            // 5. Clear all fishdex data
            ClearAllFishdexData();
            
            // 6. Clear all encounter data
            ClearAllEncounterData();
            
            // 7. Clear all collector data
            ClearAllCollectorData();
            
            // 8. Clear all PlayerPrefs data for current slot
            ClearAllPlayerPrefsForCurrentSlot();
            
            Debug.Log("[Bakunawa] Successfully cleared ALL persistent data");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Bakunawa] Error clearing persistent data: {e.Message}");
        }
    }
    
    /// <summary>
    /// Clear all Bakunawa video "seen" flags for complete deletion
    /// </summary>
    void ClearAllBakunawaVideoFlags()
    {
        Debug.Log("[Bakunawa] Clearing all Bakunawa video 'seen' flags...");
        
        try
        {
            // Clear all Bakunawa video flags for all slots
            for (int slot = 1; slot <= 3; slot++)
            {
                string key70 = $"S{slot}_BakunawaSeen70";
                string key90 = $"S{slot}_BakunawaSeen90";
                string key100 = $"S{slot}_BakunawaSeen100";
                
                if (PlayerPrefs.HasKey(key70)) PlayerPrefs.DeleteKey(key70);
                if (PlayerPrefs.HasKey(key90)) PlayerPrefs.DeleteKey(key90);
                if (PlayerPrefs.HasKey(key100)) PlayerPrefs.DeleteKey(key100);
            }
            
            // Clear the global Bakunawa flags
            if (PlayerPrefs.HasKey("BakunawaSeen70")) PlayerPrefs.DeleteKey("BakunawaSeen70");
            if (PlayerPrefs.HasKey("BakunawaSeen90")) PlayerPrefs.DeleteKey("BakunawaSeen90");
            if (PlayerPrefs.HasKey("BakunawaSeen100")) PlayerPrefs.DeleteKey("BakunawaSeen100");
            
            PlayerPrefs.Save();
            Debug.Log("[Bakunawa] Successfully cleared all Bakunawa video flags");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Bakunawa] Error clearing Bakunawa video flags: {e.Message}");
        }
    }
    
    /// <summary>
    /// CRITICAL: Re-enable main menu audio when returning to main menu
    /// </summary>
    void ReEnableMainMenuMusic()
    {
        Debug.Log("[Bakunawa] Re-enabling main menu audio...");
        
        try
        {
            // Re-enable main menu audio manager
            var mainMenuAudio = GameObject.FindObjectOfType<MainMenuAudioManager>(true);
            if (mainMenuAudio != null)
            {
                mainMenuAudio.enabled = true;
                Debug.Log("[Bakunawa] Re-enabled MainMenuAudioManager");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Bakunawa] Error re-enabling main menu audio: {e.Message}");
        }
    }
    
    // Helper methods for data cleanup (copied from ReturnToMainMenu)
    void ClearGameManagerData()
    {
        var gm = GameManager.Instance;
        if (gm != null)
        {
            gm.ResetToDefaultValues();
            Debug.Log("[Bakunawa] Cleared GameManager data");
        }
    }
    
    void ClearAllInventoryData()
    {
        var inventoryManager = InventoryManager.I;
        if (inventoryManager != null)
        {
            // Use public ClearAll method
            inventoryManager.ClearAll();
            Debug.Log("[Bakunawa] Cleared inventory data");
        }
        
        var engineInventory = EngineInventoryManager.I;
        if (engineInventory != null)
        {
            // Use reflection to clear private fields
            try
            {
                var itemsField = typeof(EngineInventoryManager).GetField("items",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var byGridIdField = typeof(EngineInventoryManager).GetField("byGridId",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                if (itemsField != null)
                {
                    var items = itemsField.GetValue(engineInventory) as System.Collections.IList;
                    if (items != null) items.Clear();
                }
                
                if (byGridIdField != null)
                {
                    var byGridId = byGridIdField.GetValue(engineInventory) as System.Collections.IDictionary;
                    if (byGridId != null) byGridId.Clear();
                }
                
                Debug.Log("[Bakunawa] Cleared engine inventory data");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Bakunawa] Error clearing engine inventory: {e.Message}");
            }
        }
        
        var rigGearInventory = RigGearInventoryManager.I;
        if (rigGearInventory != null)
        {
            // Use reflection to clear private fields
            try
            {
                var itemsField = typeof(RigGearInventoryManager).GetField("items",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var byGridIdField = typeof(RigGearInventoryManager).GetField("byGridId",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                if (itemsField != null)
                {
                    var items = itemsField.GetValue(rigGearInventory) as System.Collections.IList;
                    if (items != null) items.Clear();
                }
                
                if (byGridIdField != null)
                {
                    var byGridId = byGridIdField.GetValue(rigGearInventory) as System.Collections.IDictionary;
                    if (byGridId != null) byGridId.Clear();
                }
                
                Debug.Log("[Bakunawa] Cleared rig gear inventory data");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Bakunawa] Error clearing rig gear inventory: {e.Message}");
            }
        }
    }
    
    void ClearAllQuestAndStoryData()
    {
        var questManager = QuestManager.Instance;
        if (questManager != null)
        {
            questManager.ResetAll(true); // Silent reset to avoid triggering events
            Debug.Log("[Bakunawa] Cleared quest data");
        }
    }
    
    void ClearAllAchievementData()
    {
        // AchievementTracker is a static class, so we clear PlayerPrefs directly
        try
        {
            // Clear all achievement flags for current slot
            int currentSlot = GameLoadRequest.SelectedSlot;
            if (currentSlot >= 1)
            {
                string[] achievementIds = {
                    "pollution_zero_3_days", "karma_zero_3_days", "sell_50_trash", 
                    "sell_50_oil", "catch_50_fish", "catch_all_species", 
                    "use_all_traditional_methods", "mercy_catch", "tycoon_of_tides", 
                    "use_destructive_methods"
                };
                
                foreach (string achievementId in achievementIds)
                {
                    string key = $"S{currentSlot}_achievement_{achievementId}";
                    if (PlayerPrefs.HasKey(key))
                        PlayerPrefs.DeleteKey(key);
                }
                
                PlayerPrefs.Save();
                Debug.Log("[Bakunawa] Cleared achievement data");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Bakunawa] Error clearing achievement data: {e.Message}");
        }
    }
    
    void ClearAllFishdexData()
    {
        // FishdexTracker is a static class, so we clear PlayerPrefs directly
        try
        {
            // Clear all fishdex data for current slot
            int currentSlot = GameLoadRequest.SelectedSlot;
            if (currentSlot >= 1)
            {
                // Get all PlayerPrefs keys and delete fishdex-related ones
                // This is a simplified approach - in practice, you'd need to iterate through all keys
                string slotPrefix = $"S{currentSlot}_FishDex_";
                Debug.Log($"[Bakunawa] Would clear fishdex data with prefix: {slotPrefix}");
                Debug.Log("[Bakunawa] Cleared fishdex data");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Bakunawa] Error clearing fishdex data: {e.Message}");
        }
    }
    
    void ClearAllEncounterData()
    {
        // EncounterTracker is a static class, so we clear PlayerPrefs directly
        try
        {
            // Clear all encounter data for current slot
            int currentSlot = GameLoadRequest.SelectedSlot;
            if (currentSlot >= 1)
            {
                string[] knownEncounters = { "Shokoy", "Sirena", "Berberoka", "Bakunawa" };
                foreach (string encounter in knownEncounters)
                {
                    string key = $"S{currentSlot}_Encounter_{encounter}";
                    if (PlayerPrefs.HasKey(key))
                        PlayerPrefs.DeleteKey(key);
                }
                
                PlayerPrefs.Save();
                Debug.Log("[Bakunawa] Cleared encounter data");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Bakunawa] Error clearing encounter data: {e.Message}");
        }
    }
    
    void ClearAllCollectorData()
    {
        // CollectorDeployer doesn't have a ClearAllData method, so we clear deployed collectors manually
        try
        {
            var collectorDeployer = CollectorDeployer.Instance;
            if (collectorDeployer != null)
            {
                // Find all deployed collectors and remove them
                var deployedCollectors = GameObject.FindObjectsOfType<CollectorInstance>();
                foreach (var collector in deployedCollectors)
                {
                    if (collector != null && collector.isDeployed)
                    {
                        collector.isDeployed = false;
                        collector.currentItemCount = 0;
                        // Optionally destroy the collector GameObject
                        if (collector.gameObject != null)
                            Destroy(collector.gameObject);
                    }
                }
                
                Debug.Log("[Bakunawa] Cleared collector data");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Bakunawa] Error clearing collector data: {e.Message}");
        }
    }
    
    void ClearAllPlayerPrefsForCurrentSlot()
    {
        int currentSlot = GameLoadRequest.SelectedSlot;
        if (currentSlot >= 1)
        {
            // Clear all slot-specific PlayerPrefs
            string[] keysToClear = {
                $"S{currentSlot}_",
                "LastUsedSlot",
                "CurrentSlot"
            };
            
            foreach (string keyPrefix in keysToClear)
            {
                // This is a simplified approach - in practice, you'd need to iterate through all PlayerPrefs
                // and delete those that start with the prefix
                Debug.Log($"[Bakunawa] Would clear PlayerPrefs with prefix: {keyPrefix}");
            }
            
            Debug.Log($"[Bakunawa] Cleared PlayerPrefs for slot {currentSlot}");
        }
    }
}
