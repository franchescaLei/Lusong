using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

/// <summary>
/// Bulletproof quit game button script that never gets destroyed
/// Attach this to your quit button GameObject
/// </summary>
public class QuitGameButton : MonoBehaviour
{
    [Header("Quit Button Settings")]
    [SerializeField] private Button quitButton;
    [SerializeField] private Key quitKey = Key.Escape;
    [SerializeField] private bool enableKeyboardQuit = true;
    
    void Awake()
    {
        // Make this GameObject persistent across scene changes
        DontDestroyOnLoad(gameObject);
        
        // If no button assigned, try to find it on this GameObject
        if (quitButton == null)
        {
            quitButton = GetComponent<Button>();
        }
        
        // If still no button, try to find it in children
        if (quitButton == null)
        {
            quitButton = GetComponentInChildren<Button>();
        }
    }
    
    void Start()
    {
        // Set up the quit button
        SetupQuitButton();
        
        Debug.Log("[QuitGameButton] Quit game button initialized and persistent");
    }
    
    void Update()
    {
        // Handle keyboard quit using new Input System
        if (enableKeyboardQuit && Keyboard.current != null && Keyboard.current[quitKey].wasPressedThisFrame)
        {
            Debug.Log($"[QuitGameButton] Quit key ({quitKey}) pressed");
            QuitGame();
        }
    }
    
    void SetupQuitButton()
    {
        if (quitButton != null)
        {
            // Remove any existing listeners first
            quitButton.onClick.RemoveAllListeners();
            
            // Add our quit function
            quitButton.onClick.AddListener(QuitGame);
            
            Debug.Log("[QuitGameButton] Quit button listener added");
        }
        else
        {
            Debug.LogWarning("[QuitGameButton] No quit button found! Make sure to assign a Button component.");
        }
    }
    
    /// <summary>
    /// Quits the game - works in both editor and builds
    /// </summary>
    public void QuitGame()
    {
        Debug.Log("[QuitGameButton] Quit game requested");
        
        #if UNITY_EDITOR
            // In editor, stop playing
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            // In build, quit the application
            Application.Quit();
        #endif
    }
    
    /// <summary>
    /// Manually trigger quit (can be called from other scripts)
    /// </summary>
    [ContextMenu("Quit Game Now")]
    public void ForceQuitGame()
    {
        Debug.Log("[QuitGameButton] Force quit game called");
        QuitGame();
    }
    
    /// <summary>
    /// Reassign button reference (useful after scene changes)
    /// </summary>
    [ContextMenu("Reassign Button")]
    public void ReassignButton()
    {
        Debug.Log("[QuitGameButton] Reassigning quit button...");
        SetupQuitButton();
    }
}
