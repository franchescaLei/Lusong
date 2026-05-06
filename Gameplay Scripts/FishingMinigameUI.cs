using UnityEngine;
using UnityEngine.UI;
using System.Collections;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem; // Pointer/Mouse/Touchscreen
#endif

public class FishingMinigameUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] GameObject boatInventoryPanel;  // drag FishingMinigame/Inventory here
    [SerializeField] BoatInventoryBridge bridge;     // drag the Bridge component from that object

    [SerializeField] RectTransform ring;                // circular image with green wedges
    [SerializeField] RectTransform arrow;               // rotating pointer
    [SerializeField] Button startButton;                // "Start Fishing"
    [SerializeField] Button reelButton;
    [SerializeField] Button keepButton;   // appears/enabled only during a round
    [SerializeField] Button setFreeButton;              // appears when a fish (not trash) is caught
    [SerializeField] RectTransform progressDot;         // moving dot on the left
    [SerializeField] RectTransform progressTrackTop;    // empty RectTransform at top
    [SerializeField] RectTransform progressTrackBottom; // empty RectTransform at bottom
    [SerializeField] Canvas rootCanvas;                 // the Canvas this UI is on
    [SerializeField] Image catchImage;                  // reusable Image in the panel (Sprite=None, Raycast OFF)
    [SerializeField] Sprite trashSprite;                // shown when catch == trash (null)
    [Header("Catch Panels")]
    [SerializeField] GameObject fishPanelPrefab;
    [SerializeField] GameObject trashPanelPrefab;

	[Header("Rig Tools (Fishing Spot Instant)")]
	[SerializeField] Button useDynamiteButton;
	[SerializeField] Button useCyanideButton;
	[SerializeField] Button useLegalLambatButton;
	[SerializeField] Button useIllegalLambatButton;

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
    [SerializeField, Tooltip("If ON: a TRASH result immediately depletes & disables the spot.")]
    bool trashEndsSpot = false;
    [HideInInspector] public FishingSpot currentSpot;

    [Header("Catch Visuals")]
    [SerializeField, Tooltip("Final on-screen scale for the caught sprite (1 = native size).")]
    float catchSpriteScale = 0.65f;                       // smaller sprite
    [SerializeField, Tooltip("Seconds for the free/fade animation.")]
    float freeAnimSeconds = 0.18f;

    [System.Serializable]
    public struct HitArc     // define wedges once (for ring at 0°)
    {
        [Range(0, 360)] public float centerDeg; // 0° = 12 o’clock
        [Range(0, 180)] public float widthDeg;  // full wedge width
    }

    [Header("Green Zones (relative to ring at 0°)")]
    [SerializeField]
    HitArc[] greenArcs = new HitArc[]
    {
        // Example: 12, 3, 7, 9 o’clock — tweak to match your art once.
        new HitArc { centerDeg =   0f, widthDeg = 30f },
        new HitArc { centerDeg =  90f, widthDeg = 30f },
        new HitArc { centerDeg = 210f, widthDeg = 30f },
        new HitArc { centerDeg = 270f, widthDeg = 30f },
    };

    // runtime
    FishingSpot boundSpot;
    bool running;
    float progress01;          // 0..1
    float arrowAngle;          // 0..360
    float ringOffset;          // 0..360
    float arrowSpeed;          // deg/s
    Camera uiCam;
    Vector2 lastPointerScreenPos;

    // last catch state
    FishData lastCaught;       // null = trash or none
    bool hasCatch;             // true if we’re holding a fish (not trash)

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

        // disable purely decorative images so they don’t block
        if (ring) { var img = ring.GetComponent<Image>(); if (img) img.raycastTarget = false; }
        if (arrow) { var img = arrow.GetComponent<Image>(); if (img) img.raycastTarget = false; }
        if (catchImage) catchImage.raycastTarget = false;

		// Wire tool buttons
		if (useDynamiteButton) useDynamiteButton.onClick.AddListener(() => UseTool(RigGearKind.Dynamite));
		if (useCyanideButton) useCyanideButton.onClick.AddListener(() => UseTool(RigGearKind.CyanideBottle));
		if (useLegalLambatButton) useLegalLambatButton.onClick.AddListener(() => UseTool(RigGearKind.LambatLegal));
		if (useIllegalLambatButton) useIllegalLambatButton.onClick.AddListener(() => UseTool(RigGearKind.LambatIllegal));

    }

	void OnEnable()
	{
		// Subscribe to rig changes to live-update button visibility
		if (RigGearInventoryManager.I != null)
			RigGearInventoryManager.I.onChanged += UpdateToolButtonsVisibility;
		UpdateToolButtonsVisibility();
	}

	void OnDisable()
	{
		if (RigGearInventoryManager.I != null)
			RigGearInventoryManager.I.onChanged -= UpdateToolButtonsVisibility;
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

    /// <summary>Starts a round for the provided FishingSpot.</summary>
    public void StartRound(FishingSpot spot)
    {
        if (spot == null) { Debug.LogWarning("[FishingMinigameUI] StartRound called with null spot."); return; }

        // Trigger placement safeguard before starting new fishing session
        // This ensures any unplaced items from previous catches are automatically placed
        FishCatchUI.TriggerPlacementSafeguard();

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

		ApplyTransforms();
		UpdateProgressVisual();
		UpdateToolButtonsVisibility();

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
                _loopSfxSource.spatialBlend = 0f;
                if (SoundManager.Instance && SoundManager.Instance.sfxGroup)
                    _loopSfxSource.outputAudioMixerGroup = SoundManager.Instance.sfxGroup;
            }
            _loopSfxSource.clip = loopDuringRoundSfx;
            _loopSfxSource.volume = loopDuringRoundVolume * (SoundManager.Instance ? SoundManager.Instance.GetSFXVolume() * SoundManager.Instance.GetMasterVolume() : 1f);
            _loopSfxSource.Play();
        }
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

    // helper (inside FishingMinigameUI)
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
    void ShowFishPanel(FishData fish, bool juvenile)
    {
        if (!fishPanelPrefab) return;
        var canvas = GetSpawnCanvas(); if (!canvas) return;
        if (activeCatchPanel) Destroy(activeCatchPanel);

        activeCatchPanel = Instantiate(fishPanelPrefab);
        var rt = activeCatchPanel.transform as RectTransform;
        AttachFullScreen(rt, canvas.transform);

        var ui = activeCatchPanel.GetComponent<FishCatchUI>();
        if (ui)
        {
            ui.Setup(fish, juvenile);
            ui.boatInventoryPanel = boatInventoryPanel;
            
            // Use the same simple approach as OilCollectionMinigameUI
            ui.bridge = bridge;
        }
        activeCatchPanel.SetActive(true);
        activeCatchPanel.transform.SetAsLastSibling();
    }

    void ShowTrashPanel(FishData trash)
    {
        if (!trashPanelPrefab) return;
        var canvas = GetSpawnCanvas(); if (!canvas) return;
        if (activeCatchPanel) Destroy(activeCatchPanel);

        activeCatchPanel = Instantiate(trashPanelPrefab);
        var rt = activeCatchPanel.transform as RectTransform;
        AttachFullScreen(rt, canvas.transform);

        var ui = activeCatchPanel.GetComponent<TrashCatchUI>();
        if (ui)
        {
            ui.Setup(trash);
            ui.boatInventoryPanel = boatInventoryPanel;
            
            // Use the same simple approach as OilCollectionMinigameUI
            ui.bridge = bridge;
        }
        activeCatchPanel.SetActive(true);
        activeCatchPanel.transform.SetAsLastSibling();
    }






    void FinishAndCatch()
    {
        running = false;
        if (reelButton) { reelButton.interactable = false; reelButton.gameObject.SetActive(false); }

        FishData caught = null;
        bool juvenile = false;
        var gm = GameManager.Instance;

        if (boundSpot != null && gm != null)
        {
            // ONE decrement happens inside TryCatch (trash included)
            caught = boundSpot.TryCatch(gm.pollutionLevel, out juvenile);

            // Optional rule: let trash end the spot entirely
            if (caught == null && trashEndsSpot)
                boundSpot.ForceDeplete();

            // Update the stock label now - force immediate update
            gm.UpdateFishingStockUI();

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
            bool isTrash = System.Array.Exists(gm.possibleTrash, t => t == caught);
            if (isTrash)
                ShowTrashPanel(caught);
            else
                ShowFishPanel(caught, juvenile);
        }

        // Allow another round if still active and has stock
        if (startButton && boundSpot != null && boundSpot.gameObject.activeSelf && !boundSpot.IsDepleted)
        {
            startButton.gameObject.SetActive(true);
            startButton.interactable = true;
        }

        // Stop loop if any
        if (_loopSfxSource && _loopSfxSource.isPlaying) _loopSfxSource.Stop();

        // SFX: minigame complete
        if (completeSfx && SoundManager.Instance)
            SoundManager.Instance.PlaySFX(completeSfx);
    }


    void ShowCatchSpriteAtPointer(FishData caught)
    {
        if (!catchImage) return;

        catchImage.gameObject.SetActive(true);
        catchImage.sprite = (caught != null && caught.fishSprite != null) ? caught.fishSprite : trashSprite;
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

        // Stop loop if any
        if (_loopSfxSource && _loopSfxSource.isPlaying) _loopSfxSource.Stop();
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

    // Called by the "Set Free" button — discards the held fish and removes the sprite.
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

    // ----------------- Tool Usage (class scope) -----------------
    bool _usingTool;
    void UpdateToolButtonsVisibility()
    {
        // Only visible while panel is up
        bool panelActive = isActiveAndEnabled && gameObject.activeInHierarchy;
        bool hasRig = RigGearInventoryManager.I != null;

        bool HasGear(RigGearKind k)
        {
            if (!hasRig) return false;
            var all = RigGearInventoryManager.I.All;
            for (int i = 0; i < all.Count; i++)
            {
                var it = all[i];
                if (it == null || it.data == null) continue;
                if (it.data.kind != k) continue;
                if (it.data.useContext != UseContext.FishingSpotInstant) continue;
                if (it.usesRemaining == 0) continue; // consumed
                return true;
            }
            return false;
        }

        if (useDynamiteButton)
            useDynamiteButton.gameObject.SetActive(panelActive && HasGear(RigGearKind.Dynamite));
        if (useCyanideButton)
            useCyanideButton.gameObject.SetActive(panelActive && HasGear(RigGearKind.CyanideBottle));
        if (useLegalLambatButton)
            useLegalLambatButton.gameObject.SetActive(panelActive && HasGear(RigGearKind.LambatLegal));
        if (useIllegalLambatButton)
            useIllegalLambatButton.gameObject.SetActive(panelActive && HasGear(RigGearKind.LambatIllegal));
    }

    void UseTool(RigGearKind kind)
    {
        if (_usingTool) return; // debounce
        if (RigGearInventoryManager.I == null) return;
        var gm = GameManager.Instance;
        var spot = boundSpot != null ? boundSpot : (gm != null ? gm.currentSpot : null);

        // Resolve matching gear instance
        RigGearInventoryItem chosen = null;
        var all = RigGearInventoryManager.I.All;
        for (int i = 0; i < all.Count; i++)
        {
            var it = all[i];
            if (it == null || it.data == null) continue;
            if (it.data.kind != kind) continue;
            if (it.data.useContext != UseContext.FishingSpotInstant) continue;
            if (it.usesRemaining == 0) continue;
            chosen = it; break;
        }
        if (chosen == null) { UpdateToolButtonsVisibility(); return; }

        // Show warning notification for using destructive methods BEFORE tracking achievements
        if (kind == RigGearKind.Dynamite || kind == RigGearKind.CyanideBottle)
        {
            if (NotificationManager.Instance != null)
            {
                NotificationManager.Instance.ShowNotification(NotificationManager.NotificationType.Warning_DestructiveMethod, 
                                                             "warning_destructivemethod_first");
                Debug.Log("[FishingMinigameUI] Showing destructive method warning notification");
            }
        }

        // Track achievement for fishing method usage
        if (AchievementIntegration.Instance != null)
        {
            // Check if it's a traditional method (only legal lambat, bubo/bungsod are collectors)
            if (kind == RigGearKind.LambatLegal)
            {
                AchievementIntegration.Instance.OnTraditionalFishingMethodUsed(kind);
            }
            // Check if it's a destructive method
            else if (kind == RigGearKind.Dynamite || kind == RigGearKind.CyanideBottle || kind == RigGearKind.LambatIllegal)
            {
                AchievementIntegration.Instance.OnDestructiveFishingMethodUsed(kind);
            }
        }

        _usingTool = true;
        StartCoroutine(PerformToolUse(chosen, spot));
    }

    System.Collections.IEnumerator PerformToolUse(RigGearInventoryItem item, FishingSpot spot)
    {
        // Always consume one use even if spot is empty
        ConsumeOneUse(item);

        if (spot != null)
        {
            int initial = spot != null ? spot.RemainingOpportunities : 0;
            var data = item.data;
            int toTransfer;
            bool catchAll = (data != null && data.catchAllFish);
            if (catchAll)
            {
                toTransfer = spot.RemainingOpportunities; // roll everything
            }
            else
            {
                int pct = Mathf.Clamp(data != null ? data.catchPercent : 0, 0, 100);
                toTransfer = Mathf.FloorToInt(spot.RemainingOpportunities * (pct / 100f));
            }

            var gm = GameManager.Instance;
            int granted = 0;
            Debug.Log($"[FishingTools] Using {data?.displayName} on spot. BaseFish={(spot.baseFish? spot.baseFish.fishName : "None")} StockBefore={initial} catchAll={catchAll} catchPercent={data?.catchPercent}");
            int safety = 1000; // prevent infinite loops
            while (toTransfer > 0 && safety-- > 0 && !spot.IsDepleted)
            {
                bool juvenile;
                var caught = spot.TryCatch(gm != null ? gm.pollutionLevel : 0f, out juvenile);
                bool isTrash = (gm != null && caught != null && System.Array.IndexOf(gm.possibleTrash, caught) >= 0);
                bool isMutant = (caught != null && caught.isMutant);

                // Apply include filters
                bool eligible = true;
                if (data != null)
                {
                    if (!data.includeTrash && isTrash) eligible = false;
                    if (!data.includeMutants && !isTrash && isMutant) eligible = false;
                    if (!isTrash)
                    {
                        if (juvenile && !data.includeJuveniles) eligible = false;
                        if (!juvenile && !data.includeAdults) eligible = false;
                    }
                }

                string name = (caught != null ? caught.fishName : (isTrash ? "TRASH" : "None"));
                if (eligible && caught != null)
                {
                    bool addedOk = AddDirectToBoatGrid(caught, juvenile);
                    Debug.Log($"[FishingTools] Rolled: {name} juv={juvenile} eligible=YES -> Add={(addedOk ? "OK" : "FAILED (No space)")}");
                    
                    // CRITICAL: Rebuild UI after successful placement to make items immediately active
                    if (addedOk)
                    {
                        var bridgeRef = FindBoatInventoryBridge();
                        if (bridgeRef != null)
                        {
                            Debug.Log("[FishingMinigameUI] Rebuilding UI after successful placement to activate items");
                            bridgeRef.RebuildFromGlobal();
                        }
                    }
                    
                    // Track achievement and fishdex for fish caught (only if successfully added and not trash)
                    if (addedOk && !isTrash)
                    {
                        // Track achievement
                        if (AchievementIntegration.Instance != null)
                        {
                            AchievementIntegration.Instance.OnFishCaught(caught);
                        }
                        
                        // Track fishdex (mark fish as caught)
                        FishdexTracker.MarkCaught(caught);
                    }
                    
                    granted++;
                    toTransfer--;
                }
                else
                {
                    // Ineligible result still consumed spot; continue until we've granted requested count or spot depleted
                    Debug.Log($"[FishingTools] Rolled: {name} juv={juvenile} eligible=NO -> Skipped");
                    continue;
                }
            }

            // If configured to catch all, ensure spot is marked depleted visually
            if (data != null && data.catchAllFish)
                spot.ForceDeplete();

            // Side-effects
            ApplySideEffects(item.data);

            // Refresh stock label and UI state
            if (gm != null)
            {
                gm.UpdateFishingStockUI();
                if (!spot.gameObject.activeSelf || spot.IsDepleted)
                {
                    if (gm.surveyButton) gm.surveyButton.SetActive(false);
                    if (startButton) { startButton.gameObject.SetActive(false); startButton.interactable = false; }
                }
            }

            Debug.Log($"[FishingTools] Transfer complete. Granted={granted} StockAfter={spot.RemainingOpportunities}");
        }

        // Refresh boat grid UI immediately
        var hydrator = FindObjectOfType<NGOShopInventoryHydrator>(true);
        if (hydrator != null) hydrator.RefreshAll();
        // Also rebuild the Fishing panel's live boat grid if present
        if (bridge != null)
        {
            bridge.RebuildFromGlobal();
            if (boatInventoryPanel) boatInventoryPanel.SetActive(true);
        }

        // Update tool button visibility (may remove when uses hit 0)
        UpdateToolButtonsVisibility();

        // Small delay to debounce taps
        yield return null;
        _usingTool = false;
    }

    void ConsumeOneUse(RigGearInventoryItem item)
    {
        if (item == null) return;
        if (item.usesRemaining > 0)
        {
            item.usesRemaining = Mathf.Max(0, item.usesRemaining - 1);
            if (item.usesRemaining == 0 && RigGearInventoryManager.I != null)
            {
                RigGearInventoryManager.I.RemoveByGridId(item.gridId);
                return;
            }
        }
        // Update local UI since we can't invoke external events here
        UpdateToolButtonsVisibility();
    }

    void ApplySideEffects(RigUsableData data)
    {
        if (data == null) return;
        var gm = GameManager.Instance;
        if (gm == null) return;
        
        // Special handling for legal lambat - it should decrease karma (good behavior)
        if (data.kind == RigGearKind.LambatLegal)
        {
            // Legal lambat should decrease karma (good behavior) regardless of ScriptableObject setting
            gm.ChangeKarma(-5); // Decrease karma by 2 (good behavior)
            Debug.Log("[FishingMinigameUI] Legal lambat used - karma decreased by 2 (good behavior)");
        }
        else if (data.karmaDeltaPerUse != 0)
        {
            // Apply normal karma change for other gear
            gm.ChangeKarma(data.karmaDeltaPerUse);
        }
        
        if (data.pollutionDeltaPerHarvest != 0)
        {
            if (data.pollutionDeltaPerHarvest > 0) gm.IncreasePollution(data.pollutionDeltaPerHarvest);
            else gm.ReducePollution(-data.pollutionDeltaPerHarvest);
        }
    }

    // Add item directly to backend and UI grid at earliest free cell (top-left scan)
    bool AddDirectToBoatGrid(FishData fish, bool juvenile)
    {
        if (fish == null) return false;
        // 1x1 base shape
        bool[,] baseShape = new bool[1, 1] { { true } };

        // Find bridge dynamically to handle scene transitions
        var bridgeRef = FindBoatInventoryBridge();
        var uiRef = bridgeRef != null ? bridgeRef.ui : null;
        var grid = bridgeRef != null ? bridgeRef.grid : null;
        if (uiRef == null || grid == null)
        {
            // Fallback to legacy backend add
            InventoryItem created;
            return InventoryManager.I != null && InventoryManager.I.TryAddFish(fish, juvenile, out created);
        }

        // Ensure grid sized
        grid.SetSize(grid.cols, grid.rows);

        // Find earliest free origin scanning rows (y) then columns (x)
        for (int y = 0; y < grid.rows; y++)
        {
            for (int x = 0; x < grid.cols; x++)
            {
                if (!grid.CanPlace(baseShape, x, y)) continue;
                int newId = grid.Place(baseShape, x, y);
                if (newId < 0) continue;

                // Draw overlay immediately
                var icon = fish.fishSprite;
                uiRef.AddOverlayForExisting(newId, baseShape, 0, x, y, icon);

                // Persist to backend using the same id/footprint
                var fpOk = grid.TryGetFootprint(newId, out var fp);
                if (!fpOk) fp = new System.Collections.Generic.List<Vector2Int> { new Vector2Int(x, y) };

                // Use the existing bridge reference to get the global reference
                if (bridgeRef != null && bridgeRef.global && bridgeRef.global.boatManager)
                {
                    // Register with the global boat manager using the same logic as HandlePlaced
                    var item = bridgeRef.global.RegisterFishFromGrid(fish, juvenile, newId, fp, 0);
                    Debug.Log($"[FishingMinigameUI] Global registration result: {item != null}");
                    return item != null;
                }
                else if (InventoryManager.I)
                {
                    var item = InventoryManager.I.RegisterFromGrid(fish, juvenile, newId, fp, 0);
                    Debug.Log($"[FishingMinigameUI] InventoryManager registration result: {item != null}");
                    return item != null;
                }
                return false;
            }
        }
        return false; // no space
    }

    /// <summary>
    /// Find the BoatInventoryBridge dynamically to handle scene transitions
    /// </summary>
    private BoatInventoryBridge FindBoatInventoryBridge()
    {
        Debug.Log("[FishingMinigameUI] FindBoatInventoryBridge called");
        
        // First try the cached reference
        if (bridge != null) 
        {
            Debug.Log("[FishingMinigameUI] Using cached bridge reference");
            return bridge;
        }
        
        // Try to find it in the scene
        var foundBridge = FindObjectOfType<BoatInventoryBridge>();
        Debug.Log($"[FishingMinigameUI] Found bridge in scene: {foundBridge != null}");
        if (foundBridge != null)
        {
            bridge = foundBridge; // Cache it for next time
            return foundBridge;
        }
        
        // If still not found, try to get it from the boat panel controller
        var boatPanelController = FindObjectOfType<BoatPanelController>();
        Debug.Log($"[FishingMinigameUI] Found boat panel controller: {boatPanelController != null}");
        if (boatPanelController != null && boatPanelController.tabs != null)
        {
            var tabsController = boatPanelController.tabs;
            Debug.Log($"[FishingMinigameUI] Found tabs controller, boat bridge: {tabsController.boatBridge != null}");
            if (tabsController.boatBridge != null)
            {
                bridge = tabsController.boatBridge; // Cache it for next time
                return tabsController.boatBridge;
            }
        }
        
        // Last resort: try to find it through the GlobalInventoryManager
        if (GlobalInventoryManager.I != null)
        {
            Debug.Log("[FishingMinigameUI] Trying to find bridge through GlobalInventoryManager");
            // This is a fallback - we can't directly access the bridge from GlobalInventoryManager
            // but we can at least log that we tried
        }
        
        Debug.LogError("[FishingMinigameUI] Could not find BoatInventoryBridge in scene - this will cause placement failures!");
        return null;
    }

    // ---------- INSPECTOR BUTTON HOOKS (no params, dynamic spot) ----------
    public void StartRoundFromCurrentSpot()
    {
        var gm = GameManager.Instance;
        var spot = (gm != null ? gm.currentSpot : null);

        if (spot == null || !spot.gameObject.activeSelf || spot.IsDepleted)
        {
            if (startButton) { startButton.interactable = false; startButton.gameObject.SetActive(false); }
            Debug.LogWarning("[FishingMinigameUI] No usable fishing spot (null, inactive, or empty).");
            return;
        }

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

        Debug.Log("[FishingMinigame] Cancelled and reset.");
    }



    public void ReelOnce() => OnReelPressed();
    // ---------------------------------------------------------------------
}
