using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class SoundEffectData
{
    public string effectName;
    public AudioClip audioClip;
    [Range(0f, 1f)] public float volumeMultiplier = 1f;
    [Range(0f, 2f)] public float pitchVariation = 0f;
    [TextArea(2, 4)]
    public string description;
}

[System.Serializable]
public class DialogueData
{
    public string dialogueID;
    public AudioClip audioClip;
    [Range(0f, 1f)] public float volumeMultiplier = 1f;
    [TextArea(2, 4)]
    public string dialogueText;
}

public class SoundEffectsManager : MonoBehaviour
{
    public static SoundEffectsManager Instance { get; private set; }

    [Header("Sound Effects")]
    public SoundEffectData[] soundEffects;

    [Header("Dialogue")]
    public DialogueData[] dialogueClips;

    // Public getters for data transfer
    public SoundEffectData[] GetSoundEffects() => soundEffects;
    public DialogueData[] GetDialogueClips() => dialogueClips;

    [Header("Audio Source Pool")]
    public int audioSourcePoolSize = 10;
    public bool expandPoolDynamically = true;

    [Header("Debug")]
    public bool enableDebugLogs = true;

    private Queue<AudioSource> audioSourcePool;
    private List<AudioSource> activeAudioSources;
    private Dictionary<string, SoundEffectData> soundEffectLookup;
    private Dictionary<string, DialogueData> dialogueLookup;

    void Awake()
    {
        // Singleton pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeAudioSourcePool();
        BuildLookupTables();
    }

    void Start()
    {
        // Ensure audio sources are properly initialized after scene load
        if (audioSourcePool == null || audioSourcePool.Count == 0)
        {
            Debug.LogWarning("[SoundEffectsManager] Audio source pool not properly initialized, reinitializing...");
            InitializeAudioSourcePool();
        }
        
        // Rebuild lookup tables if they're empty (happens when transitioning between scenes)
        if (soundEffectLookup == null || soundEffectLookup.Count == 0)
        {
            Debug.LogWarning("[SoundEffectsManager] Lookup tables are empty, rebuilding...");
            BuildLookupTables();
        }
        
        // Preload audio clips to ensure they're available in builds
        PreloadAudioClips();
    }

    void InitializeAudioSourcePool()
    {
        audioSourcePool = new Queue<AudioSource>();
        activeAudioSources = new List<AudioSource>();

        // Create audio source pool
        for (int i = 0; i < audioSourcePoolSize; i++)
        {
            CreateNewAudioSource();
        }

        if (enableDebugLogs)
            Debug.Log($"[SoundEffectsManager] Initialized with {audioSourcePoolSize} audio sources");
    }

    private AudioSource CreateNewAudioSource()
    {
        GameObject audioSourceObject = new GameObject($"AudioSource_{audioSourcePool.Count}");
        audioSourceObject.transform.SetParent(transform);
        
        AudioSource audioSource = audioSourceObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        
        // Assign to SFX mixer group if available
        if (SoundManager.Instance != null && SoundManager.Instance.sfxGroup != null)
        {
            audioSource.outputAudioMixerGroup = SoundManager.Instance.sfxGroup;
        }

        audioSourcePool.Enqueue(audioSource);
        return audioSource;
    }

    private void BuildLookupTables()
    {
        soundEffectLookup = new Dictionary<string, SoundEffectData>();
        dialogueLookup = new Dictionary<string, DialogueData>();

        // Build sound effects lookup
        if (soundEffects != null)
        {
            foreach (var effect in soundEffects)
            {
                if (effect != null && !string.IsNullOrEmpty(effect.effectName))
                {
                    soundEffectLookup[effect.effectName] = effect;
                }
            }
        }

        // Build dialogue lookup
        if (dialogueClips != null)
        {
            foreach (var dialogue in dialogueClips)
            {
                if (dialogue != null && !string.IsNullOrEmpty(dialogue.dialogueID))
                {
                    dialogueLookup[dialogue.dialogueID] = dialogue;
                }
            }
        }

        if (enableDebugLogs)
        {
            Debug.Log($"[SoundEffectsManager] Built lookup tables: {soundEffectLookup.Count} sound effects, {dialogueLookup.Count} dialogue clips");
        }
    }

    /// <summary>
    /// Set the sound effects data from another SoundEffectsManager instance
    /// This is used when transitioning between scenes to preserve the data
    /// </summary>
    public void SetSoundEffectsData(SoundEffectData[] effects, DialogueData[] dialogues)
    {
        soundEffects = effects;
        dialogueClips = dialogues;
        BuildLookupTables();
        PreloadAudioClips();
        
        if (enableDebugLogs)
        {
            Debug.Log($"[SoundEffectsManager] Set sound effects data: {effects?.Length ?? 0} effects, {dialogues?.Length ?? 0} dialogues");
        }
    }

    #region Audio Clip Preloading

    private void PreloadAudioClips()
    {
        if (soundEffects != null)
        {
            foreach (var effect in soundEffects)
            {
                if (effect != null && effect.audioClip != null)
                {
                    // Force load the audio clip
                    effect.audioClip.LoadAudioData();
                    
                    if (enableDebugLogs)
                        Debug.Log($"[SoundEffectsManager] Preloaded audio clip: {effect.effectName}");
                }
            }
        }

        if (dialogueClips != null)
        {
            foreach (var dialogue in dialogueClips)
            {
                if (dialogue != null && dialogue.audioClip != null)
                {
                    // Force load the audio clip
                    dialogue.audioClip.LoadAudioData();
                    
                    if (enableDebugLogs)
                        Debug.Log($"[SoundEffectsManager] Preloaded dialogue clip: {dialogue.dialogueID}");
                }
            }
        }
    }

    #endregion

    #region Sound Effects Methods

    public void PlaySoundEffect(string effectName, float volumeMultiplier = 1f)
    {
        if (string.IsNullOrEmpty(effectName))
        {
            Debug.LogWarning("[SoundEffectsManager] Effect name is null or empty");
            return;
        }

        // If lookup table is empty, try to rebuild it
        if (soundEffectLookup == null || soundEffectLookup.Count == 0)
        {
            Debug.LogWarning("[SoundEffectsManager] Lookup table is empty, attempting to rebuild...");
            BuildLookupTables();
        }

        if (!soundEffectLookup.ContainsKey(effectName))
        {
            Debug.LogWarning($"[SoundEffectsManager] Sound effect '{effectName}' not found in lookup table. Available effects: {string.Join(", ", soundEffectLookup.Keys)}");
            return;
        }

        SoundEffectData effectData = soundEffectLookup[effectName];
        PlaySoundEffect(effectData, volumeMultiplier);
    }

    public void PlaySoundEffect(SoundEffectData effectData, float volumeMultiplier = 1f)
    {
        if (effectData == null || effectData.audioClip == null)
        {
            Debug.LogWarning("[SoundEffectsManager] Effect data or audio clip is null");
            return;
        }

        // Additional validation for build compatibility
        if (effectData.audioClip.loadState != AudioDataLoadState.Loaded)
        {
            Debug.LogWarning($"[SoundEffectsManager] Audio clip '{effectData.effectName}' is not loaded. Load state: {effectData.audioClip.loadState}. Attempting to load...");
            effectData.audioClip.LoadAudioData();
            
            // Check again after loading
            if (effectData.audioClip.loadState != AudioDataLoadState.Loaded)
            {
                Debug.LogError($"[SoundEffectsManager] Failed to load audio clip '{effectData.effectName}'. Load state: {effectData.audioClip.loadState}");
                return;
            }
        }

        AudioSource audioSource = GetAvailableAudioSource();
        if (audioSource == null)
        {
            Debug.LogWarning("[SoundEffectsManager] No available audio sources in pool");
            return;
        }

        // Configure audio source
        audioSource.clip = effectData.audioClip;
        audioSource.volume = effectData.volumeMultiplier * volumeMultiplier;
        
        // Apply master volume from SoundManager
        if (SoundManager.Instance != null)
        {
            audioSource.volume *= SoundManager.Instance.GetSFXVolume() * SoundManager.Instance.GetMasterVolume();
        }
        
        // Apply pitch variation if specified
        if (effectData.pitchVariation > 0f)
        {
            audioSource.pitch = 1f + Random.Range(-effectData.pitchVariation, effectData.pitchVariation);
        }
        else
        {
            audioSource.pitch = 1f;
        }

        // Play the sound
        audioSource.Play();

        if (enableDebugLogs)
            Debug.Log($"[SoundEffectsManager] Playing sound effect: {effectData.effectName}");

        // Return to pool when finished
        StartCoroutine(ReturnAudioSourceToPool(audioSource, effectData.audioClip.length));
    }

    public void PlaySoundEffectAtPosition(string effectName, Vector3 position, float volumeMultiplier = 1f)
    {
        if (string.IsNullOrEmpty(effectName))
        {
            Debug.LogWarning("[SoundEffectsManager] Effect name is null or empty");
            return;
        }

        if (!soundEffectLookup.ContainsKey(effectName))
        {
            Debug.LogWarning($"[SoundEffectsManager] Sound effect '{effectName}' not found in lookup table");
            return;
        }

        SoundEffectData effectData = soundEffectLookup[effectName];
        PlaySoundEffectAtPosition(effectData, position, volumeMultiplier);
    }

    public void PlaySoundEffectAtPosition(SoundEffectData effectData, Vector3 position, float volumeMultiplier = 1f)
    {
        if (effectData == null || effectData.audioClip == null)
        {
            Debug.LogWarning("[SoundEffectsManager] Effect data or audio clip is null");
            return;
        }

        float finalVolume = effectData.volumeMultiplier * volumeMultiplier;
        
        // Apply master volume from SoundManager
        if (SoundManager.Instance != null)
        {
            finalVolume *= SoundManager.Instance.GetSFXVolume() * SoundManager.Instance.GetMasterVolume();
        }

        AudioSource.PlayClipAtPoint(effectData.audioClip, position, finalVolume);

        if (enableDebugLogs)
            Debug.Log($"[SoundEffectsManager] Playing sound effect at position: {effectData.effectName} at {position}");
    }

    #endregion

    #region Dialogue Methods

    public void PlayDialogue(string dialogueID)
    {
        if (string.IsNullOrEmpty(dialogueID))
        {
            Debug.LogWarning("[SoundEffectsManager] Dialogue ID is null or empty");
            return;
        }

        if (!dialogueLookup.ContainsKey(dialogueID))
        {
            Debug.LogWarning($"[SoundEffectsManager] Dialogue '{dialogueID}' not found in lookup table");
            return;
        }

        DialogueData dialogueData = dialogueLookup[dialogueID];
        PlayDialogue(dialogueData);
    }

    public void PlayDialogue(DialogueData dialogueData)
    {
        if (dialogueData == null || dialogueData.audioClip == null)
        {
            Debug.LogWarning("[SoundEffectsManager] Dialogue data or audio clip is null");
            return;
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayDialogue(dialogueData.audioClip);
        }

        if (enableDebugLogs)
            Debug.Log($"[SoundEffectsManager] Playing dialogue: {dialogueData.dialogueID}");
    }

    public void StopDialogue()
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.StopDialogue();
        }

        if (enableDebugLogs)
            Debug.Log("[SoundEffectsManager] Stopped dialogue");
    }

    public bool IsDialoguePlaying()
    {
        return SoundManager.Instance != null && SoundManager.Instance.IsDialoguePlaying();
    }

    #endregion

    #region Audio Source Pool Management

    private AudioSource GetAvailableAudioSource()
    {
        // Try to get from pool
        if (audioSourcePool.Count > 0)
        {
            AudioSource audioSource = audioSourcePool.Dequeue();
            activeAudioSources.Add(audioSource);
            return audioSource;
        }

        // Pool is empty, create new one if allowed
        if (expandPoolDynamically)
        {
            AudioSource newAudioSource = CreateNewAudioSource();
            audioSourcePool.Dequeue(); // Remove from pool since we're using it
            activeAudioSources.Add(newAudioSource);
            return newAudioSource;
        }

        return null;
    }

    private System.Collections.IEnumerator ReturnAudioSourceToPool(AudioSource audioSource, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.clip = null;
            audioSource.pitch = 1f;
            audioSource.volume = 1f;

            activeAudioSources.Remove(audioSource);
            audioSourcePool.Enqueue(audioSource);
        }
    }

    #endregion

    #region Utility Methods

    /// <summary>
    /// Manually rebuild lookup tables - useful when transitioning between scenes
    /// </summary>
    public void RebuildLookupTables()
    {
        Debug.Log("[SoundEffectsManager] Manually rebuilding lookup tables...");
        BuildLookupTables();
        PreloadAudioClips();
    }

    /// <summary>
    /// Debug method to check the current state of the SoundEffectsManager
    /// </summary>
    [ContextMenu("Debug Sound Effects State")]
    public void DebugSoundEffectsState()
    {
        Debug.Log($"[SoundEffectsManager] Debug State:");
        Debug.Log($"  - Sound Effects Array: {(soundEffects != null ? soundEffects.Length : 0)} items");
        Debug.Log($"  - Lookup Table: {(soundEffectLookup != null ? soundEffectLookup.Count : 0)} items");
        Debug.Log($"  - Audio Source Pool: {(audioSourcePool != null ? audioSourcePool.Count : 0)} available");
        
        if (soundEffects != null)
        {
            for (int i = 0; i < soundEffects.Length; i++)
            {
                var effect = soundEffects[i];
                if (effect != null)
                {
                    Debug.Log($"  - Effect {i}: '{effect.effectName}' - Clip: {(effect.audioClip != null ? effect.audioClip.name : "NULL")}");
                }
                else
                {
                    Debug.Log($"  - Effect {i}: NULL");
                }
            }
        }
        
        if (soundEffectLookup != null)
        {
            Debug.Log($"  - Available in lookup: {string.Join(", ", soundEffectLookup.Keys)}");
        }
    }

    public SoundEffectData GetSoundEffectData(string effectName)
    {
        return soundEffectLookup.ContainsKey(effectName) ? soundEffectLookup[effectName] : null;
    }

    public DialogueData GetDialogueData(string dialogueID)
    {
        return dialogueLookup.ContainsKey(dialogueID) ? dialogueLookup[dialogueID] : null;
    }

    public string[] GetAvailableSoundEffectNames()
    {
        return new List<string>(soundEffectLookup.Keys).ToArray();
    }

    public string[] GetAvailableDialogueIDs()
    {
        return new List<string>(dialogueLookup.Keys).ToArray();
    }

    public int GetActiveAudioSourceCount()
    {
        return activeAudioSources.Count;
    }

    public int GetAvailableAudioSourceCount()
    {
        return audioSourcePool.Count;
    }

    #endregion

    #region Validation

    [ContextMenu("Validate Sound Effects Setup")]
    public void ValidateSetup()
    {
        Debug.Log("[SoundEffectsManager] Validating setup...");

        int validSoundEffects = 0;
        int validDialogueClips = 0;

        // Validate sound effects
        if (soundEffects != null)
        {
            for (int i = 0; i < soundEffects.Length; i++)
            {
                var effect = soundEffects[i];
                if (effect == null)
                {
                    Debug.LogWarning($"[SoundEffectsManager] Sound effect {i} is null");
                    continue;
                }

                if (string.IsNullOrEmpty(effect.effectName))
                {
                    Debug.LogWarning($"[SoundEffectsManager] Sound effect {i} has no name");
                    continue;
                }

                if (effect.audioClip == null)
                {
                    Debug.LogWarning($"[SoundEffectsManager] Sound effect '{effect.effectName}' has no audio clip");
                    continue;
                }

                validSoundEffects++;
                Debug.Log($"[SoundEffectsManager] ✓ Sound effect: {effect.effectName}");
            }
        }

        // Validate dialogue clips
        if (dialogueClips != null)
        {
            for (int i = 0; i < dialogueClips.Length; i++)
            {
                var dialogue = dialogueClips[i];
                if (dialogue == null)
                {
                    Debug.LogWarning($"[SoundEffectsManager] Dialogue {i} is null");
                    continue;
                }

                if (string.IsNullOrEmpty(dialogue.dialogueID))
                {
                    Debug.LogWarning($"[SoundEffectsManager] Dialogue {i} has no ID");
                    continue;
                }

                if (dialogue.audioClip == null)
                {
                    Debug.LogWarning($"[SoundEffectsManager] Dialogue '{dialogue.dialogueID}' has no audio clip");
                    continue;
                }

                validDialogueClips++;
                Debug.Log($"[SoundEffectsManager] ✓ Dialogue: {dialogue.dialogueID}");
            }
        }

        Debug.Log($"[SoundEffectsManager] Validation complete: {validSoundEffects} sound effects, {validDialogueClips} dialogue clips");
    }

    #endregion
}
