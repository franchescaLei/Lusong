using System.Collections;
using TMPro;
using UnityEngine;

/// Shows a single line from DialogueDatabase on a TMP_Text inside the shop prefab.
/// Use for one-way “reaction” lines (Sold/Reject/Bulk).
public class ShopOneLinerUI : MonoBehaviour
{
    [Header("Source")]
    public DialogueDatabase database;      // drag your DialogueDatabase.asset
    public string npcId = "GoodFishmonger";// set per prefab: GoodFishmonger / BadFishmonger / NGO

    [Header("Targets")]
    public TMP_Text text;                  // assign your TMP_Text (or leave null to auto-get on this object)
    public GameObject panelRoot;           // the whole black dialogue box (so we can SetActive)

    [Header("Behavior")]
    public bool randomPick = false;        // pick random if multiple lines exist
    public float autoHideSeconds = 2.5f;   // <=0 means don’t auto-hide

    Coroutine hideCo;

    void Awake()
    {
        if (!text) text = GetComponent<TMP_Text>();
        if (!panelRoot && text) panelRoot = text.transform.parent?.gameObject;
        if (panelRoot) panelRoot.SetActive(false);
    }

    public void ShowKey(string variantKey)
    {
        if (string.IsNullOrEmpty(variantKey) || database == null) return;

        var npc = database.Get(npcId);
        if (npc == null) { Debug.LogWarning($"[ShopOneLinerUI] NPC '{npcId}' not found."); return; }

        var v = npc.variants?.Find(x => x != null && x.key == variantKey);
        if (v == null || v.lines == null || v.lines.Length == 0)
        {
            Debug.LogWarning($"[ShopOneLinerUI] Variant '{variantKey}' not found for '{npcId}'.");
            return;
        }

        string line = randomPick ? v.lines[Random.Range(0, v.lines.Length)] : v.lines[0];
        if (text) text.text = line;
        if (panelRoot) panelRoot.SetActive(true);

        if (autoHideSeconds > 0f)
        {
            if (hideCo != null) StopCoroutine(hideCo);
            hideCo = StartCoroutine(HideAfter(autoHideSeconds));
        }
    }

    public void HideNow()
    {
        if (panelRoot) panelRoot.SetActive(false);
    }

    IEnumerator HideAfter(float s)
    {
        yield return new WaitForSecondsRealtime(s);
        HideNow();
    }
}
