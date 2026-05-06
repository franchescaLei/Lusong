using UnityEngine;
using UnityEngine.UI;

/// Keeps the Next button visible/interactable whenever the dialogue can advance.
/// Works with SimpleDialogueUI or any similar UI; tries common flags via reflection.
/// If nothing is detectable, it defaults to "visible while dialogue UI is active".
[DefaultExecutionOrder(-50)]
public class DialogueNextVisibility : MonoBehaviour
{
    [Header("References")]
    public SimpleDialogueUI dialogueUI;     // drag the SAME dialogue UI used by Kyla
    public Button nextButton;               // the Button component on "Next"
    public GameObject nextRoot;             // optional: the GameObject to show/hide (parent of Next)

    [Header("Options (optional)")]
    [Tooltip("If your options panel is shown, hide Next (typical). Leave null to ignore.")]
    public Transform optionsRoot;           // assign your Options group if you want Next hidden during choices
    public bool hideNextWhenOptionsVisible = true;

    [Tooltip("Polling interval (seconds). 0.1–0.25 is fine.")]
    public float pollSeconds = 0.1f;

    void Reset()
    {
        if (!dialogueUI) dialogueUI = GetComponent<SimpleDialogueUI>();
        if (!nextButton) nextButton = GetComponentInChildren<Button>(true);
        if (!nextRoot && nextButton) nextRoot = nextButton.gameObject;
    }

    void OnEnable()
    {
        CancelInvoke(nameof(Poll));
        InvokeRepeating(nameof(Poll), 0f, Mathf.Max(0.05f, pollSeconds));
    }

    void OnDisable()
    {
        CancelInvoke(nameof(Poll));
    }

    void Poll()
    {
        bool wantVisible = ShouldShowNext();
        Apply(wantVisible);
    }

    bool ShouldShowNext()
    {
        if (!dialogueUI) return false;

        // If an options panel is visible and we want Next hidden in that state, do it.
        if (hideNextWhenOptionsVisible && optionsRoot && optionsRoot.gameObject.activeInHierarchy)
            return false;

        // Try common flags on the dialogue UI via reflection
        // 1) Properties: HasNext, CanAdvance, HasMore
        if (TryGetBoolProp(dialogueUI, "HasNext", out bool b)) return b;
        if (TryGetBoolProp(dialogueUI, "CanAdvance", out b)) return b;
        if (TryGetBoolProp(dialogueUI, "HasMore", out b)) return b;

        // 2) Methods: HasNext(), CanAdvance(), HasMore()
        if (TryCallBool(dialogueUI, "HasNext", out b)) return b;
        if (TryCallBool(dialogueUI, "CanAdvance", out b)) return b;
        if (TryCallBool(dialogueUI, "HasMore", out b)) return b;

        // 3) Ask DialogueRunner if it exposes a check that takes our UI
        var runner = DialogueRunner.I;
        if (runner && TryCallBool(runner, "HasNext", out b, dialogueUI)) return b;

        // Fallback: if the dialogue UI is active in hierarchy, keep Next visible
        return dialogueUI.gameObject.activeInHierarchy;
    }

    void Apply(bool visible)
    {
        if (nextRoot && nextRoot.activeSelf != visible) nextRoot.SetActive(visible);
        if (nextButton) nextButton.interactable = visible;

        // Normalize any parent CanvasGroup that might have been flipped by other scripts
        if (visible && nextButton)
        {
            var cg = nextButton.GetComponentInParent<CanvasGroup>(true);
            if (cg)
            {
                cg.alpha = 1f;
                cg.interactable = true;
                cg.blocksRaycasts = true;
            }
        }
    }

    // ---------- Reflection helpers ----------
    static bool TryGetBoolProp(object obj, string prop, out bool value)
    {
        value = false;
        var t = obj.GetType();
        var p = t.GetProperty(prop, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (p != null && p.PropertyType == typeof(bool))
        {
            value = (bool)p.GetValue(obj);
            return true;
        }
        return false;
    }

    static bool TryCallBool(object obj, string method, out bool value, params object[] args)
    {
        value = false;
        var t = obj.GetType();
        var m = t.GetMethod(method, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (m != null && m.ReturnType == typeof(bool))
        {
            value = (bool)m.Invoke(obj, args);
            return true;
        }
        return false;
    }
}
