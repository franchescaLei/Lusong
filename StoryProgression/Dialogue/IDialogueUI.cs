using System;
using System.Collections.Generic;

public interface IDialogueUI
{
    /// <summary>
    /// Show the dialogue lines (in order). If choices != null and has items,
    /// present them after the lines and return the selected choice via onChoice.
    /// Call onDone when everything finishes (including choice reply, if any).
    /// </summary>
    void Open(
        string[] lines,
        List<DialogueChoice> choices,
        Action<DialogueChoice> onChoice,
        Action onDone
    );
}
