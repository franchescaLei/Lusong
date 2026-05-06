using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Simple typewriter for dialogue lines with a Next button.
/// - While typing: Next finishes the current line instantly.
/// - After a line finishes: Next advances to the next line.
/// - After the last line: shows optionsRoot and hides the Next button.
public class DialogueTyper : MonoBehaviour
{
    [Header("Targets")]
    public TMP_Text dialogueText;     // main body text
    public Button nextButton;         // "Next" button
    public GameObject optionsRoot;    // parent of Option1/Option2/Option3; hidden until finished

    [Header("Typing")]
    [Range(5, 120)] public float charsPerSecond = 35f;

    string[] lines;
    int index;
    bool typing;
    Coroutine co;

    void Awake()
    {
        if (nextButton != null)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(OnNextClicked);
        }
        if (optionsRoot) optionsRoot.SetActive(false);
    }

    public void Play(string[] newLines)
    {
        if (newLines == null || newLines.Length == 0) { Clear(); return; }
        lines = newLines;
        index = 0;
        if (optionsRoot) optionsRoot.SetActive(false);
        if (nextButton) nextButton.gameObject.SetActive(true);
        ShowLine(lines[index], instant: false);
    }

    public void Clear()
    {
        lines = null;
        index = 0;
        typing = false;
        if (co != null) StopCoroutine(co);
        if (dialogueText) dialogueText.text = string.Empty;
        if (nextButton) nextButton.gameObject.SetActive(false);
        if (optionsRoot) optionsRoot.SetActive(false);
    }

    void OnNextClicked()
    {
        if (lines == null || lines.Length == 0) return;

        if (typing)
        {
            FinishInstant();
            return;
        }

        index++;
        if (index >= lines.Length)
        {
            if (optionsRoot) optionsRoot.SetActive(true);
            if (nextButton) nextButton.gameObject.SetActive(false);
            return;
        }
        ShowLine(lines[index], instant: false);
    }

    void ShowLine(string s, bool instant)
    {
        if (!dialogueText) return;
        if (co != null) StopCoroutine(co);

        if (instant)
        {
            dialogueText.text = s;
            typing = false;
        }
        else
        {
            co = StartCoroutine(TypeCo(s));
        }
    }

    IEnumerator TypeCo(string s)
    {
        typing = true;
        dialogueText.text = string.Empty;

        int i = 0;
        float delay = (charsPerSecond <= 0f) ? 0f : (1f / charsPerSecond);
        while (i < s.Length)
        {
            dialogueText.text += s[i++];
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            else yield return null;
        }
        typing = false;
        co = null;
    }

    void FinishInstant()
    {
        if (!typing) return;
        typing = false;
        if (co != null) StopCoroutine(co);
        co = null;
        if (dialogueText && lines != null && index >= 0 && index < lines.Length)
            dialogueText.text = lines[index];
    }
}
