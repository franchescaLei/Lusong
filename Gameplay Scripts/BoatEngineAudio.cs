using UnityEngine;

/// <summary>
/// Plays boat idle and engine loops and crossfades them based on current speed.
/// Attach this to the player boat. Assign idle/engine clips in the Inspector.
/// </summary>
public class BoatEngineAudio : MonoBehaviour
{
    [Header("Audio Clips")]
    public AudioClip idleLoop;
    public AudioClip engineLoop;

    [Header("Mixer Routing (optional)")]
    public UnityEngine.Audio.AudioMixerGroup sfxGroup;

    [Header("Behavior")]
    [Tooltip("Speed (m/s) where idle fully fades out and engine is full.")]
    public float fullEngineSpeed = 5f;
    [Tooltip("Engine pitch at zero speed (idle pitch).")]
    public float minPitch = 0.9f;
    [Tooltip("Engine pitch at fullEngineSpeed.")]
    public float maxPitch = 1.4f;
    [Tooltip("How fast volume/pitch respond.")]
    public float smoothing = 6f;

    [Header("Docking Integration")]
    public bool muteWhileDockView = true;

    [Header("Collision SFX")]
    public AudioClip bumpClip;
    public LayerMask hazardLayers = ~0; // which layers count as hazards (advanced)
    [Tooltip("If true, play when colliding with objects tagged as this value.")]
    public bool playOnHazardTag = true;
    public string hazardTag = "Hazard";
    public float bumpMinSpeed = 1.5f;   // impact speed that starts a bump
    public float bumpMaxSpeed = 8f;     // impact speed for max volume
    public float bumpVolumeAtMin = 0.2f;
    public float bumpVolumeAtMax = 1.0f;
    public float bumpPitchJitter = 0.1f;
    public float bumpCooldown = 0.25f;

    AudioSource idleSource;
    AudioSource engineSource;
    BoatControllerSimple boat;

    // Position-based speed estimation (no engine/Rigidbody dependency)
    Vector3 _lastPosition;
    bool _hasLast;
    float _smoothedSpeed;

    float targetIdleVol = 0f;
    float targetEngVol = 0f;
    float currentIdleVol = 0f;
    float currentEngVol = 0f;
    float _lastBumpTime = -999f;

    void Awake()
    {
        boat = GetComponent<BoatControllerSimple>();

        idleSource = gameObject.AddComponent<AudioSource>();
        idleSource.loop = true;
        idleSource.playOnAwake = false;
        idleSource.spatialBlend = 0f;
        if (sfxGroup) idleSource.outputAudioMixerGroup = sfxGroup;

        engineSource = gameObject.AddComponent<AudioSource>();
        engineSource.loop = true;
        engineSource.playOnAwake = false;
        engineSource.spatialBlend = 0f;
        if (sfxGroup) engineSource.outputAudioMixerGroup = sfxGroup;
    }

    void Start()
    {
        if (idleLoop) { idleSource.clip = idleLoop; idleSource.Play(); }
        if (engineLoop) { engineSource.clip = engineLoop; engineSource.Play(); }
        currentIdleVol = idleSource.volume;
        currentEngVol = engineSource.volume;
    }

    void Update()
    {
        if (idleSource == null || engineSource == null) return;

        // Dock UI active? Mute cleanly
        if (muteWhileDockView && GameManager.Instance != null && GameManager.Instance.IsInDockView)
        {
            targetIdleVol = 0f;
            targetEngVol = 0f;
            ApplyVolumes();
            return;
        }

        float speed = GetSpeedFromPosition();
        float t = Mathf.InverseLerp(0f, Mathf.Max(0.01f, fullEngineSpeed), speed);

        // Idle loud when stopped, fades as speed rises
        targetIdleVol = Mathf.Lerp(0.6f, 0.0f, t);
        // Engine grows with speed
        targetEngVol = Mathf.Lerp(0.15f, 0.9f, t);

        // Pitch follows speed
        float targetPitch = Mathf.Lerp(minPitch, maxPitch, t);
        engineSource.pitch = Mathf.Lerp(engineSource.pitch == 0f ? minPitch : engineSource.pitch, targetPitch, Time.deltaTime * smoothing);

        ApplyVolumes();
    }

    float GetSpeedFromPosition()
    {
        if (!_hasLast)
        {
            _lastPosition = transform.position;
            _hasLast = true;
            _smoothedSpeed = 0f;
            return 0f;
        }

        float dt = Time.deltaTime > 0f ? Time.deltaTime : 0.0167f;
        float dist = Vector3.Distance(transform.position, _lastPosition);
        float rawSpeed = dist / dt; // meters per second
        _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, rawSpeed, dt * smoothing);
        _lastPosition = transform.position;
        return _smoothedSpeed;
    }

    void OnCollisionEnter(Collision collision)
    {
        // Simple path: specific hazard tag
        if (playOnHazardTag && collision.collider.CompareTag(hazardTag))
        {
            PlaySimpleBump(collision.GetContact(0).point);
            return;
        }
        TryPlayBump(collision.gameObject.layer, collision.relativeVelocity.magnitude, collision.GetContact(0).point);
    }

    void OnTriggerEnter(Collider other)
    {
        if (playOnHazardTag && other.CompareTag(hazardTag))
        {
            PlaySimpleBump(transform.position);
            return;
        }
        // Some hazards may be triggers; estimate impact using current smoothed speed
        TryPlayBump(other.gameObject.layer, _smoothedSpeed, transform.position);
    }

    void TryPlayBump(int layer, float impactSpeed, Vector3 point)
    {
        if (!bumpClip) return;
        if ((hazardLayers.value & (1 << layer)) == 0) return;
        if (Time.time < _lastBumpTime + bumpCooldown) return;
        if (impactSpeed < bumpMinSpeed) return;

        float t = Mathf.InverseLerp(bumpMinSpeed, bumpMaxSpeed, impactSpeed);
        float vol = Mathf.Lerp(bumpVolumeAtMin, bumpVolumeAtMax, t) * EffectiveSFXVolume();
        float pitch = 1f + Random.Range(-bumpPitchJitter, bumpPitchJitter);

        var go = new GameObject("BoatBumpSFX");
        go.transform.position = point;
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = 0f;
        src.clip = bumpClip;
        src.volume = vol;
        src.pitch = pitch;
        if (sfxGroup) src.outputAudioMixerGroup = sfxGroup;
        src.Play();
        Object.Destroy(go, bumpClip.length + 0.1f);
        _lastBumpTime = Time.time;
    }

    void PlaySimpleBump(Vector3 point)
    {
        if (!bumpClip) return;
        if (Time.time < _lastBumpTime + bumpCooldown) return;
        float vol = bumpVolumeAtMax * EffectiveSFXVolume();
        float pitch = 1f + Random.Range(-bumpPitchJitter, bumpPitchJitter);

        var go = new GameObject("BoatBumpSFX");
        go.transform.position = point;
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = 0f;
        src.clip = bumpClip;
        src.volume = vol;
        src.pitch = pitch;
        if (sfxGroup) src.outputAudioMixerGroup = sfxGroup;
        src.Play();
        Object.Destroy(go, bumpClip.length + 0.1f);
        _lastBumpTime = Time.time;
    }

    void ApplyVolumes()
    {
        currentIdleVol = Mathf.Lerp(currentIdleVol, targetIdleVol * EffectiveSFXVolume(), Time.deltaTime * smoothing);
        currentEngVol = Mathf.Lerp(currentEngVol, targetEngVol * EffectiveSFXVolume(), Time.deltaTime * smoothing);
        idleSource.volume = currentIdleVol;
        engineSource.volume = currentEngVol;
    }

    float EffectiveSFXVolume()
    {
        return (SoundManager.Instance != null) ? SoundManager.Instance.GetSFXVolume() * SoundManager.Instance.GetMasterVolume() : 1f;
    }
}


