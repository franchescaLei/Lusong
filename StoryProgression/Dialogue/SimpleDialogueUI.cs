using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Minimal dialogue UI that works with DialogueRunner + DialogueDatabase.
/// Extras:
///  - Optional Typewriter + Next
///  - Show reply → return to the SAME options
///  - Disable already-viewed options
///  - Fires OnAllChoicesViewed when every root choice has been viewed
///  - When all options are exhausted, hides Next & options (no auto-close)
///  - Back-compat OpenSimple(...) wrappers
public class SimpleDialogueUI : MonoBehaviour, IDialogueUI
{
    [Header("Identity (for DialogueRunner usage)")]
    [SerializeField] string npcId = "NPC";
    [SerializeField] bool autoStartOnEnable = false;

    [Header("UI References")]
    [SerializeField] TMP_Text bodyText;

    [Header("Response Buttons (fixed 3)")]
    [SerializeField] Button response1Button;
    [SerializeField] TMP_Text response1Label;
    [SerializeField] Button response2Button;
    [SerializeField] TMP_Text response2Label;
    [SerializeField] Button response3Button;
    [SerializeField] TMP_Text response3Label;

    [Header("Header Day/Time (optional)")]
    [SerializeField] TMP_Text headerDayText;
    [SerializeField] TMP_Text headerTimeText;
    [Tooltip("If ON, day/time labels will be refreshed in Update().")]
    [SerializeField] bool liveUpdateDuringOpen = false;

    [Header("Other Buttons")]
    [SerializeField] Button leaveButton;
    [SerializeField] Button settingsButton;
    [SerializeField] Button questsButton;

    // --- Typewriter (optional) ---
    [Header("Typewriter (optional)")]
    [SerializeField] bool enableTypewriter = false;
    [SerializeField, Range(5, 120)] float charsPerSecond = 35f;
    [SerializeField] Button nextButton;                 // hook your "Next" button
    [SerializeField] GameObject optionsRoot;            // parent of Option1/2/3

    // runtime state for DB flow
    Action<DialogueChoice> _onChoice;
    Action _onDone;
    List<DialogueChoice> _choices;
    DialogueChoice _pickedChoice;

    bool _opened = false;
    bool _simpleMode = false; // true when Open_simple() is used (not from DB)

    // typewriter state
    bool _typing;
    string[] _lines;
    int _lineIndex;
    Coroutine _typeCo;
    Action _afterBlockDone; // called after a lines-only block ends (reply) before returning to options

    // —— Intro-loop support ——
    List<DialogueChoice> _rootChoices;   // first set of choices in this block
    bool[] _choiceSeen;                  // which options were viewed
    public event Action OnAllChoicesViewed; // fires when every root choice has been seen

    public string NpcId => npcId;

    void Awake()
    {
        if (leaveButton)
        {
            leaveButton.onClick.RemoveAllListeners();
            leaveButton.onClick.AddListener(Close);
        }

        if (response1Button) response1Button.onClick.AddListener(() => PickIndex(0));
        if (response2Button) response2Button.onClick.AddListener(() => PickIndex(1));
        if (response3Button) response3Button.onClick.AddListener(() => PickIndex(2));

        if (nextButton)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(OnNextClicked);
        }

        if (optionsRoot) optionsRoot.SetActive(false);
        if (nextButton) nextButton.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        _opened = true;

        if (autoStartOnEnable && DialogueRunner.I && !string.IsNullOrEmpty(npcId))
        {
            DialogueRunner.I.StartDialogue(npcId);
        }
    }

    void OnDisable()
    {
        _opened = false;
    }

    void Update()
    {
        if (!_opened || !liveUpdateDuringOpen) return;
        if (headerDayText || headerTimeText)
            GameManager.Instance?.WriteDayClockTo(headerDayText, headerTimeText);
    }

    // ========================= IDialogueUI implementation =========================

    public void Open(
        string[] lines,
        List<DialogueChoice> choices,
        Action<DialogueChoice> onChoice,
        Action onDone)
    {
        _simpleMode = false;
        _onChoice = onChoice;
        _onDone = onDone;
        _choices = choices;
        _pickedChoice = null;

        // reset the intro-loop trackers whenever we get a fresh DB open
        _rootChoices = null;
        _choiceSeen = null;

        if (!enableTypewriter)
        {
            if (bodyText)
                bodyText.text = (lines != null && lines.Length > 0)
                    ? string.Join("\n\n", lines)
                    : string.Empty;

            SetupResponses_DB();
            if (optionsRoot) optionsRoot.SetActive(_choices != null && _choices.Count > 0);
            if (nextButton) nextButton.gameObject.SetActive(false);
            return;
        }

        // TYPEWRITER MODE
        _lines = lines ?? Array.Empty<string>();
        _lineIndex = 0;
        _typing = false;

        if (optionsRoot) optionsRoot.SetActive(false);
        if (nextButton) nextButton.gameObject.SetActive(true);

        PlayCurrentLine();
    }

    // ========================= Public utility (optional non-DB) =========================

    public void Open_simple(string text, string[] responseLabels, Action<int> onPicked, Action onDone = null)
    {
        _simpleMode = true;
        _onDone = onDone;

        if (enableTypewriter)
        {
            _lines = string.IsNullOrEmpty(text) ? Array.Empty<string>() : new[] { text };
            _lineIndex = 0;
            _typing = false;
            if (optionsRoot) optionsRoot.SetActive(false);
            if (nextButton) nextButton.gameObject.SetActive(true);
            PlayCurrentLine();
        }
        else
        {
            if (bodyText) bodyText.text = text ?? string.Empty;
        }

        SetupResponses_Simple(responseLabels, onPicked);
    }

    // Back-compat wrappers so older code keeps compiling
    public void OpenSimple(string text, string[] responseLabels, Action<int> onPicked)
    { Open_simple(text, responseLabels, onPicked, null); }

    public void OpenSimple(string speaker, string line, string[] options, Action<int> onPicked)
    { Open_simple(line, options, onPicked, null); }

    public void OpenSimple(string speaker, string line, string[] options, Action<int> onPicked, Action onDone)
    { Open_simple(line, options, onPicked, onDone); }

    // ========================= Internal: responses =========================

    void SetupResponses_DB()
    {
        // capture the first set of choices for this block
        if (_rootChoices == null && _choices != null && _choices.Count > 0)
        {
            _rootChoices = new List<DialogueChoice>(_choices);
            _choiceSeen = new bool[_rootChoices.Count];
        }

        // Pre-clear all three
        SetButton(response1Button, response1Label, null, null, false);
        SetButton(response2Button, response2Label, null, null, false);
        SetButton(response3Button, response3Label, null, null, false);

        if (_rootChoices == null || _rootChoices.Count == 0) return;

        void Bind(int idx, Button b, TMP_Text t)
        {
            if (idx >= _rootChoices.Count) { SetButton(b, t, null, null, false); return; }
            var choice = _rootChoices[idx];
            SetButton(b, t, choice.text, () => PickIndex(idx), true);
            if (b) b.interactable = (_choiceSeen == null || !_choiceSeen[idx]);
        }

        Bind(0, response1Button, response1Label);
        Bind(1, response2Button, response2Label);
        Bind(2, response3Button, response3Label);
    }

    void SetupResponses_Simple(string[] labels, Action<int> onPicked)
    {
        SetButton(response1Button, response1Label, null, null, false);
        SetButton(response2Button, response2Label, null, null, false);
        SetButton(response3Button, response3Label, null, null, false);

        if (labels == null || labels.Length == 0) return;

        if (labels.Length >= 1)
            SetButton(response1Button, response1Label, labels[0], () => { onPicked?.Invoke(0); Close(); }, true);
        if (labels.Length >= 2)
            SetButton(response2Button, response2Label, labels[1], () => { onPicked?.Invoke(1); Close(); }, true);
        if (labels.Length >= 3)
            SetButton(response3Button, response3Label, labels[2], () => { onPicked?.Invoke(2); Close(); }, true);
    }

    void SetButton(Button b, TMP_Text t, string label, Action onClick, bool show)
    {
        if (!b) return;
        b.onClick.RemoveAllListeners();
        b.gameObject.SetActive(show);
        if (show)
        {
            if (t) t.text = label ?? string.Empty;
            b.onClick.AddListener(() => onClick?.Invoke());
        }
    }

    // —— SAFE picker (no recursion/overflow) ——
    void PickIndex(int i)
    {
        // SFX: dialogue choice button
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("CodexTab");

        if (_rootChoices == null || i < 0 || i >= _rootChoices.Count) return;
        var choice = _rootChoices[i];

        // mark seen
        if (_choiceSeen != null && i < _choiceSeen.Length) _choiceSeen[i] = true;

        // If this choice has reply lines: type them, then come back to remaining options
        if (choice.reply != null && choice.reply.Length > 0)
        {
            ShowLinesOnly(choice.reply, () =>
            {
                if (AllChoicesSeen())
                {
                    ExhaustChoicesVisualOnly(); // NEW: hide Next/Options; no auto-close
                }
                else
                {
                    ShowChoicesOnly();          // return to remaining options
                }
            });
        }
        else
        {
            // No reply => immediately proceed
            if (AllChoicesSeen())
            {
                ExhaustChoicesVisualOnly();     // NEW: hide Next/Options; no auto-close
            }
            else
            {
                ShowChoicesOnly();
            }
        }
    }

    public bool AllChoicesSeen()
    {
        // If no choices were presented, we can't say "all choices seen"
        if (_choiceSeen == null || _choiceSeen.Length == 0) return false;
        
        // Check if all presented choices have been viewed
        for (int j = 0; j < _choiceSeen.Length; j++) 
        {
            if (!_choiceSeen[j]) return false;
        }
        return true;
    }

    void ShowChoicesOnly()
    {
        if (optionsRoot) optionsRoot.SetActive(true);
        if (nextButton) nextButton.gameObject.SetActive(false);
        SetupResponses_DB();
    }

    // NEW: When all options are exhausted, hide Next & options without ending/closing.
    void ExhaustChoicesVisualOnly()
    {
        OnAllChoicesViewed?.Invoke();      // still notify listeners
        if (optionsRoot) optionsRoot.SetActive(false);
        if (nextButton) nextButton.gameObject.SetActive(false);
        // NOTE: intentionally NOT calling _onDone() here.
    }

    // ========================= Close =========================
    public void Close()
    {
        // Simple flow
        if (_simpleMode)
        {
            _onDone?.Invoke();
            Destroy(gameObject);
            return;
        }

        // DB flow
        if (_pickedChoice != null)
            _onChoice?.Invoke(_pickedChoice);

        _onDone?.Invoke();

        // If a proxy exists, let it handle closing; else destroy self.
        var proxy = GetComponent<NpcPanelCloseProxy>();
        if (proxy) proxy.CloseSelf();
        else Destroy(gameObject);
    }

    // ========================= Typewriter helpers =========================

    void PlayCurrentLine()
    {
        if (!bodyText) return;

        if (_typeCo != null) StopCoroutine(_typeCo);
        string s = (_lines != null && _lineIndex >= 0 && _lineIndex < _lines.Length)
            ? _lines[_lineIndex] : string.Empty;

        if (!enableTypewriter || charsPerSecond <= 0f)
        {
            bodyText.text = s;
            _typing = false;
            return;
        }

        _typeCo = StartCoroutine(TypeCo(s));
    }

    System.Collections.IEnumerator TypeCo(string s)
    {
        _typing = true;
        bodyText.text = string.Empty;

        int i = 0;
        float delay = 1f / Mathf.Max(1f, charsPerSecond);
        while (i < s.Length)
        {
            bodyText.text += s[i++];
            yield return new WaitForSecondsRealtime(delay);
        }
        _typing = false;
        _typeCo = null;
    }

    void FinishInstant()
    {
        if (!_typing) return;
        _typing = false;
        if (_typeCo != null) StopCoroutine(_typeCo);
        _typeCo = null;
        if (bodyText && _lines != null && _lineIndex >= 0 && _lineIndex < _lines.Length)
            bodyText.text = _lines[_lineIndex];
    }

    // Show a lines-only block (e.g., a choice reply), then run callback
    void ShowLinesOnly(string[] lines, Action onDone)
    {
        _afterBlockDone = onDone;
        _lines = lines ?? Array.Empty<string>();
        _lineIndex = 0;

        if (optionsRoot) optionsRoot.SetActive(false);
        if (nextButton) nextButton.gameObject.SetActive(true);
        PlayCurrentLine();
    }

    void OnNextClicked()
    {
        // SFX: next button in dialogue
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("CodexTab");

        if (!enableTypewriter) return;

        if (_typing) { FinishInstant(); return; }

        _lineIndex++;
        if (_lines == null || _lineIndex >= _lines.Length)
        {
            // If we were showing a reply block (ShowLinesOnly), run its completion callback
            if (_afterBlockDone != null)
            {
                var cb = _afterBlockDone; _afterBlockDone = null;
                cb.Invoke();
                return;
            }

            // Normal flow: reveal choices now
            SetupResponses_DB();
            if (optionsRoot) optionsRoot.SetActive(_choices != null && _choices.Count > 0);
            if (nextButton) nextButton.gameObject.SetActive(false);
            return;
        }

        PlayCurrentLine();
    }
}
