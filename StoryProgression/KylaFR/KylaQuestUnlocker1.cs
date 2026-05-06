using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Unlocks Kyla's NGO Shop once the quest is complete.
/// Optionally defers the FIRST shop spawn until the next time Kyla is opened,
/// and plays a thank-you line immediately on completion.
[DisallowMultipleComponent]
public class KylaQuestUnlocker1 : MonoBehaviour
{
    [Header("Quest")]
    public string questId = "ReefOfBrokenGlass";
    public int completionStage = 4;

    [Header("Persistence Keys")]
    public string prefsKeyShopUnlocked = "NGOShopUnlocked";        // 1 when shop is unlocked in this save
    public string prefsKeyThankYouShown = "NGOShopThankedOnce";      // 1 after we play the thank-you the first time

    [Header("Thank-you Dialogue")]
    [Tooltip("Play this once when the quest completes, using the SAME dialogue UI on this prefab.")]
    public string thankYouKey = "ShopUnlockedThanks";                 // <-- add this key in your DB
    public SimpleDialogueUI dialogueUI;                               // drag the same UI used by the panel

    [Header("First-Spawn Behavior")]
    [Tooltip("If true: on completion we DO NOT spawn the shop immediately. We only set unlocked+thank, keep this panel open, and spawn the shop on the NEXT open.")]
    public bool deferFirstSpawnUntilReopen = true;

    [Header("What to show as the Shop")]
    public GameObject existingShopRoot;                                // optional: already in-scene (disabled)
    public GameObject shopPrefab;                                      // optional: prefab asset to instantiate

    [Header("Where to put it (optional)")]
    public Transform spawnParent;                                      // if null, auto-find IslandUIContainer or any Canvas
    public Transform spawnAnchor;                                      // optional world anchor

    [Header("Despawn After Spawn")]
    public List<GameObject> despawnTargets = new List<GameObject>();   // usually the intro/quest prefab root

    [Header("Polling")]
    public bool autoPoll = true;
    public float pollInterval = 0.2f;

    // session helper (avoids spawning twice within same enable when already unlocked)
    bool _spawnedThisEnable;

    void Reset()
    {
        if (!dialogueUI) dialogueUI = GetComponentInChildren<SimpleDialogueUI>(true);
    }

    void OnEnable()
    {
        _spawnedThisEnable = false;

        // CASE 1: Already unlocked in this save
        if (PlayerPrefs.GetInt(prefsKeyShopUnlocked, 0) == 1)
        {
            if (!deferFirstSpawnUntilReopen || PlayerPrefs.GetInt(prefsKeyThankYouShown, 0) == 1)
            {
                // Either we don't defer OR we already thanked in the past => go straight to shop
                EnsureShopPresent();
                StartCoroutine(DespawnNextFrame());
                _spawnedThisEnable = true;
            }
            // else: unlocked but never thanked? (rare if user cleared thank flag)
            return;
        }

        // CASE 2: Not unlocked yet; maybe already completed this session?
        var qm = QuestManager.Instance;
        if (qm && qm.GetStage(questId) >= completionStage)
        {
            HandleCompletion();
            return;
        }

        if (autoPoll) StartCoroutine(PollQuest());
    }

    void OnDisable()
    {
        StopAllCoroutines();
    }

    IEnumerator PollQuest()
    {
        var qm = QuestManager.Instance;
        while (true)
        {
            if (qm == null) qm = QuestManager.Instance;
            if (qm != null && qm.GetStage(questId) >= completionStage)
            {
                HandleCompletion();
                yield break;
            }
            yield return new WaitForSeconds(pollInterval);
        }
    }

    void HandleCompletion()
    {
        // Mark unlocked (so next open goes to shop)
        PlayerPrefs.SetInt(prefsKeyShopUnlocked, 1);
        PlayerPrefs.Save();

        // Play thank-you once (on the SAME dialogue box)
        if (PlayerPrefs.GetInt(prefsKeyThankYouShown, 0) == 0)
        {
            if (!string.IsNullOrEmpty(thankYouKey) && dialogueUI && DialogueRunner.I)
                DialogueRunner.I.StartDialogueByKey("Kyla", thankYouKey, dialogueUI);

            PlayerPrefs.SetInt(prefsKeyThankYouShown, 1);
            PlayerPrefs.Save();
        }

        if (deferFirstSpawnUntilReopen)
        {
            // Do NOT spawn or despawn now. Keep this panel open so the player can read the line.
            // The first time the player re-opens Kyla, OnEnable() will see unlocked+thanked and spawn the shop.
            return;
        }

        // Immediate mode: show the shop right away
        EnsureShopPresent();
        StartCoroutine(DespawnNextFrame());
        _spawnedThisEnable = true;
    }

    // ---------------- spawn helpers ----------------
    void EnsureShopPresent()
    {
        if (_spawnedThisEnable) return;

        var parent = ResolveParent();
        EnsureActiveChain(parent);

        if (existingShopRoot)
        {
            EnsureEnabled(existingShopRoot);
            StretchIfUI(existingShopRoot);
            return;
        }

        if (!shopPrefab)
        {
            Debug.LogWarning("[KylaQuestUnlocker] No Shop reference (existing or prefab). Assign one.");
            return;
        }

        var go = parent ? Instantiate(shopPrefab, parent) : Instantiate(shopPrefab);
        EnsureEnabled(go);

        if (spawnAnchor)
        {
            go.transform.position = spawnAnchor.position;
            go.transform.rotation = spawnAnchor.rotation;
        }

        StretchIfUI(go);
    }

    Transform ResolveParent()
    {
        if (spawnParent) return spawnParent;

        // prefer IslandUIContainer up the tree
        var p = transform.parent;
        while (p != null)
        {
            if (p.name == "IslandUIContainer") return p;
            p = p.parent;
        }

        // global find
        var byName = GameObject.Find("IslandUIContainer");
        if (byName) return byName.transform;

        // any Canvas
        var canvases = FindObjectsOfType<Canvas>();
        if (canvases != null && canvases.Length > 0) return canvases[0].transform;

        return null;
    }

    void EnsureActiveChain(Transform t)
    {
        if (!t) return;
        var cur = t;
        while (cur != null)
        {
            if (!cur.gameObject.activeSelf) cur.gameObject.SetActive(true);
            cur = cur.parent;
        }
    }

    void EnsureEnabled(GameObject go)
    {
        if (!go) return;
        if (!go.activeSelf) go.SetActive(true);
        EnsureActiveChain(go.transform.parent);

        // normalize canvas groups for clickability
        var groups = go.GetComponentsInChildren<CanvasGroup>(true);
        foreach (var cg in groups)
        {
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;
        }
    }

    void StretchIfUI(GameObject go)
    {
        var parentRT = go.transform.parent as RectTransform;
        var rt = go.transform as RectTransform;
        if (parentRT != null && rt != null)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            rt.anchoredPosition3D = Vector3.zero;
            rt.localRotation = Quaternion.identity;
        }
    }

    IEnumerator DespawnNextFrame()
    {
        yield return null; // ensure shop is visible first
        foreach (var t in despawnTargets) if (t) Destroy(t);
    }
}
