using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SaveSystem;

public class IslandNpcPanelSpawner : MonoBehaviour
{
    [Header("Hub / Container")]
    [Tooltip("The island hub panel instance to hide (defaults to this GameObject).")]
    public GameObject islandHubPanel;            // auto-> this
    [Tooltip("Parent used to spawn NPC panels. If null, resolves to IslandUIContainer or this transform.")]
    public RectTransform spawnParent;            // auto-> IslandUIContainer
    [Tooltip("If true, prefer spawning under IslandUIContainer (sibling of hub) instead of as a child of the hub.")]
    public bool spawnUnderContainer = true;

    [Header("Siblings control (no scene refs needed)")]
    [Tooltip("When opening an NPC panel and spawning under the container, hide all other children under the container except the spawned NPC panel.")]
    public bool hideContainerSiblings = false;

    [Header("First-Meet flags")]
    [Tooltip("Use NPC meeting keys from save system instead of generic PlayerPrefs")]
    public bool useNPCMeetingKeys = true;
    [Tooltip("PlayerPrefs key prefix for fallback mode (e.g., Met_Andeng)")]
    public string firstMeetPrefix = "Met_";
    public bool markFirstMeetOnOpen = true;      // otherwise mark on close

    [Header("NPC entries (inside this prefab)")]
    public List<NpcEntry> npcs = new List<NpcEntry>();
    [Header("Spawn enable safety")]
    [Tooltip("Force SetActive(true) on the spawned panel even if the prefab asset was saved inactive.")]
    public bool forceEnableSpawnedPanel = true;

    [Tooltip("If the spawn parent (or any ancestor) is inactive, enable that chain too.")]
    public bool forceEnableParentChain = true;

    [Tooltip("If a CanvasGroup exists on the spawned panel, force it visible & interactive.")]
    public bool normalizeCanvasGroup = true;

    [Header("Debug")]
    public bool showDebugMessages = false;

    Transform _container;         // IslandUIContainer
    GameObject _activeNpcUI;
    readonly List<GameObject> _hiddenSiblings = new List<GameObject>();

    [System.Serializable]
    public class NpcEntry
    {
        public string id;                 // "Mayor", "Andeng", "Jopay", etc.
        public Button button;             // house/location button inside the prefab
        public GameObject normalPrefab;   // e.g., MayorDialogueUI
        public GameObject firstMeetPrefab;// e.g., MayorIntroUI (optional)
        public string customFirstMeetKey; // optional override for PlayerPrefs key
    }

    void Reset()
    {
        if (!islandHubPanel) islandHubPanel = gameObject;
    }

    void Awake()
    {
        // auto-find IslandUIContainer (parent with that exact name)
        _container = FindContainer(transform);
        if (!_container) _container = transform.parent; // best effort

        // pick default spawn parent
        if (!spawnParent)
        {
            if (spawnUnderContainer && _container)
                spawnParent = _container as RectTransform;
            else
                spawnParent = transform as RectTransform;
        }

        if (!islandHubPanel) islandHubPanel = gameObject;
    }

    void OnEnable()
    {
        // (Re)wire buttons safely
        foreach (var e in npcs)
        {
            if (e == null || e.button == null) continue;
            var id = e.id; // capture
            e.button.onClick.RemoveAllListeners();
            e.button.onClick.AddListener(() => OpenNpcById(id));
        }
    }

    void OnDisable()
    {
        foreach (var e in npcs)
            if (e?.button) e.button.onClick.RemoveAllListeners();
    }

    // ---------- Helper Methods ----------
    /// <summary>
    /// Get the NPC meeting key for a given NPC ID
    /// </summary>
    string GetNPCMeetingKey(string npcId)
    {
        // Map NPC IDs to their specific meeting keys
        switch (npcId.ToLower())
        {
            case "andeng": return "AndengIntroDone";
            case "carding": return "CardingIntroDone";
            case "jopay": return "JopayIntroDone";
            case "kulas": return "KulasIntroDone";
            case "kyla": return "KylaIntroDone";
            case "mayor": return "MayorIntroDone";
            case "researcher": return "ResearcherIntroDone";
            default:
                Debug.LogWarning($"[IslandNpcPanelSpawner] Unknown NPC ID '{npcId}', falling back to generic key");
                return $"{npcId}IntroDone";
        }
    }

    /// <summary>
    /// Get the sound effect name for a given NPC ID
    /// </summary>
    string GetNPCSfxName(string npcId)
    {
        // Map NPC IDs to their specific sound effects
        switch (npcId.ToLower())
        {
            case "mayor": return "MayorButton";
            case "andeng": return "AndengButton";
            case "jopay": return "JopayButton";
            case "kulas": return "KulasButton";
            case "kyla": return "KylaButton";
            case "carding": return "CardingButton";
            case "ngo": return "NGOButton";
            case "researcher": return "ResearcherButton";
            case "apodaluyong": return "DaluyongButton";
            default:
                Debug.LogWarning($"[IslandNpcPanelSpawner] Unknown NPC ID '{npcId}', using generic sound effect");
                return "NPCButton";
        }
    }

    // ---------- Public API ----------
    public void OpenNpcById(string id)
    {
        // SFX: play different sound for each NPC
        if (SoundEffectsManager.Instance != null)
        {
            string sfxName = GetNPCSfxName(id);
            SoundEffectsManager.Instance.PlaySoundEffect(sfxName);
        }

        var entry = npcs.Find(x => x != null && x.id == id);
        if (entry == null)
        {
            Debug.LogWarning($"[IslandNpcPanelSpawner] No NPC entry for id '{id}' in {name}.");
            return;
        }
        OpenNpc(entry);
    }

    public void CloseNpcUI()
    {
        if (_activeNpcUI) Destroy(_activeNpcUI);
        _activeNpcUI = null;

        // restore hub
        if (islandHubPanel) islandHubPanel.SetActive(true);

        // restore siblings if we hid them
        if (hideContainerSiblings && _container)
        {
            foreach (var s in _hiddenSiblings)
                if (s) s.SetActive(true);
            _hiddenSiblings.Clear();
        }
    }

    void EnsureEnabled(GameObject go)
    {
        if (!go) return;

        // 1) Force the spawned object active
        if (forceEnableSpawnedPanel && !go.activeSelf)
            go.SetActive(true);

        // 2) Optionally ensure the whole parent chain is active
        if (forceEnableParentChain && !go.activeInHierarchy)
        {
            var p = go.transform.parent;
            while (p != null)
            {
                if (!p.gameObject.activeSelf)
                    p.gameObject.SetActive(true);
                p = p.parent;
            }
        }

        // 3) Optionally normalize a CanvasGroup (common source of "visible but not clickable")
        if (normalizeCanvasGroup)
        {
            var cg = go.GetComponentInChildren<CanvasGroup>(true);
            if (cg)
            {
                cg.alpha = 1f;
                cg.interactable = true;
                cg.blocksRaycasts = true;
            }
        }
    }

    // ---------- Core ----------
    void OpenNpc(NpcEntry entry)
    {
        // clear previous
        if (_activeNpcUI) { Destroy(_activeNpcUI); _activeNpcUI = null; }

        // decide which prefab (first meet vs normal) - use NPC meeting keys
        bool hasMet = false;
        if (useNPCMeetingKeys)
        {
            // Use the specific NPC meeting key for this NPC
            string npcKey = GetNPCMeetingKey(entry.id);
            hasMet = NPCDataBridge.Instance ? NPCDataBridge.Instance.HasMetNPC(npcKey) : PlayerPrefs.GetInt(npcKey, 0) == 1;
        }
        else
        {
            // Fallback to old system
            string key = string.IsNullOrEmpty(entry.customFirstMeetKey) ? (firstMeetPrefix + entry.id) : entry.customFirstMeetKey;
            hasMet = PlayerPrefs.GetInt(key, 0) == 1;
        }

        GameObject prefab = (!hasMet && entry.firstMeetPrefab) ? entry.firstMeetPrefab : entry.normalPrefab;

        // ---------- KYLA-ONLY PATCH (does not affect other NPCs) ----------
        if (entry.id == "Kyla")
        {
            // Check if Kyla's quest is completed
            bool questCompleted = false;
            
            // Check PlayerPrefs first
            if (NPCDataBridge.Instance)
            {
                questCompleted = NPCDataBridge.Instance.HasMetNPC("KylaQuestCompleted");
            }
            else
            {
                questCompleted = PlayerPrefs.GetInt("KylaQuestCompleted", 0) == 1;
            }
            
            // Also check quest stage as fallback
            if (!questCompleted && QuestManager.Instance != null)
            {
                int questStage = QuestManager.Instance.GetStage("ReefOfBrokenGlass");
                questCompleted = questStage >= 4; // 4 = completed
            }

            if (showDebugMessages)
            {
                Debug.Log($"[IslandNpcPanelSpawner] Kyla quest completed: {questCompleted}");
            }

            if (!questCompleted)
            {
                // Quest not completed: use intro/quest panel
                if (entry.firstMeetPrefab)
                {
                    prefab = entry.firstMeetPrefab;
                }
                else
                {
                    // Safety fallback
                    Debug.LogWarning("[IslandNpcPanelSpawner] Kyla quest ongoing but 'firstMeetPrefab' is NULL. Falling back to 'normalPrefab'.");
                    prefab = entry.normalPrefab;
                }
            }
            else
            {
                // Quest completed: use shop panel
                if (entry.normalPrefab)
                {
                    prefab = entry.normalPrefab;
                }
                else if (entry.firstMeetPrefab)
                {
                    // Safety fallback
                    Debug.LogWarning("[IslandNpcPanelSpawner] Kyla quest completed but 'normalPrefab' is NULL. Falling back to 'firstMeetPrefab'.");
                    prefab = entry.firstMeetPrefab;
                }
            }

            // Kyla-only: if spawnParent is missing, try to resolve a safe parent so UI still appears
            if (!spawnParent)
            {
                RectTransform kylaParent = null;

                if (spawnUnderContainer && _container)
                    kylaParent = _container as RectTransform;

                if (!kylaParent)
                    kylaParent = transform as RectTransform;

                if (!kylaParent)
                {
                    Debug.LogWarning("[IslandNpcPanelSpawner] Kyla: No valid RectTransform parent found. Spawning at scene root; ensure panel lives under a Canvas.");
                }
                // Assign only for this spawn (do not change the serialized field, keep behavior for others)
                // We'll use this local variable when we instantiate Kyla below.
                _kylaEffectiveParent = kylaParent;
            }
            else
            {
                _kylaEffectiveParent = spawnParent; // use the configured one
            }
        }
        else
        {
            // Clear the per-call Kyla-only parent cache for non-Kyla spawns
            _kylaEffectiveParent = null;
        }
        // ---------- END KYLA-ONLY PATCH ----------

        if (!prefab)
        {
            Debug.LogWarning($"[IslandNpcPanelSpawner] '{entry.id}' has no prefab to spawn. (Check firstMeetPrefab/normalPrefab in inspector.)");
            return;
        }

        // hide hub
        if (islandHubPanel) islandHubPanel.SetActive(false);

        // optionally hide other IslandUIContainer siblings (no scene refs required)
        if (hideContainerSiblings && _container && spawnParent && spawnParent == (RectTransform)_container)
        {
            _hiddenSiblings.Clear();
            for (int i = 0; i < _container.childCount; i++)
            {
                var child = _container.GetChild(i).gameObject;
                if (!child.activeSelf) continue;
                if (child == gameObject) { child.SetActive(false); _hiddenSiblings.Add(child); }
                // leave others visible unless you want **all** hidden:
                // else { child.SetActive(false); _hiddenSiblings.Add(child); }
            }
        }

        // --------- Instantiate ----------
        if (_kylaEffectiveParent != null)
        {
            // KYLA ONLY: ensure parent active if needed
            if (!_kylaEffectiveParent.gameObject.activeInHierarchy && forceEnableParentChain)
                _kylaEffectiveParent.gameObject.SetActive(true);

            _activeNpcUI = Instantiate(prefab, _kylaEffectiveParent);
        }
        else
        {
            // Default path for everyone else (unchanged behavior)
            if (spawnParent && !spawnParent.gameObject.activeInHierarchy && forceEnableParentChain)
                spawnParent.gameObject.SetActive(true);

            _activeNpcUI = Instantiate(prefab, spawnParent);
        }

        // stretch
        FullStretch(_activeNpcUI.transform as RectTransform);

        // ensure the new panel is truly enabled and interactive
        EnsureEnabled(_activeNpcUI);

        // allow the child to close itself
        var proxy = _activeNpcUI.GetComponent<NpcPanelCloseProxy>();
        if (!proxy) proxy = _activeNpcUI.AddComponent<NpcPanelCloseProxy>();
        proxy.host = this;
        
        // Set up marking for close if needed
        if (!hasMet && !markFirstMeetOnOpen)
        {
            // Don't mark any NPC as met on close - let their intro controllers handle it properly
            // This prevents premature marking when players click Leave before viewing dialogue choices
            // The intro controllers (AndengIntroStarter, CardingIntroStarter, etc.) will handle
            // marking the NPC as met only when dialogue choices are actually viewed
        }

        // Mark as met on open if needed
        if (!hasMet && markFirstMeetOnOpen)
        {
            if (useNPCMeetingKeys)
            {
                string npcKey = GetNPCMeetingKey(entry.id);
                if (NPCDataBridge.Instance)
                    NPCDataBridge.Instance.MarkNPCAsMet(npcKey);
                else
                {
                    PlayerPrefs.SetInt(npcKey, 1);
                    PlayerPrefs.Save();
                }
            }
            else
            {
                string key = string.IsNullOrEmpty(entry.customFirstMeetKey) ? (firstMeetPrefix + entry.id) : entry.customFirstMeetKey;
                PlayerPrefs.SetInt(key, 1);
                PlayerPrefs.Save();
            }
        }
    }

    // Kyla-only temporary parent (per call)
    RectTransform _kylaEffectiveParent;

    static void FullStretch(RectTransform rt)
    {
        if (!rt) return;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.anchoredPosition3D = Vector3.zero;
        rt.localRotation = Quaternion.identity;
    }

    static Transform FindContainer(Transform t)
    {
        // Expect your runtime parent named exactly "IslandUIContainer"
        Transform p = t.parent;
        while (p != null)
        {
            if (p.name == "IslandUIContainer") return p;
            p = p.parent;
        }
        // Fallback: try global find (slower but only once on Awake)
        var go = GameObject.Find("IslandUIContainer");
        return go ? go.transform : null;
    }
}
