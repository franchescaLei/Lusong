using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class VolumeSettingsUI : MonoBehaviour
{
    [Header("Volume Sliders")]
    public Slider masterVolumeSlider;
    public Slider backgroundMusicVolumeSlider;
    public Slider sfxVolumeSlider;
    public Slider environmentVolumeSlider;
    public Slider dialogueVolumeSlider;

    [Header("Volume Labels")]
    public TextMeshProUGUI masterVolumeLabel;
    public TextMeshProUGUI backgroundMusicVolumeLabel;
    public TextMeshProUGUI sfxVolumeLabel;
    public TextMeshProUGUI environmentVolumeLabel;
    public TextMeshProUGUI dialogueVolumeLabel;

    [Header("Volume Display Format")]
    public string volumeFormat = "0%";
    public bool showAsPercentage = true;

    [Header("Settings")]
    public bool updateInRealTime = true;
    public bool saveOnChange = true;

    private bool isInitialized = false;

    void Start()
    {
        InitializeUI();
    }

    void OnEnable()
    {
        if (isInitialized)
        {
            RefreshUI();
        }
    }

    private void InitializeUI()
    {
        // Subscribe to slider events
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
        }

        if (backgroundMusicVolumeSlider != null)
        {
            backgroundMusicVolumeSlider.onValueChanged.AddListener(OnBackgroundMusicVolumeChanged);
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.onValueChanged.AddListener(OnSFXVolumeChanged);
        }

        if (environmentVolumeSlider != null)
        {
            environmentVolumeSlider.onValueChanged.AddListener(OnEnvironmentVolumeChanged);
        }

        if (dialogueVolumeSlider != null)
        {
            dialogueVolumeSlider.onValueChanged.AddListener(OnDialogueVolumeChanged);
        }

        // Subscribe to SoundManager events for external updates
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.OnMasterVolumeChanged += OnMasterVolumeChangedExternal;
            SoundManager.Instance.OnBackgroundMusicVolumeChanged += OnBackgroundMusicVolumeChangedExternal;
            SoundManager.Instance.OnSFXVolumeChanged += OnSFXVolumeChangedExternal;
            SoundManager.Instance.OnEnvironmentVolumeChanged += OnEnvironmentVolumeChangedExternal;
            SoundManager.Instance.OnDialogueVolumeChanged += OnDialogueVolumeChangedExternal;
        }

        // Load current values
        RefreshUI();
        isInitialized = true;
    }

    void OnDestroy()
    {
        // Unsubscribe from events
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.OnMasterVolumeChanged -= OnMasterVolumeChangedExternal;
            SoundManager.Instance.OnBackgroundMusicVolumeChanged -= OnBackgroundMusicVolumeChangedExternal;
            SoundManager.Instance.OnSFXVolumeChanged -= OnSFXVolumeChangedExternal;
            SoundManager.Instance.OnEnvironmentVolumeChanged -= OnEnvironmentVolumeChangedExternal;
            SoundManager.Instance.OnDialogueVolumeChanged -= OnDialogueVolumeChangedExternal;
        }
    }

    private void RefreshUI()
    {
        if (SoundManager.Instance == null) return;

        // Update sliders
        if (masterVolumeSlider != null)
            masterVolumeSlider.value = SoundManager.Instance.GetMasterVolume();

        if (backgroundMusicVolumeSlider != null)
            backgroundMusicVolumeSlider.value = SoundManager.Instance.GetBackgroundMusicVolume();

        if (sfxVolumeSlider != null)
            sfxVolumeSlider.value = SoundManager.Instance.GetSFXVolume();

        if (environmentVolumeSlider != null)
            environmentVolumeSlider.value = SoundManager.Instance.GetEnvironmentVolume();

        if (dialogueVolumeSlider != null)
            dialogueVolumeSlider.value = SoundManager.Instance.GetDialogueVolume();

        // Update labels
        UpdateAllLabels();
    }

    private void UpdateAllLabels()
    {
        UpdateVolumeLabel(masterVolumeLabel, SoundManager.Instance?.GetMasterVolume() ?? 0f);
        UpdateVolumeLabel(backgroundMusicVolumeLabel, SoundManager.Instance?.GetBackgroundMusicVolume() ?? 0f);
        UpdateVolumeLabel(sfxVolumeLabel, SoundManager.Instance?.GetSFXVolume() ?? 0f);
        UpdateVolumeLabel(environmentVolumeLabel, SoundManager.Instance?.GetEnvironmentVolume() ?? 0f);
        UpdateVolumeLabel(dialogueVolumeLabel, SoundManager.Instance?.GetDialogueVolume() ?? 0f);
    }

    private void UpdateVolumeLabel(TextMeshProUGUI label, float volume)
    {
        if (label == null) return;

        if (showAsPercentage)
        {
            label.text = (volume * 100f).ToString(volumeFormat) + "%";
        }
        else
        {
            label.text = volume.ToString(volumeFormat);
        }
    }

    #region Slider Event Handlers

    private void OnMasterVolumeChanged(float value)
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetMasterVolume(value);
        }

        if (updateInRealTime)
        {
            UpdateVolumeLabel(masterVolumeLabel, value);
        }
    }

    private void OnBackgroundMusicVolumeChanged(float value)
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetBackgroundMusicVolume(value);
        }

        if (updateInRealTime)
        {
            UpdateVolumeLabel(backgroundMusicVolumeLabel, value);
        }
    }

    private void OnSFXVolumeChanged(float value)
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetSFXVolume(value);
        }

        if (updateInRealTime)
        {
            UpdateVolumeLabel(sfxVolumeLabel, value);
        }
    }

    private void OnEnvironmentVolumeChanged(float value)
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetEnvironmentVolume(value);
        }

        if (updateInRealTime)
        {
            UpdateVolumeLabel(environmentVolumeLabel, value);
        }
    }

    private void OnDialogueVolumeChanged(float value)
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetDialogueVolume(value);
        }

        if (updateInRealTime)
        {
            UpdateVolumeLabel(dialogueVolumeLabel, value);
        }
    }

    #endregion

    #region External Event Handlers (from SoundManager)

    private void OnMasterVolumeChangedExternal(float volume)
    {
        if (masterVolumeSlider != null && !updateInRealTime)
        {
            masterVolumeSlider.value = volume;
        }
        UpdateVolumeLabel(masterVolumeLabel, volume);
    }

    private void OnBackgroundMusicVolumeChangedExternal(float volume)
    {
        if (backgroundMusicVolumeSlider != null && !updateInRealTime)
        {
            backgroundMusicVolumeSlider.value = volume;
        }
        UpdateVolumeLabel(backgroundMusicVolumeLabel, volume);
    }

    private void OnSFXVolumeChangedExternal(float volume)
    {
        if (sfxVolumeSlider != null && !updateInRealTime)
        {
            sfxVolumeSlider.value = volume;
        }
        UpdateVolumeLabel(sfxVolumeLabel, volume);
    }

    private void OnEnvironmentVolumeChangedExternal(float volume)
    {
        if (environmentVolumeSlider != null && !updateInRealTime)
        {
            environmentVolumeSlider.value = volume;
        }
        UpdateVolumeLabel(environmentVolumeLabel, volume);
    }

    private void OnDialogueVolumeChangedExternal(float volume)
    {
        if (dialogueVolumeSlider != null && !updateInRealTime)
        {
            dialogueVolumeSlider.value = volume;
        }
        UpdateVolumeLabel(dialogueVolumeLabel, volume);
    }

    #endregion

    #region Public Methods

    public void ResetToDefaults()
    {
        if (SoundManager.Instance == null) return;

        SoundManager.Instance.SetMasterVolume(1f);
        SoundManager.Instance.SetBackgroundMusicVolume(0.8f);
        SoundManager.Instance.SetSFXVolume(1f);
        SoundManager.Instance.SetEnvironmentVolume(0.7f);
        SoundManager.Instance.SetDialogueVolume(1f);

        RefreshUI();
    }

    public void MuteAll()
    {
        if (SoundManager.Instance == null) return;

        SoundManager.Instance.SetMasterVolume(0f);
        RefreshUI();
    }

    public void UnmuteAll()
    {
        if (SoundManager.Instance == null) return;

        SoundManager.Instance.SetMasterVolume(1f);
        RefreshUI();
    }

    public void SetVolumeFormat(string format)
    {
        volumeFormat = format;
        UpdateAllLabels();
    }

    public void SetShowAsPercentage(bool showPercentage)
    {
        showAsPercentage = showPercentage;
        UpdateAllLabels();
    }

    #endregion

    #region Validation

    [ContextMenu("Validate Volume Settings UI")]
    public void ValidateSetup()
    {
        Debug.Log("[VolumeSettingsUI] Validating setup...");

        int validSliders = 0;
        int validLabels = 0;

        // Check sliders
        if (masterVolumeSlider != null) validSliders++;
        if (backgroundMusicVolumeSlider != null) validSliders++;
        if (sfxVolumeSlider != null) validSliders++;
        if (environmentVolumeSlider != null) validSliders++;
        if (dialogueVolumeSlider != null) validSliders++;

        // Check labels
        if (masterVolumeLabel != null) validLabels++;
        if (backgroundMusicVolumeLabel != null) validLabels++;
        if (sfxVolumeLabel != null) validLabels++;
        if (environmentVolumeLabel != null) validLabels++;
        if (dialogueVolumeLabel != null) validLabels++;

        Debug.Log($"[VolumeSettingsUI] Validation complete: {validSliders}/5 sliders, {validLabels}/5 labels");

        if (SoundManager.Instance == null)
        {
            Debug.LogWarning("[VolumeSettingsUI] SoundManager instance not found!");
        }
        else
        {
            Debug.Log("[VolumeSettingsUI] ✓ SoundManager instance found");
        }
    }

    #endregion
}
