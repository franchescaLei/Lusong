using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class LoadingSceneManager : MonoBehaviour
{
    [Header("Loading UI")]
    public Image backgroundImage;
    public Slider loadingBar;
    public TextMeshProUGUI loadingText;
    public TextMeshProUGUI progressText;
    
    [Header("Background Images")]
    public Sprite[] backgroundImages;
    public bool randomizeBackground = true;
    
    [Header("Loading Settings")]
    public float minLoadingTime = 2f;
    public float fadeInTime = 1f;
    public float fadeOutTime = 1f;
    
    [Header("Loading Text Options")]
    public string[] loadingMessages = {
        "Loading the ocean...",
        "Preparing your boat...",
        "Setting up the environment...",
        "Loading fish data...",
        "Preparing the adventure..."
    };
    
    [Header("Loading Tips")]
    public string[] loadingTips = {
        // Republic Act Educational Tips
        "⚖️ Under Republic Act No. 8550 — using dynamite or cyanide for fishing is illegal and punishable by imprisonment.",
        "♻️ Republic Act No. 9003 encourages waste segregation and recycling — every piece of trash you dispose of properly keeps our seas clean.",
        "🌊 Republic Act No. 9275, the Clean Water Act, protects rivers and oceans from pollution — clean water on land means cleaner seas.",
        "🐋 Republic Act No. 9147 makes it illegal to catch, sell, or harm endangered marine species.",
        "🏝️ Through Republic Act No. 7586, over 200 marine protected areas were created — safe zones where fish can thrive again.",
        "🏭 Republic Act No. 9275 also regulates industrial waste — pollution dumped inland still reaches the sea.",
        "🐟 Republic Act No. 8550, the Fisheries Code, promotes sustainable fishing — respect the sea that feeds us.",
        "🗑️ Plastic never truly disappears — under R.A. 9003, proper disposal and reduction are every citizen's duty.",
        "🪸 Coral reefs take years to grow but seconds to destroy — R.A. 8550 bans activities that damage them.",
        "🌿 Mangroves protect coastal communities from floods — R.A. 8550 and R.A. 7586 safeguard them as critical habitats.",
        
        // Lusong NPC Lore & In-Game Facts
        "🐟 Mang Kulas buys mutated and juvenile fish at high prices — but at what cost to the sea?",
        "💀 Kulas secretly sells cyanide and dynamite to desperate fishers. Easy money, heavy guilt.",
        "✨ Andeng runs an honest stall. She buys clean, healthy fish and pays fair prices.",
        "🎣 Andeng promotes traditional tools like bubo and bungsod — eco-friendly fishing the Filipino way.",
        "⚙️ Carding's cheap engines pollute the waters — sometimes the lowest price hides the highest cost.",
        "🕸️ Carding also sells Pinong Lambat, illegal fine nets that wipe out small fish.",
        "🌱 Jopay the shipwright offers eco-safe engines and legal nets. She believes fishing can still be sustainable.",
        "👴 Apo Daluyong knows the old ways of the sea — listen closely; his stories hide deeper truths.",
        "🔬 Prof. Anton studies mutated fish and dreams of a cleaner ocean. He warns: \"Nature remembers.\"",
        "💙 Kyla, the NGO worker, believes one fisher's change can ripple across the entire ocean.",
        
        // Gameplay Tips & Messages
        "⚓ In Lusong, your actions have consequences. Sail with conscience, fisher.",
        "🌊 Every fish you catch and every piece of trash you throw affects the sea's future.",
        "💰 Greed fills your pockets, but it poisons the ocean.",
        "🤝 Choose your buyers wisely — not all pesos are worth earning.",
        "✨ Keeping pollution below 15% makes the sea shimmer with life again.",
        "🗑️ Collect trash to reduce pollution and earn Kyla's respect.",
        "🛢️ Watch out for oil spills — they spread fast and kill faster.",
        "🐉 The Bakunawa stirs when the ocean suffers. Keep it sleeping.",
        "🐟 The cleaner the sea, the richer your catch.",
        "🌿 Tradition and care will always outlast profit and waste.",
        "⚓ Sail ethically, fisher. The sea remembers everything."
    };
    
    [Header("Tip Display Settings")]
    public bool showRandomTips = true;
    public float tipChangeInterval = 2f;
    public TextMeshProUGUI tipText; // Optional separate text for tips
    
    private Coroutine tipCoroutine;
    
    [Header("Debug")]
    public bool enableDebugLogs = true;
    
    private string targetSceneName;
    private AsyncOperation loadingOperation;
    private bool isLoadingComplete = false;
    private bool hasStartedFadeOut = false;
    
    void Start()
    {
        Debug.Log($"[LoadingSceneManager] Start() called - GameLoadRequest.SelectedSlot: {GameLoadRequest.SelectedSlot}, GameLoadRequest.TargetScene: {GameLoadRequest.TargetScene}");
        
        // Get target scene from GameLoadRequest or use default
        targetSceneName = GetTargetSceneName();
        
        if (enableDebugLogs)
            Debug.Log($"[LoadingSceneManager] Starting load to: {targetSceneName}");
        
        // Setup UI
        SetupLoadingUI();
        
        // Start tip cycling if enabled
        if (showRandomTips && loadingTips.Length > 0)
        {
            tipCoroutine = StartCoroutine(CycleThroughTips());
        }
        
        // Start loading process
        Debug.Log($"[LoadingSceneManager] Starting LoadTargetScene coroutine");
        StartCoroutine(LoadTargetScene());
    }
    
    private string GetTargetSceneName()
    {
        // Check if we have a specific scene to load
        if (!string.IsNullOrEmpty(GameLoadRequest.TargetScene))
        {
            return GameLoadRequest.TargetScene;
        }
        
        // Default to MainScene
        return "MainScene";
    }
    
    private void SetupLoadingUI()
    {
        // Set random background if available
        if (backgroundImages != null && backgroundImages.Length > 0)
        {
            if (randomizeBackground)
            {
                int randomIndex = Random.Range(0, backgroundImages.Length);
                backgroundImage.sprite = backgroundImages[randomIndex];
            }
            else
            {
                backgroundImage.sprite = backgroundImages[0];
            }
        }
        
        // Initialize loading bar
        if (loadingBar != null)
        {
            loadingBar.value = 0f;
        }
        
        // Set initial loading text
        if (loadingText != null && loadingMessages.Length > 0)
        {
            loadingText.text = loadingMessages[0];
        }
        
        // Set initial tip if available
        if (tipText != null && loadingTips.Length > 0)
        {
            tipText.text = loadingTips[Random.Range(0, loadingTips.Length)];
        }
        
        // Start with fade in
        StartCoroutine(FadeIn());
    }
    
    private IEnumerator FadeIn()
    {
        if (enableDebugLogs)
            Debug.Log("[LoadingSceneManager] Starting fade in");
        
        // Start with alpha 0
        SetCanvasAlpha(0f);
        
        float elapsed = 0f;
        while (elapsed < fadeInTime)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInTime);
            SetCanvasAlpha(alpha);
            yield return null;
        }
        
        SetCanvasAlpha(1f);
        
        if (enableDebugLogs)
            Debug.Log("[LoadingSceneManager] Fade in complete");
    }
    
    private IEnumerator FadeOut()
    {
        if (enableDebugLogs)
            Debug.Log("[LoadingSceneManager] Starting fade out");
        
        float elapsed = 0f;
        float startAlpha = GetCanvasAlpha();
        
        while (elapsed < fadeOutTime)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(startAlpha, 0f, elapsed / fadeOutTime);
            SetCanvasAlpha(alpha);
            yield return null;
        }
        
        SetCanvasAlpha(0f);
        
        if (enableDebugLogs)
            Debug.Log("[LoadingSceneManager] Fade out complete");
    }
    
    private IEnumerator CycleThroughTips()
    {
        if (tipText == null || loadingTips.Length == 0) yield break;
        
        while (true)
        {
            yield return new WaitForSeconds(tipChangeInterval);
            
            // Select a random tip (avoid repeating the same tip)
            string currentTip = tipText.text;
            string newTip;
            int attempts = 0;
            
            do
            {
                newTip = loadingTips[Random.Range(0, loadingTips.Length)];
                attempts++;
            } 
            while (newTip == currentTip && attempts < 10); // Prevent infinite loop
            
            // Fade out current tip
            float fadeTime = 0.3f;
            float elapsed = 0f;
            Color originalColor = tipText.color;
            
            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeTime);
                tipText.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
                yield return null;
            }
            
            // Change tip text
            tipText.text = newTip;
            
            // Fade in new tip
            elapsed = 0f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(0f, 1f, elapsed / fadeTime);
                tipText.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
                yield return null;
            }
            
            tipText.color = originalColor;
        }
    }
    
    private IEnumerator LoadTargetScene()
    {
        Debug.Log($"[LoadingSceneManager] LoadTargetScene() called - targetSceneName: {targetSceneName}, GameLoadRequest.SelectedSlot: {GameLoadRequest.SelectedSlot}");
        
        float startTime = Time.time;
        
        // Start async loading
        Debug.Log($"[LoadingSceneManager] Starting async load of scene: {targetSceneName}");
        loadingOperation = SceneManager.LoadSceneAsync(targetSceneName);
        loadingOperation.allowSceneActivation = false;
        Debug.Log($"[LoadingSceneManager] Scene loading operation started, allowSceneActivation set to false");
        
        // Update loading progress
        while (!loadingOperation.isDone)
        {
            float progress = Mathf.Clamp01(loadingOperation.progress / 0.9f);
            
            // Update UI
            UpdateLoadingUI(progress);
            
            // Check if loading is complete
            if (loadingOperation.progress >= 0.9f)
            {
                isLoadingComplete = true;
                
                // Ensure minimum loading time
                float elapsedTime = Time.time - startTime;
                if (elapsedTime < minLoadingTime)
                {
                    yield return new WaitForSeconds(minLoadingTime - elapsedTime);
                }
                
                break;
            }
            
            yield return null;
        }
        
        // Start fade out and scene transition
        if (!hasStartedFadeOut)
        {
            hasStartedFadeOut = true;
            
            // Stop tip cycling
            if (tipCoroutine != null)
            {
                StopCoroutine(tipCoroutine);
                tipCoroutine = null;
            }
            
            yield return StartCoroutine(FadeOut());
            
            // Activate the loaded scene
            Debug.Log($"[LoadingSceneManager] Activating scene: {targetSceneName}");
            Debug.Log($"[LoadingSceneManager] GameLoadRequest values before scene activation - SelectedSlot: {GameLoadRequest.SelectedSlot}, LoadSaveOnStart: {GameLoadRequest.LoadSaveOnStart}, TargetScene: {GameLoadRequest.TargetScene}");
            loadingOperation.allowSceneActivation = true;
        }
    }
    
    private void UpdateLoadingUI(float progress)
    {
        // Update loading bar
        if (loadingBar != null)
        {
            loadingBar.value = progress;
        }
        
        // Update progress text
        if (progressText != null)
        {
            progressText.text = $"{Mathf.RoundToInt(progress * 100)}%";
        }
        
        // Update loading message based on progress
        if (loadingText != null && loadingMessages.Length > 0)
        {
            int messageIndex = Mathf.FloorToInt(progress * loadingMessages.Length);
            messageIndex = Mathf.Clamp(messageIndex, 0, loadingMessages.Length - 1);
            loadingText.text = loadingMessages[messageIndex];
        }
    }
    
    private void SetCanvasAlpha(float alpha)
    {
        CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        
        canvasGroup.alpha = alpha;
    }
    
    private float GetCanvasAlpha()
    {
        CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
        return canvasGroup != null ? canvasGroup.alpha : 1f;
    }
    
    // Public method to manually trigger loading (useful for testing)
    [ContextMenu("Test Loading")]
    public void TestLoading()
    {
        if (Application.isPlaying)
        {
            StartCoroutine(LoadTargetScene());
        }
    }
    
    // Public method to show a random tip
    [ContextMenu("Show Random Tip")]
    public void ShowRandomTip()
    {
        if (tipText != null && loadingTips.Length > 0)
        {
            tipText.text = loadingTips[Random.Range(0, loadingTips.Length)];
        }
    }
    
    // Public method to get a random tip text
    public string GetRandomTip()
    {
        if (loadingTips.Length > 0)
        {
            return loadingTips[Random.Range(0, loadingTips.Length)];
        }
        return "";
    }
}
