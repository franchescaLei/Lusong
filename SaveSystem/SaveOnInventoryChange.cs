using System.Collections;
using UnityEngine;

namespace SaveSystem
{
    /// <summary>
    /// Autosaves whenever the global inventory changes, with a small debounce window
    /// to coalesce rapid changes into a single write.
    /// </summary>
    public class SaveOnInventoryChange : MonoBehaviour
    {
        [Tooltip("Autosave debounce time in seconds.")]
        public float debounceSeconds = 0.25f;

        private Coroutine _pending;
        private static bool _manualSaveInProgress = false;

        void OnEnable()
        {
            var global = GlobalInventoryManager.I;
            if (global != null)
                global.onChanged += HandleChanged;
        }

        void OnDisable()
        {
            var global = GlobalInventoryManager.I;
            if (global != null)
                global.onChanged -= HandleChanged;
        }

        void HandleChanged()
        {
            // Skip auto-save if manual save is in progress to prevent conflicts
            if (_manualSaveInProgress)
            {
                Debug.Log("[SaveOnInventoryChange] Skipping auto-save - manual save in progress");
                return;
            }
            
            if (_pending != null) StopCoroutine(_pending);
            _pending = StartCoroutine(DebouncedSave());
        }

        IEnumerator DebouncedSave()
        {
            yield return new WaitForSeconds(debounceSeconds);
            _pending = null;

            var sm = SaveManager.Instance;
            if (sm == null) yield break;

            // Use last used slot if available; fallback to slot 1
            int slot = Mathf.Clamp(sm.LastUsedSlot >= 1 ? sm.LastUsedSlot : 1, 1, sm.maxSaveSlots);
            sm.SaveGame(slot);
        }
        
        /// <summary>
        /// Set manual save flag to prevent auto-save conflicts
        /// </summary>
        public static void SetManualSaveInProgress(bool inProgress)
        {
            _manualSaveInProgress = inProgress;
            Debug.Log($"[SaveOnInventoryChange] Manual save in progress: {inProgress}");
        }
    }
}


