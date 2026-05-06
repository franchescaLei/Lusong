using UnityEngine;
using System.Collections;

public class FogController : MonoBehaviour
{
    [Header("Time of Day Settings")]
    [Tooltip("Time ranges for night (will sync with GameManager if available)")]
    public float nightStart = 0.75f; // 18:00 (6PM) in GameManager's 0-1 format
    public float dayStart = 0.25f;   // 6:00 (6AM) in GameManager's 0-1 format
    
    [Header("Fog Settings")]
    [Tooltip("If true, fog only shows at night or when pollution is high. If false, fog is always visible.")]
    public bool fogEnabledAtNight = true;
    public Color dayFogColor = new Color(0.7f, 0.8f, 0.9f, 1f);
    public Color nightFogColor = new Color(0.05f, 0.07f, 0.1f, 1f);
    [Tooltip("Day fog density - increase if fog is not visible during day")]
    public float dayFogDensity = 0.0015f;
    public float nightFogDensity = 0.015f;
    public float transitionSpeed = 0.5f; // how fast fog fades in/out

    [Header("Pollution Settings")]
    [Tooltip("How much pollution affects fog darkness (0 = no effect, 1 = full effect)")]
    [Range(0f, 1f)]
    public float pollutionDarknessFactor = 0.5f;
    
    [Tooltip("How much pollution affects fog density (0 = no effect, 1 = full effect)")]
    [Range(0f, 1f)]
    public float pollutionDensityFactor = 0.5f;
    
    [Tooltip("Maximum additional fog density from pollution (added on top of base density)")]
    public float maxPollutionDensityBoost = 0.02f;
    
    [Tooltip("Color shift towards darker when pollution is high")]
    public Color pollutionDarkColor = new Color(0.02f, 0.03f, 0.05f, 1f);

    private GameManager gameManager;
    private float lastTimeOfDay = -1f;
    private float lastPollutionLevel = -1f;

    private void Awake()
    {
        // Enable fog and set initial values immediately for mobile compatibility
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        
        // Set initial fog values so it's visible immediately
        RenderSettings.fogColor = dayFogColor;
        RenderSettings.fogDensity = dayFogDensity;
    }

    private void Start()
    {
        // CRITICAL: Double-check fog is enabled after Start (mobile builds may reset it)
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = dayFogColor;
        RenderSettings.fogDensity = dayFogDensity;
        
        // Try to get GameManager instance
        gameManager = GameManager.Instance;
        
        if (gameManager != null)
        {
            Debug.Log("[FogController] Syncing with GameManager time and pollution systems");
            // Sync night/day settings with GameManager if they exist
            nightStart = gameManager.nightStart;
            dayStart = gameManager.nightEnd;
            
            // Initialize fog immediately with current values
            RefreshFog();
        }
        else
        {
            Debug.LogWarning("[FogController] GameManager.Instance not found. Fog will use default settings.");
            // Ensure fog is still visible with default values
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = dayFogColor;
            RenderSettings.fogDensity = dayFogDensity;
        }
        
        // Start coroutine to enforce fog after a frame delay (catches systems that disable it late)
        StartCoroutine(EnsureFogAfterFrame());
    }
    
    private IEnumerator EnsureFogAfterFrame()
    {
        // Wait one frame to catch any late-initialization systems
        yield return null;
        
        // Force fog enabled one more time after first frame
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        
        // Restore fog density if it was reset
        if (RenderSettings.fogDensity <= 0f)
        {
            RenderSettings.fogDensity = dayFogDensity;
        }
        
        // Refresh fog with GameManager values if available
        if (gameManager != null)
        {
            RefreshFog();
        }
    }

    private void OnEnable()
    {
        // Ensure fog is enabled (for mobile builds)
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        
        // Ensure fog has valid values (safety check)
        if (RenderSettings.fogDensity <= 0f)
        {
            RenderSettings.fogDensity = dayFogDensity;
        }
        if (RenderSettings.fogColor.a <= 0f)
        {
            RenderSettings.fogColor = dayFogColor;
        }
        
        // Reset cache when enabled (in case of scene reload or slot change)
        lastTimeOfDay = -1f;
        lastPollutionLevel = -1f;
        
        // Force refresh if GameManager is already available
        if (gameManager != null)
        {
            RefreshFog();
        }
    }

    private void Update()
    {
        if (gameManager != null)
        {
            UpdateFog();
        }
        else
        {
            // Fallback: try to find GameManager again (in case it wasn't initialized yet)
            gameManager = GameManager.Instance;
        }
    }
    
    private void LateUpdate()
    {
        // CRITICAL for mobile builds: Ensure fog mode stays set (some systems may reset it)
        // Only check/set if wrong to avoid stuttering
        if (!RenderSettings.fog || RenderSettings.fogMode != FogMode.Exponential)
        {
            // Only re-enable if it was actually disabled (don't interfere with UpdateFog logic)
            // But always ensure fog mode is correct
            RenderSettings.fogMode = FogMode.Exponential;
            
            // If fog is completely off but should be on, re-enable it
            if (!RenderSettings.fog && (gameManager == null || fogEnabledAtNight == false))
            {
                RenderSettings.fog = true;
            }
        }
    }
    
    // Mobile lifecycle events - ensure fog persists
    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            // Re-enable fog when app regains focus (mobile builds)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            if (RenderSettings.fogDensity <= 0f)
            {
                RenderSettings.fogDensity = dayFogDensity;
            }
        }
    }
    
    private void OnApplicationPause(bool pauseStatus)
    {
        if (!pauseStatus)
        {
            // Re-enable fog when app resumes (mobile builds)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            if (RenderSettings.fogDensity <= 0f)
            {
                RenderSettings.fogDensity = dayFogDensity;
            }
        }
    }

    void UpdateFog()
    {
        if (gameManager == null) return;
        
        float currentTimeOfDay = gameManager.timeOfDay;
        float currentPollutionLevel = gameManager.pollutionLevel;
        
        // Only update if time or pollution changed significantly (optimization)
        bool needsUpdate = Mathf.Abs(currentTimeOfDay - lastTimeOfDay) > 0.001f || 
                          Mathf.Abs(currentPollutionLevel - lastPollutionLevel) > 0.1f;
        
        if (!needsUpdate) return;
        
        lastTimeOfDay = currentTimeOfDay;
        lastPollutionLevel = currentPollutionLevel;

        // Determine if it's night time (timeOfDay is 0-1, where 0 = midnight)
        bool isNight = currentTimeOfDay >= nightStart || currentTimeOfDay < dayStart;

        // Base fog color and density from time of day
        Color baseColor = isNight ? nightFogColor : dayFogColor;
        float baseDensity = isNight ? nightFogDensity : dayFogDensity;

        // Apply pollution effect (0-100 range)
        float pollutionNormalized = Mathf.Clamp01(currentPollutionLevel / 100f);
        
        // Darken fog color based on pollution
        float pollutionBlend = pollutionNormalized * pollutionDarknessFactor;
        Color targetColor = Color.Lerp(baseColor, pollutionDarkColor, pollutionBlend);
        
        // Increase fog density based on pollution
        float pollutionDensityBoost = maxPollutionDensityBoost * pollutionNormalized * pollutionDensityFactor;
        float targetDensity = baseDensity + pollutionDensityBoost;

        // Smooth transition
        RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, targetColor, Time.deltaTime * transitionSpeed);
        RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, targetDensity, Time.deltaTime * transitionSpeed);
        
        // Always ensure fog mode is set
        RenderSettings.fogMode = FogMode.Exponential;

        // Optionally toggle fog completely off during the day (if pollution is low)
        if (fogEnabledAtNight)
        {
            bool shouldHaveFog = isNight || (pollutionNormalized > 0.3f); // Show fog at night OR if pollution > 30%
            RenderSettings.fog = shouldHaveFog;
        }
        else
        {
            // If fogEnabledAtNight is false, always enable fog
            RenderSettings.fog = true;
        }
    }
    
    /// <summary>
    /// Manual method to refresh fog (useful if pollution changes outside Update)
    /// </summary>
    public void RefreshFog()
    {
        lastTimeOfDay = -1f;
        lastPollutionLevel = -1f;
        UpdateFog();
    }
}

