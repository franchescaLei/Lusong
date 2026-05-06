using UnityEngine;
using UnityEngine.UI;
using System.Collections;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem; // Pointer/Mouse/Touchscreen
#endif

public class OilCollectionMinigameUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] GameObject boatInventoryPanel;  // drag OilCollection/Inventory here
    [SerializeField] BoatInventoryBridge bridge;     // drag the Bridge component from that object

    [SerializeField] RectTransform ring;                // circular image with green wedges
    [SerializeField] RectTransform arrow;               // rotating pointer
    [SerializeField] Button startButton;                // "Start Collecting"
    [SerializeField] Button reelButton;
    [SerializeField] Button keepButton;   // appears/enabled only during a round
    [SerializeField] Button setFreeButton;              // appears when oil is caught
    [SerializeField] RectTransform progressDot;         // moving dot on the left
    [SerializeField] RectTransform progressTrackTop;    // empty RectTransform at top
    [SerializeField] RectTransform progressTrackBottom; // empty RectTransform at bottom
    [SerializeField] Canvas rootCanvas;                 // the Canvas this UI is on
    [SerializeField] Image catchImage;                  // reusable Image in the panel (Sprite=None, Raycast OFF)
    [SerializeField] Sprite oilSprite;                  // shown when catch == oil (null)
    [Header("Catch Panels")]
    [SerializeField] GameObject oilPanelPrefab;

    GameObject activeCatchPanel;

    [Header("SFX")]
    [SerializeField] AudioClip startSfx;         // one-shot when StartRound begins
    [SerializeField] AudioClip reelHitSfx;       // play when reel hits green
    [SerializeField] AudioClip reelMissSfx;      // play when reel misses
    [SerializeField] AudioClip completeSfx;      // play when minigame finishes
    [SerializeField] AudioClip loopDuringRoundSfx; // loops while the round is running
    [SerializeField, Range(0f,1f)] float loopDuringRoundVolume = 0.6f;
    AudioSource _loopSfxSource;

    [Header("Arrow Spin")]
    [SerializeField] float arrowSpeedDegPerSecMin = 120f;
    [SerializeField] float arrowSpeedDegPerSecMax = 240f;

    [Header("Progress Tuning")]
    [SerializeField, Tooltip("Small constant rise per second while running.")]
    float passiveRisePerSec = 0.05f;
    [SerializeField] float greenHitBoost = 0.30f;
    [SerializeField] float badHitPenalty = 0.15f;
    [SerializeField] float passiveDecayPerSec = 0.02f;

    [Header("Ring Randomization")]
    [SerializeField] float ringRandomOffsetMin = 0f;     // degrees inclusive
    [SerializeField] float ringRandomOffsetMax = 360f;    // degrees exclusive

    [Header("Rules")]
    [SerializeField, Tooltip("If ON: a OIL result immediately depletes & disables the spot.")]
    bool oilEndsSpot = false;
    [HideInInspector] public OilSpot currentSpot;

    [Header("Catch Visuals")]
    [SerializeField, Tooltip("Final on-screen scale for the caught sprite (1 = native size).")]
    float catchSpriteScale = 0.65f;                       // smaller sprite
    [SerializeField, Tooltip("Seconds for the free/fade animation.")]
    float freeAnimSeconds = 0.18f;

    [System.Serializable]
    public struct HitArc     // define wedges once (for ring at 0°)
    {
        [Range(0, 360)] public float centerDeg; // 0° = 12 o'clock
        [Range(0, 180)] public float widthDeg;  // full wedge width
    }

    [Header("Green Zones (relative to ring at 0°)")]
    [SerializeField]
    HitArc[] greenArcs = new HitArc[]
    {
        // Example: 12, 3, 7, 9 o'clock — tweak to match your art once.
        new HitArc { centerDeg =   0f, widthDeg = 30f },
        new HitArc { centerDeg =  90f, widthDeg = 30f },
        new HitArc { centerDeg = 210f, widthDeg = 30f },
        new HitArc { centerDeg = 270f, widthDeg = 30f },
    };

    // runtime
    OilSpot boundSpot;
    bool running;
    float progress01;          // 0..1
    float arrowAngle;          // 0..360
    float ringOffset;          // 0..360
    float arrowSpeed;          // deg/s
    Camera uiCam;
    Vector2 lastPointerScreenPos;

    // last catch state
    FishData lastCaught;       // null = no catch
    bool hasCatch;             // true if we're holding oil

    void Awake()
    {
        if (reelButton) { reelButton.gameObject.SetActive(false); reelButton.interactable = false; }
        if (setFreeButton) { setFreeButton.gameObject.SetActive(false); setFreeButton.interactable = true; }
        if (catchImage)
        {
            catchImage.gameObject.SetActive(false);
            catchImage.raycastTarget = false; // avoid blocking buttons
        }

        uiCam = (rootCanvas && rootCanvas.renderMode == RenderMode.ScreenSpaceCamera) ? rootCanvas.worldCamera : null;

        UpdateProgressVisual();
        ApplyTransforms();
        // keep buttons clickable
        if (startButton && startButton.targetGraphic) startButton.targetGraphic.raycastTarget = true;
        if (reelButton && reelButton.targetGraphic) reelButton.targetGraphic.raycastTarget = true;
        if (keepButton && keepButton.targetGraphic) keepButton.targetGraphic.raycastTarget = true;
        if (setFreeButton && setFreeButton.targetGraphic) setFreeButton.targetGraphic.raycastTarget = true;

        // disable purely decorative images so they don't block
        if (ring) { var img = ring.GetComponent<Image>(); if (img) img.raycastTarget = false; }
        if (arrow) { var img = arrow.GetComponent<Image>(); if (img) img.raycastTarget = false; }
        if (catchImage) catchImage.raycastTarget = false;
    }

    void Update()
    {
        if (!running) return;

        // spin arrow COUNTER-CLOCKWISE
        arrowAngle = (arrowAngle - arrowSpeed * Time.unscaledDeltaTime) % 360f;
        if (arrowAngle < 0f) arrowAngle += 360f;

        // passive progress
        progress01 = Mathf.Clamp01(progress01 + (passiveRisePerSec - passiveDecayPerSec) * Time.unscaledDeltaTime);

        UpdateProgressVisual();
        ApplyTransforms();

        if (progress01 >= 1f)
            FinishAndCatch();
    }

    /// <summary>Starts a round for the provided OilSpot.</summary>
    public void StartRound(OilSpot spot)
    {
        if (spot == null) { Debug.LogWarning("[OilCollectionMinigameUI] StartRound called with null spot."); return; }

        // Trigger placement safeguard before starting new oil collection session
        // This ensures any unplaced items from previous catches are automatically placed
        TrashCatchUI.TriggerPlacementSafeguard(); // Oil uses same UI as trash

        boundSpot = spot;
        running = true;
        progress01 = 0f;

        // clear any previous catch visuals
        ClearCatchVisual();

        // randomize ring & arrow
        ringOffset = Random.Range(ringRandomOffsetMin, ringRandomOffsetMax);
        arrowAngle = Random.Range(0f, 360f);
        arrowSpeed = Random.Range(arrowSpeedDegPerSecMin, arrowSpeedDegPerSecMax);

        if (reelButton) { reelButton.gameObject.SetActive(true); reelButton.interactable = true; }
        if (startButton) { startButton.interactable = false; startButton.gameObject.SetActive(false); }
        if (setFreeButton) { setFreeButton.gameObject.SetActive(false); }

        // SFX: start (one-shot)
        if (startSfx && SoundManager.Instance)
            SoundManager.Instance.PlaySFX(startSfx);

        // SFX: loop during round
        if (loopDuringRoundSfx)
        {
            if (_loopSfxSource == null)
            {
                _loopSfxSource = gameObject.AddComponent<AudioSource>();
                _loopSfxSource.loop = true;
                _loopSfxSource.playOnAwake = false;
                if (SoundManager.Instance)
                    _loopSfxSource.outputAudioMixerGroup = SoundManager.Instance.sfxGroup;
            }
            _loopSfxSource.clip = loopDuringRoundSfx;
            _loopSfxSource.volume = loopDuringRoundVolume * (SoundManager.Instance ? SoundManager.Instance.GetSFXVolume() * SoundManager.Instance.GetMasterVolume() : 1f);
            _loopSfxSource.Play();
        }

        ApplyTransforms();
        UpdateProgressVisual();
    }

    void OnReelPressed()
    {
        if (!running) return;

        lastPointerScreenPos = GetPointerScreenPosition();

        bool inGreen = IsArrowOnGreen();
        progress01 = Mathf.Clamp01(progress01 + (inGreen ? greenHitBoost : -badHitPenalty));

        // SFX: reel hit/miss
        if (inGreen)
        {
            if (reelHitSfx && SoundManager.Instance)
                SoundManager.Instance.PlaySFX(reelHitSfx);
        }
        else
        {
            if (reelMissSfx && SoundManager.Instance)
                SoundManager.Instance.PlaySFX(reelMissSfx);
        }

        // Play move sound effect
        if (SoundEffectsManager.Instance)
            SoundEffectsManager.Instance.PlaySoundEffect("MoveItem");

        UpdateProgressVisual();

        if (progress01 >= 1f)
            FinishAndCatch();
    }

    bool IsArrowOnGreen()
    {
        // bring arrow into ring space
        float rel = NormalizeAngle(arrowAngle - ringOffset);
        for (int i = 0; i < greenArcs.Length; i++)
        {
            float half = greenArcs[i].widthDeg * 0.5f;
            float delta = Mathf.DeltaAngle(rel, greenArcs[i].centerDeg); // -180..180
            if (Mathf.Abs(delta) <= half) return true;
        }
        return false;
    }

    // helper (inside OilCollectionMinigameUI)
    Canvas GetSpawnCanvas()
    {
        if (rootCanvas && rootCanvas.gameObject.activeInHierarchy) return rootCanvas;
        return GetComponentInParent<Canvas>(true);
    }

    void AttachFullScreen(RectTransform rt, Transform parent)
    {
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.anchoredPosition3D = Vector3.zero;   // <<< THIS fixes the 8117 Z
        rt.localRotation = Quaternion.identity;
    }

    // use it in both methods
    void ShowOilPanel(FishData oil)
    {
        if (!oilPanelPrefab) return;
        var canvas = GetSpawnCanvas(); if (!canvas) return;
        if (activeCatchPanel) Destroy(activeCatchPanel);

        activeCatchPanel = Instantiate(oilPanelPrefab);
        var rt = activeCatchPanel.transform as RectTransform;
        AttachFullScreen(rt, canvas.transform);

        // Support either OilCatchUI or (reused) TrashCatchUI on the prefab
        var oilUi = activeCatchPanel.GetComponent<OilCatchUI>();
        if (oilUi)
        {
            oilUi.Setup(oil);
            oilUi.boatInventoryPanel = boatInventoryPanel;
            oilUi.bridge = bridge;
        }
        else
        {
            var trashUi = activeCatchPanel.GetComponent<TrashCatchUI>();
            if (trashUi)
            {
                trashUi.Setup(oil); // oil is still a FishData entry
                trashUi.boatInventoryPanel = boatInventoryPanel;
                trashUi.bridge = bridge;
            }
            else
            {
                Debug.LogWarning("[OilCollectionMinigameUI] Oil panel prefab has no OilCatchUI/TrashCatchUI component.");
            }
        }
        activeCatchPanel.SetActive(true);
        activeCatchPanel.transform.SetAsLastSibling();
    }

    void FinishAndCatch()
    {
        running = false;
        if (reelButton) { reelButton.interactable = false; reelButton.gameObject.SetActive(false); }

        // SFX: stop loop and play complete
        if (_loopSfxSource && _loopSfxSource.isPlaying)
            _loopSfxSource.Stop();

        // SFX: minigame complete
        if (completeSfx && SoundManager.Instance)
            SoundManager.Instance.PlaySFX(completeSfx);

        FishData caught = null;
        var gm = GameManager.Instance;

        if (boundSpot != null && gm != null)
        {
            // ONE decrement happens inside TryCollect
            caught = boundSpot.TryCollect();

            // Optional rule: let oil end the spot entirely
            if (caught == null && oilEndsSpot)
                boundSpot.ForceDeplete();

            // Update the stock label now - force immediate update
            gm.UpdateOilStockUI();

            // If spot got disabled or empty, hide survey & disable Start
            if (!boundSpot.gameObject.activeSelf || boundSpot.IsDepleted)
            {
                if (gm.surveyButton) gm.surveyButton.SetActive(false);
                if (startButton) { startButton.gameObject.SetActive(false); startButton.interactable = false; }
            }
        }

        // cache last catch state
        lastCaught = caught;
        hasCatch = (caught != null);

        // --- NEW: show panel depending on catch ---
        if (caught != null && gm != null)
        {
            ShowOilPanel(caught);
        }

        // Allow another round if still active and has stock
        if (startButton && boundSpot != null && boundSpot.gameObject.activeSelf && !boundSpot.IsDepleted)
        {
            startButton.gameObject.SetActive(true);
            startButton.interactable = true;
        }

        // Ensure the catch overlay (panel) is not blocked by this minigame's graphics
        if (activeCatchPanel)
        {
            activeCatchPanel.transform.SetAsLastSibling();
        }
    }

    void ShowCatchSpriteAtPointer(FishData caught)
    {
        if (!catchImage) return;

        catchImage.gameObject.SetActive(true);
        catchImage.sprite = (caught != null && caught.fishSprite != null) ? caught.fishSprite : oilSprite;
        if (catchImage.sprite) catchImage.SetNativeSize();

        // convert last pointer screen pos to local UI position
        RectTransform parent = catchImage.rectTransform.parent as RectTransform;
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, lastPointerScreenPos, uiCam, out local))
            local = Vector2.zero;

        catchImage.rectTransform.anchoredPosition = local;

        // pop animation (scaled smaller overall)
        StartCoroutine(PopScale(catchImage.rectTransform, 0.15f, 0.8f * catchSpriteScale, 1f * catchSpriteScale));
    }

    IEnumerator PopScale(RectTransform target, float duration, float startScale, float endScale)
    {
        Vector3 from = Vector3.one * startScale;
        Vector3 to = Vector3.one * endScale;
        target.localScale = from;

        float t = 0f;
        const float s = 1.70158f; // easeOutBack constant
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / duration);
            float u1 = u - 1f;
            float easeOutBack = (u1 * u1 * ((s + 1f) * u1 + s) + 1f);
            target.localScale = Vector3.LerpUnclamped(from, to, easeOutBack);
            yield return null;
        }
        target.localScale = to;
    }

    void UpdateProgressVisual()
    {
        if (!progressDot || !progressTrackTop || !progressTrackBottom) return;
        float topY = progressTrackTop.anchoredPosition.y;
        float botY = progressTrackBottom.anchoredPosition.y;
        float y = Mathf.Lerp(botY, topY, progress01);
        var p = progressDot.anchoredPosition;
        p.y = y;
        progressDot.anchoredPosition = p;
    }

    void ApplyTransforms()
    {
        if (ring) ring.localEulerAngles = new Vector3(0, 0, ringOffset);
        if (arrow) arrow.localEulerAngles = new Vector3(0, 0, arrowAngle);
    }

    public void AbortRound()
    {
        running = false;
        if (reelButton) { reelButton.interactable = false; reelButton.gameObject.SetActive(false); }
        if (setFreeButton) { setFreeButton.gameObject.SetActive(false); }
        ClearCatchVisual();
        if (startButton) { startButton.gameObject.SetActive(true); startButton.interactable = true; }
    }

    void ClearCatchVisual()
    {
        hasCatch = false;
        lastCaught = null;
        if (catchImage)
        {
            catchImage.StopAllCoroutines();
            catchImage.color = new Color(1, 1, 1, 1);
            catchImage.gameObject.SetActive(false);
            catchImage.sprite = null;
            catchImage.rectTransform.localScale = Vector3.one * catchSpriteScale;
        }
    }

    // Called by the "Set Free" button — discards the held oil and removes the sprite.
    public void SetFree()
    {
        if (!hasCatch)
        {
            ClearCatchVisual();
            if (setFreeButton) setFreeButton.gameObject.SetActive(false);
            return;
        }

        StartCoroutine(FadeAndHideCatch());
    }

    IEnumerator FadeAndHideCatch()
    {
        if (!catchImage) yield break;

        float t = 0f;
        Color start = catchImage.color;
        Color end = new Color(start.r, start.g, start.b, 0f);
        Vector3 from = catchImage.rectTransform.localScale;
        Vector3 to = from * 1.1f;

        while (t < freeAnimSeconds)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / freeAnimSeconds);
            catchImage.color = Color.Lerp(start, end, u);
            catchImage.rectTransform.localScale = Vector3.Lerp(from, to, u);
            yield return null;
        }

        hasCatch = false;
        lastCaught = null;

        if (setFreeButton) setFreeButton.gameObject.SetActive(false);

        if (catchImage)
        {
            catchImage.gameObject.SetActive(false);
            catchImage.color = new Color(1, 1, 1, 1);
            catchImage.sprite = null;
            catchImage.rectTransform.localScale = Vector3.one * catchSpriteScale;
        }
    }

    // --------- INPUT (New Input System or Old Input with touch/mouse) ---------
    Vector2 GetPointerScreenPosition()
    {
#if ENABLE_INPUT_SYSTEM
        if (Pointer.current != null) return Pointer.current.position.ReadValue();
        if (Mouse.current != null) return Mouse.current.position.ReadValue();
        if (Touchscreen.current != null) return Touchscreen.current.primaryTouch.position.ReadValue();
        return Vector2.zero;
#else
        if (Input.touchCount > 0) return Input.GetTouch(0).position;
        return Input.mousePosition;
#endif
    }
    // -------------------------------------------------------------------------

    static float NormalizeAngle(float a)
    {
        a %= 360f;
        return (a < 0f) ? (a + 360f) : a;
    }

    // ---------- INSPECTOR BUTTON HOOKS (no params, dynamic spot) ----------
    public void StartRoundFromCurrentSpot()
    {
        Debug.Log("[OilCollectionMinigameUI] StartRoundFromCurrentSpot called");
        
        var gm = GameManager.Instance;
        var spot = (gm != null ? gm.currentOilSpot : null);

        Debug.Log($"[OilCollectionMinigameUI] GameManager: {gm != null}, CurrentOilSpot: {spot != null}");
        
        if (spot == null || !spot.gameObject.activeSelf || spot.IsDepleted)
        {
            Debug.LogWarning($"[OilCollectionMinigameUI] Cannot start - Spot: {spot != null}, Active: {spot?.gameObject.activeSelf}, Depleted: {spot?.IsDepleted}");
            if (startButton) { startButton.interactable = false; startButton.gameObject.SetActive(false); }
            return;
        }

        Debug.Log("[OilCollectionMinigameUI] Starting oil collection round");
        StartRound(spot);
    }

    public void CancelMinigame()
    {
        // stop any running minigame coroutine
        StopAllCoroutines();
        running = false;
        boundSpot = null;

        // reset progress
        progress01 = 0f;
        UpdateProgressVisual(); // moves the dot back to bottom

        // reset arrow
        if (arrow) arrow.localEulerAngles = Vector3.zero;

        // reset UI
        if (reelButton) { reelButton.interactable = false; reelButton.gameObject.SetActive(false); }
        if (setFreeButton) setFreeButton.gameObject.SetActive(false);
        if (startButton) { startButton.gameObject.SetActive(true); startButton.interactable = true; }

        // clear catch data and sprite
        hasCatch = false;
        lastCaught = null;
        ClearCatchVisual();

        Debug.Log("[OilCollectionMinigame] Cancelled and reset.");
    }

    public void ReelOnce() => OnReelPressed();
    // ---------------------------------------------------------------------
}
