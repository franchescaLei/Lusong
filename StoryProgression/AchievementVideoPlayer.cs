using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

/// <summary>
/// Plays achievement completion videos when specific achievements are unlocked.
/// Currently handles the pollution zero achievement video.
/// </summary>
public class AchievementVideoPlayer : MonoBehaviour
{
    [Header("Pollution Achievement Video")]
    public VideoClip pollutionZeroAchievementClip;
    
    [Header("UI Components (Optional - will be created automatically if not assigned)")]
    public GameObject videoPanel;
    public RawImage videoScreen;
    public Button skipButton;
    
    [Header("Video Settings")]
    public bool showSkipButton = true;
    public string skipButtonText = "Skip";
    public float unpauseDelay = 0.1f;
    public float skipDelaySeconds = 40f; // delay before showing skip
    
    [Header("Flow")]
    public string mainMenuScene = "MainMenu";
    
    private bool isPlaying = false;
    
    // Dynamic UI creation (copied from BakunawaCinematicListener)
    private GameObject overlayRoot;
    private RawImage screen;
    private VideoPlayer vp;
    private AudioSource audioSource;
    private Button skipBtn;
    private RenderTexture rt;
    private bool preparedHooked;

    // Audio isolation
    private readonly List<AudioSource> isolatedMutedSources = new List<AudioSource>();
    private readonly List<bool> isolatedPrevMute = new List<bool>();
    private readonly List<float> isolatedPrevVolume = new List<float>();
    
    void Awake()
    {
        // Set up skip button (fallback for inspector-assigned button)
        if (skipButton != null)
        {
            skipButton.onClick.AddListener(SkipVideo);
        }
        
        // Hide panel initially (fallback for inspector-assigned panel)
        if (videoPanel != null)
            videoPanel.SetActive(false);
    }
    
    void Start()
    {
        // Subscribe to achievement events
        // We'll check for the pollution achievement in Update since AchievementTracker doesn't have events
    }
    
    private bool wasAchievementUnlocked = false;
    
    void Update()
    {
        // Check if pollution achievement was just unlocked (now 15% threshold)
        if (!isPlaying && AchievementTracker.IsUnlocked(AchievementTracker.POLLUTION_ZERO_3_DAYS))
        {
            // Get the correct slot for the seen key - use SaveManager's LastUsedSlot if available
            int slotForKey = GameLoadRequest.SelectedSlot;
            var sm = SaveSystem.SaveManager.Instance;
            if (sm != null && sm.LastUsedSlot >= 1)
            {
                // Use 1-based LastUsedSlot directly for the key
                slotForKey = sm.LastUsedSlot;
            }
            
            // Check if this is a new unlock (not already seen)
            string seenKey = $"S{slotForKey}_pollution_achievement_video_seen";
            if (!PlayerPrefs.HasKey(seenKey) && !wasAchievementUnlocked)
            {
                wasAchievementUnlocked = true;
                PlayerPrefs.SetInt(seenKey, 1);
                PlayerPrefs.Save();
                Debug.Log($"[AchievementVideoPlayer] Pollution achievement unlocked! Playing video... (slot {slotForKey})");
                PlayPollutionAchievementVideo();
            }
        }
        else if (!AchievementTracker.IsUnlocked(AchievementTracker.POLLUTION_ZERO_3_DAYS))
        {
            // Reset flag if achievement is not unlocked (for testing/debugging)
            wasAchievementUnlocked = false;
        }
    }
    
    void PlayPollutionAchievementVideo()
    {
        if (pollutionZeroAchievementClip == null)
        {
            Debug.LogWarning("[AchievementVideoPlayer] No pollution achievement video clip assigned!");
            return;
        }
        
        PlayCinematic(pollutionZeroAchievementClip);
    }
    
    void PlayCinematic(VideoClip clip)
    {
        if (!clip) { Debug.LogWarning("[AchievementVideoPlayer] Missing video clip."); return; }

        EnsureOverlay();
        
        // CRITICAL: Ensure overlay is always on top when cinematic starts
        BringOverlayToFront();

        isPlaying = true;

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
        vp.renderMode = VideoRenderMode.RenderTexture;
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

        // Hard audio isolation: mute all AudioSources except our video audio
        IsolateAudioToVideoAudioSource();

        // Wire events once
        if (!preparedHooked)
        {
            vp.prepareCompleted += OnPreparedThenPlay;
            vp.loopPointReached += _ => EndCinematic();
            preparedHooked = true;
        }

        // Optional Skip (delayed reveal)
        if (skipBtn)
        {
            skipBtn.gameObject.SetActive(false);
            skipBtn.interactable = false;
            skipBtn.onClick.RemoveAllListeners();
            skipBtn.onClick.AddListener(() => EndCinematic());
            if (showSkipButton && skipDelaySeconds > 0f)
                StartCoroutine(EnableSkipAfterDelay(skipDelaySeconds));
        }

        vp.Prepare();
        overlayRoot.SetActive(true);
    }

    void IsolateAudioToVideoAudioSource()
    {
        isolatedMutedSources.Clear();
        isolatedPrevMute.Clear();
        isolatedPrevVolume.Clear();
        var all = GameObject.FindObjectsOfType<AudioSource>(true);
        for (int i = 0; i < all.Length; i++)
        {
            var src = all[i];
            if (!src || src == audioSource) continue;
            isolatedMutedSources.Add(src);
            isolatedPrevMute.Add(src.mute);
            isolatedPrevVolume.Add(src.volume);
            src.mute = true;
            if (src.isPlaying) src.Stop();
        }
    }

    void RestoreIsolatedAudio()
    {
        for (int i = 0; i < isolatedMutedSources.Count; i++)
        {
            var src = isolatedMutedSources[i];
            if (!src) continue;
            // Restore previous states
            src.mute = (i < isolatedPrevMute.Count) ? isolatedPrevMute[i] : false;
            if (i < isolatedPrevVolume.Count) src.volume = isolatedPrevVolume[i];
        }
        isolatedMutedSources.Clear();
        isolatedPrevMute.Clear();
        isolatedPrevVolume.Clear();
    }

    IEnumerator EnableSkipAfterDelay(float seconds)
    {
        float t = 0f;
        while (t < seconds && isPlaying)
        {
            t += Time.unscaledDeltaTime; // independent of timescale
            yield return null;
        }
        if (isPlaying && skipBtn)
        {
            skipBtn.gameObject.SetActive(true);
            skipBtn.interactable = true;
        }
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

    System.Collections.IEnumerator PlayNextFrame()
    {
        yield return null;
        vp.Play();
    }

    void EndCinematic()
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

        // Restore non-video audio sources
        RestoreIsolatedAudio();

        if (overlayRoot) overlayRoot.SetActive(false);

        // Resume gameplay
        Time.timeScale = 1f;
        isPlaying = false;
        
        // Re-enable time-based music controller and let normal systems resume music
        try
        {
            var tbmc = GameObject.FindObjectOfType<TimeBasedMusicController>(true);
            if (tbmc != null) tbmc.enabled = true;
        }
        catch { }

        // CRITICAL: Complete Bakunawa quest when achievement video plays
        CompleteBakunawaQuest();

        Debug.Log("[AchievementVideoPlayer] Achievement video completed! Autosaving and returning to main menu...");
        StartCoroutine(SaveAndExitToMainMenu());
    }

    /// <summary>
    /// Complete the Bakunawa quest when achievement video plays
    /// </summary>
    void CompleteBakunawaQuest()
    {
        Debug.Log("[AchievementVideoPlayer] Completing Bakunawa quest...");
        
        // Get the current slot for quest completion
        int currentSlot = GameLoadRequest.SelectedSlot;
        Debug.Log($"[AchievementVideoPlayer] Completing Bakunawa quest for slot {currentSlot}");
        
        // Complete the Bakunawa quest (2 stages total)
        var questManager = QuestManager.Instance;
        if (questManager != null)
        {
            // Set to stage 2 (completed) - there are only 2 stages
            questManager.SetStage("WhenTheSerpentWakes", 2);
            Debug.Log("[AchievementVideoPlayer] ✅ Bakunawa quest completed (stage 2/2)");
        }
        else
        {
            Debug.LogWarning("[AchievementVideoPlayer] QuestManager not found, cannot complete Bakunawa quest");
        }
    }

    /// <summary>
    /// Save player coins to prevent them from becoming zero during auto-save
    /// </summary>
    void SavePlayerCoins()
    {
        Debug.Log("[AchievementVideoPlayer] Saving player coins before auto-save...");
        
        // Get the current player coins
        var coinsManager = PlayerCoinsManager.Instance;
        if (coinsManager != null)
        {
            int currentCoins = coinsManager.Coins;
            Debug.Log($"[AchievementVideoPlayer] Current coins: {currentCoins}");
            
            // Force save the coins to prevent them from being lost during auto-save
            coinsManager.Save();
            Debug.Log($"[AchievementVideoPlayer] ✅ Player coins saved successfully");
        }
        else
        {
            Debug.LogWarning("[AchievementVideoPlayer] PlayerCoinsManager not found, cannot save coins");
        }
    }

    IEnumerator SaveAndExitToMainMenu()
    {
        // Ensure all game music is stopped before exiting
        try
        {
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.StopBackgroundMusic(false);
                SoundManager.Instance.StopTimeBasedMusic(false);
                SoundManager.Instance.StopEnvironmentAudio(false);
            }
        }
        catch { }

        // Small delay to ensure audio stop propagates
        yield return null;

        // CRITICAL: Save player coins before auto-saving to prevent them from becoming zero
        SavePlayerCoins();

        // Use the same save process as the settings panel to ensure consistency
        try
        {
            var sm = SaveSystem.SaveManager.Instance;
            if (sm != null)
            {
                // Use the last used slot (1-based) from SaveManager instead of GameLoadRequest.SelectedSlot
                int slot = sm.LastUsedSlot;
                if (slot < 1)
                {
                    // Fallback to GameLoadRequest.SelectedSlot (both are 1-based)
                    slot = GameLoadRequest.SelectedSlot;
                    Debug.LogWarning($"[AchievementVideoPlayer] SaveManager.LastUsedSlot is {sm.LastUsedSlot}, falling back to GameLoadRequest.SelectedSlot: {slot}");
                }
                
                // CRITICAL: Use the same save process as settings panel
                // Disable auto-save during manual save to prevent conflicts
                SaveSystem.SaveOnInventoryChange.SetManualSaveInProgress(true);
                
                bool success = sm.SaveGame(slot);
                
                // CRITICAL: Re-enable auto-save after manual save completes
                SaveSystem.SaveOnInventoryChange.SetManualSaveInProgress(false);
                
                if (success)
                {
                    Debug.Log($"[AchievementVideoPlayer] ✅ Auto-saved slot {slot} successfully (using settings panel save method)");
                    
                    // CRITICAL: Update GameLoadRequest.SelectedSlot to the slot we just saved to
                    // This ensures that from now on, this slot is the active slot for this session
                    GameLoadRequest.SetSelectedSlot(slot);
                    Debug.Log($"[AchievementVideoPlayer] Updated GameLoadRequest.SelectedSlot to {slot} after successful save");
                }
                else
                {
                    Debug.LogError($"[AchievementVideoPlayer] ❌ Failed to auto-save slot {slot}");
                }
            }
            else
            {
                Debug.LogWarning("[AchievementVideoPlayer] SaveManager.Instance is null; cannot auto-save.");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[AchievementVideoPlayer] Error during auto-save: {e.Message}");
        }

        // Listen for main menu load to disable gameplay music controllers if any persist
        SceneManager.sceneLoaded += OnSceneLoadedDisableGameplayMusic;

        // One more frame to flush IO
        yield return null;

        // Load main menu through loading scene
        if (!string.IsNullOrEmpty(mainMenuScene))
        {
            // CRITICAL: Preserve the current slot instead of hardcoding slot 0
            int currentSlot = GameLoadRequest.SelectedSlot;
            Debug.Log($"[AchievementVideoPlayer] Preserving current slot {currentSlot} when returning to main menu");
            GameLoadRequest.RequestLoadWithLoading(currentSlot, mainMenuScene);
        }
    }

    void OnSceneLoadedDisableGameplayMusic(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != mainMenuScene) return;
        try
        {
            var islandMusic = GameObject.FindObjectOfType<IslandMusicController>(true);
            if (islandMusic != null) islandMusic.enabled = false;
        }
        catch { }
        try
        {
            var timeMusic = GameObject.FindObjectOfType<TimeBasedMusicController>(true);
            if (timeMusic != null) timeMusic.enabled = false;
        }
        catch { }
        try
        {
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.StopEnvironmentAudio(false);
                SoundManager.Instance.StopTimeBasedMusic(false);
                SoundManager.Instance.StopBackgroundMusic(false);
            }
        }
        catch { }
        SceneManager.sceneLoaded -= OnSceneLoadedDisableGameplayMusic;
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

        overlayRoot = new GameObject("AchievementVideoOverlay");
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
            txt.text = skipButtonText;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.fontSize = 28;
            // Use LegacyRuntime.ttf for built-in font on newer Unity versions
            try { txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch { txt.font = Font.CreateDynamicFontFromOSFont("Arial", 28); }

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
    
    public void SkipVideo()
    {
        if (isPlaying)
        {
            EndCinematic();
        }
    }
    
    // Debug method to manually trigger the achievement video
    [ContextMenu("Test Achievement Video")]
    public void TestAchievementVideo()
    {
        if (!isPlaying)
        {
            Debug.Log("[AchievementVideoPlayer] Manually triggering achievement video for testing...");
            PlayPollutionAchievementVideo();
        }
    }
    
    void OnDestroy()
    {
        if (rt != null)
        {
            rt.Release();
            DestroyImmediate(rt);
        }
    }
    
    /// <summary>
    /// Ensure the Achievement Video overlay is always rendered on top of everything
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
                
                Debug.Log("[AchievementVideoPlayer] Overlay brought to front with maximum sorting order");
            }
        }
    }
}
