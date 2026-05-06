using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class QuestActivePanelUI : MonoBehaviour
{
	[Header("UI")]
	[SerializeField] RectTransform panel;
	[SerializeField] CanvasGroup canvasGroup;            // whole panel (optional)
	[SerializeField] CanvasGroup contentCanvasGroup;     // fades/blocks only the content (arrow stays visible)
	[SerializeField] Button toggleArrowButton;
	[SerializeField] Text questTitleText;           // legacy UGUI Text (optional)
	[SerializeField] Text questObjectivesText;      // legacy UGUI Text (optional)
	[SerializeField] TMP_Text questTitleTMP;        // TMP (preferred)
	[SerializeField] TMP_Text questObjectivesTMP;   // TMP (preferred)
	[SerializeField] float slideDuration = 0.3f;

	[Header("Slide Positions")]
	[SerializeField] float openX = 20f;
	[SerializeField] float closedOffset = 40f;      // fallback if arrow control isn't available

	[Header("Arrow")]
	[SerializeField] RectTransform arrowIcon;
	[Tooltip("Desired screen-space X (from left) where the arrow should sit when closed.")]
	[SerializeField] float arrowClosedScreenX = 20f;
	[Tooltip("Arrow local X relative to the panel when open (e.g., just outside the content)")]
	[SerializeField] float arrowOpenLocalX = 0f;

	[SerializeField] List<QuestEntry> questEntries = new List<QuestEntry>();
	readonly Dictionary<string, QuestEntry> entriesById = new Dictionary<string, QuestEntry>();

	public static QuestActivePanelUI Instance { get; private set; }

	string activeQuestId = "";
	bool isOpen = true;
	float closedX;
	
	[Header("State Persistence")]
	[SerializeField] string prefsKeyPanelState = "QuestPanelOpen";

	[System.Serializable]
	public class QuestEntry
	{
		public string questId;
		public string displayTitle;
		[TextArea] public string[] objectives;
		public int completedStage = 999;
	}

	void Awake()
	{
		Instance = this;
		if (!panel) panel = (RectTransform)transform;
		if (!canvasGroup) canvasGroup = GetComponent<CanvasGroup>();
		if (toggleArrowButton) toggleArrowButton.onClick.AddListener(Toggle);
		entriesById.Clear();
		foreach (var e in questEntries)
			if (e != null && !string.IsNullOrEmpty(e.questId) && !entriesById.ContainsKey(e.questId))
				entriesById.Add(e.questId, e);
	}

	void OnEnable()
	{
		var qm = QuestManager.Instance;
		if (qm != null) qm.OnAnyQuestChanged += HandleQuestChanged;

		closedX = ComputeClosedX();

		// Always refresh from current slot's saved active quest
		RefreshFromSlot();

		// Load saved panel state
		LoadPanelState();

		// Apply the loaded state
		ApplyPanelState();
	}

	void RefreshFromSlot()
	{
		activeQuestId = QuestProgressTracker.GetString("ActiveQuestId", "");
		if (string.IsNullOrEmpty(activeQuestId))
			ShowDefaultStartupObjectives();
		else
			RefreshUI();
	}

	void OnDisable()
	{
		// Save panel state before disabling
		SavePanelState();
		
		var qm = QuestManager.Instance;
		if (qm != null) qm.OnAnyQuestChanged -= HandleQuestChanged;
	}

	void HandleQuestChanged()
	{
		if (!string.IsNullOrEmpty(activeQuestId)) RefreshUI();
	}

	public void SetActiveQuest(string questId)
	{
		activeQuestId = questId ?? "";
		QuestProgressTracker.SetString("ActiveQuestId", activeQuestId);
		RefreshUI();
		if (!isOpen) Toggle();
	}

	// Public method to refresh from current slot (call this after load game)
	public void RefreshFromCurrentSlot()
	{
		RefreshFromSlot();
	}

	void Toggle()
	{
		StopAllCoroutines();
		// Recompute in case layout changed
		closedX = ComputeClosedX();
		float targetX = isOpen ? closedX : openX;
		float targetA = isOpen ? 0f : 1f;
		StartCoroutine(Slide(targetX, targetA, !isOpen));
		
		// Save state after toggle
		SavePanelState();
	}

	IEnumerator Slide(float targetX, float targetAlpha, bool nextOpen)
	{
		isOpen = nextOpen;
		float startX = panel.anchoredPosition.x;
		float startA = GetContentAlpha();
		float t = 0f;

		SetContentInteractable(false);
		if (toggleArrowButton) toggleArrowButton.interactable = false;
		FlipArrow(nextOpen);

		while (t < slideDuration)
		{
			t += Time.unscaledDeltaTime;
			float u = Mathf.Clamp01(t / slideDuration);
			float x = Mathf.Lerp(startX, targetX, u);
			float a = Mathf.Lerp(startA, targetAlpha, u);
			SetPanelX(x);
			SetContentAlpha(a);
			yield return null;
		}

		SetPanelX(targetX);
		SetContentAlpha(targetAlpha);
		SetContentInteractable(nextOpen);
		if (toggleArrowButton) toggleArrowButton.interactable = true;

		// Snap arrow position depending on state
		if (nextOpen) SetArrowLocalX(arrowOpenLocalX);
	}

	float ComputeClosedX()
	{
		if (arrowIcon)
		{
			// panelX + arrowLocalX = desired screen X
			return arrowClosedScreenX - arrowIcon.anchoredPosition.x;
		}
		// Fallback: use panel width and closedOffset
		var width = panel ? panel.rect.width : 400f;
		return -width + closedOffset;
	}

	void SetArrowLocalX(float localX)
	{
		if (!arrowIcon) return;
		var p = arrowIcon.anchoredPosition;
		p.x = localX;
		arrowIcon.anchoredPosition = p;
	}

	float GetContentAlpha()
	{
		var cg = contentCanvasGroup ? contentCanvasGroup : canvasGroup;
		return cg ? cg.alpha : 1f;
	}

	void SetContentAlpha(float a)
	{
		var cg = contentCanvasGroup ? contentCanvasGroup : canvasGroup;
		if (cg) cg.alpha = a;
	}

	void SetPanelX(float x)
	{
		if (!panel) return;
		var p = panel.anchoredPosition;
		p.x = x;
		panel.anchoredPosition = p;
	}

	void SetContentInteractable(bool enabled)
	{
		var cg = contentCanvasGroup ? contentCanvasGroup : canvasGroup;
		if (cg)
		{
			cg.blocksRaycasts = enabled;
			cg.interactable = enabled;
		}
	}

	void FlipArrow(bool left)
	{
		if (!arrowIcon) return;
		arrowIcon.localEulerAngles = new Vector3(0f, 0f, left ? 0f : 180f);
	}

	void SetTitle(string text)
	{
		if (questTitleTMP) questTitleTMP.text = text;
		else if (questTitleText) questTitleText.text = text;
	}

	void SetObjectives(string text)
	{
		if (questObjectivesTMP) questObjectivesTMP.text = text;
		else if (questObjectivesText) questObjectivesText.text = text;
	}

	void ShowDefaultStartupObjectives()
	{
		SetTitle("Seek answers");
		SetObjectives("- Dock to the nearest island.\n- Talk to the island mayor.");
	}

	void RefreshUI()
	{
		var qm = QuestManager.Instance;
		if (qm == null || string.IsNullOrEmpty(activeQuestId))
		{
			ShowDefaultStartupObjectives();
			return;
		}

		string title = qm.GetDisplayName(activeQuestId);
		QuestEntry entry;
		if (entriesById.TryGetValue(activeQuestId, out entry) && !string.IsNullOrEmpty(entry.displayTitle))
			title = entry.displayTitle;
		SetTitle(title);

		var lines = new List<string>();
		if (entry != null && entry.objectives != null)
		{
			for (int i = 0; i < entry.objectives.Length; i++)
				if (!string.IsNullOrEmpty(entry.objectives[i])) lines.Add("- " + entry.objectives[i]);
		}
		else
		{
			lines.Add("- Objectives updating...");
		}

		int stage = qm.GetStage(activeQuestId);

		int completionThreshold = int.MaxValue;
		if (entry != null && entry.completedStage != 999)
			completionThreshold = entry.completedStage;
		else
		{
			var def = qm.questDefinitions != null ? qm.questDefinitions.Find(d => d != null && d.id == activeQuestId) : null;
			if (def != null) completionThreshold = Mathf.Max(0, def.maxStage);
		}

		if (stage >= completionThreshold)
			lines.Add("[Complete]");

		SetObjectives(string.Join("\n", lines.ToArray()));
	}

	// =============== State Persistence Methods ===============

	/// <summary>
	/// Load the saved panel state from PlayerPrefs
	/// </summary>
	void LoadPanelState()
	{
		// Default to open state if no saved state exists
		isOpen = QuestProgressTracker.GetBool(prefsKeyPanelState, true);
	}

	/// <summary>
	/// Save the current panel state to PlayerPrefs
	/// </summary>
	void SavePanelState()
	{
		QuestProgressTracker.SetBool(prefsKeyPanelState, isOpen);
	}

	/// <summary>
	/// Apply the loaded panel state without animation
	/// </summary>
	void ApplyPanelState()
	{
		if (isOpen)
		{
			SetPanelX(openX);
			SetArrowLocalX(arrowOpenLocalX);
			SetContentInteractable(true);
			FlipArrow(true);
			SetContentAlpha(1f);
		}
		else
		{
			SetPanelX(closedX);
			SetArrowLocalX(arrowClosedScreenX - panel.anchoredPosition.x);
			SetContentInteractable(false);
			FlipArrow(false);
			SetContentAlpha(0f);
		}
	}
}
