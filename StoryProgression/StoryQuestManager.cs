using UnityEngine;

public class StoryQuestManager : MonoBehaviour
{
    public static StoryQuestManager Instance;

    [Header("Dialogue Popup (Simple mode only)")]
    public SimpleDialogueUI dialogueUIPrefab;   // autoStartOnEnable = OFF

    [Header("Bakunawa Thresholds")]
    [Range(0, 100)] public float warnThreshold1 = 70f;
    [Range(0, 100)] public float warnThreshold2 = 90f;
    [Range(0, 100)] public float killThreshold = 100f;
    public GameObject bakunawaPrefab;
    public Transform bakunawaSpawnPoint;
    public AudioClip bakunawaRoar;

    [Header("Serpent Quest")]
    public string serpentQuestId = "WhenTheSerpentWakes";
    public int zeroDaysRequired = 3;

    bool warned70, warned90, killedAt100;
    int lastDayChecked = -999;
    int zeroPollutionStreakDays = 0;
    SimpleDialogueUI activeDialogue;

    void Awake()
    {
        if (Instance != this && Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (!gm) return;

        float p = gm.pollutionLevel;

        // 70/90/100 gates
        if (!warned70 && p >= warnThreshold1 && p < warnThreshold2) { warned70 = true; TriggerBakunawaWarning(firstTime: true); }
        if (!warned90 && p >= warnThreshold2 && p < killThreshold) { warned90 = true; TriggerBakunawaLastWarning(); }
        if (!killedAt100 && p >= killThreshold) { killedAt100 = true; TriggerBakunawaKill(); }

        // Serpent quest
        var qm = QuestManager.Instance;
        if (qm != null && !string.IsNullOrEmpty(serpentQuestId))
        {
            int stage = qm.GetStage(serpentQuestId);

            if (stage < 1 && p <= 15f) { qm.SetStage(serpentQuestId, 1); zeroPollutionStreakDays = 1; lastDayChecked = gm.currentDay; }

            if (gm.currentDay != lastDayChecked)
            {
                lastDayChecked = gm.currentDay;
                zeroPollutionStreakDays = (p <= 15f) ? Mathf.Max(1, zeroPollutionStreakDays + 1) : 0;
                if (stage == 1 && zeroPollutionStreakDays >= zeroDaysRequired) qm.SetStage(serpentQuestId, 2);
            }
        }
    }

    // ---------- Bakunawa events ----------
    void TriggerBakunawaWarning(bool firstTime)
    {
        if (bakunawaPrefab && bakunawaSpawnPoint) Instantiate(bakunawaPrefab, bakunawaSpawnPoint.position, bakunawaSpawnPoint.rotation);
        if (bakunawaRoar && Camera.main) AudioSource.PlayClipAtPoint(bakunawaRoar, Camera.main.transform.position);

        ShowDialogue("Bakunawa",
            firstTime ? "The sea grows heavy with your neglect." : "Again the waters darken.",
            System.Array.Empty<string>(),
            _ => ShowDialogue("Bakunawa", "Mend what you have broken… or face the deep.", System.Array.Empty<string>(), null));
    }

    void TriggerBakunawaLastWarning()
    {
        if (bakunawaPrefab && bakunawaSpawnPoint) Instantiate(bakunawaPrefab, bakunawaSpawnPoint.position, bakunawaSpawnPoint.rotation);
        if (bakunawaRoar && Camera.main) AudioSource.PlayClipAtPoint(bakunawaRoar, Camera.main.transform.position);
        ShowDialogue("Bakunawa", "This is your last warning. Cleanse the water… or be swallowed.", System.Array.Empty<string>(), null);
    }

    void TriggerBakunawaKill()
    {
        if (bakunawaPrefab && bakunawaSpawnPoint) Instantiate(bakunawaPrefab, bakunawaSpawnPoint.position, bakunawaSpawnPoint.rotation);
        if (bakunawaRoar && Camera.main) AudioSource.PlayClipAtPoint(bakunawaRoar, Camera.main.transform.position);
        ShowDialogue("Bakunawa", "The sea answers your harm.", System.Array.Empty<string>(), _ =>
        {
            var gm = GameManager.Instance;
            if (gm) 
            { 
                // Use the proper death system instead of manually showing death screen
                gm.PlayerDied();
            }
        });
    }

    // ---------- Simple popup dialogue (no DB) ----------
    void ShowDialogue(string speaker, string line, string[] options, System.Action<int> onFinished)
    {
        if (!dialogueUIPrefab) { Debug.LogError("[StoryQuestManager] dialogueUIPrefab missing"); return; }
        if (GameManager.Instance) GameManager.Instance.EnterStoryMode();

        Transform parent = (GameManager.Instance && GameManager.Instance.uiParent)
            ? GameManager.Instance.uiParent
#if UNITY_2023_1_OR_NEWER
            : (FindFirstObjectByType<Canvas>(FindObjectsInactive.Include)?.transform);
#else
            : (FindObjectOfType<Canvas>(true)?.transform);
#endif
        if (!parent) parent = transform;

        activeDialogue = Instantiate(dialogueUIPrefab, parent);
        ResetLocalTRS(activeDialogue.transform);

        activeDialogue.OpenSimple(speaker, line, options, choice =>
        {
            if (activeDialogue) Destroy(activeDialogue.gameObject);
            activeDialogue = null;

            if (onFinished == null && GameManager.Instance) GameManager.Instance.ExitStoryMode();
            onFinished?.Invoke(choice);
        });
    }

    static void ResetLocalTRS(Transform t)
    {
        if (!t) return;
        t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; t.localScale = Vector3.one;
        if (t is RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            rt.anchoredPosition3D = Vector3.zero;
        }
    }

    void OnValidate()
    {
        warnThreshold1 = Mathf.Clamp(warnThreshold1, 0, 100);
        warnThreshold2 = Mathf.Clamp(warnThreshold2, warnThreshold1, 100);
        killThreshold = Mathf.Clamp(killThreshold, warnThreshold2, 100);
        zeroDaysRequired = Mathf.Max(1, zeroDaysRequired);
    }
}
