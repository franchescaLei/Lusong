using UnityEngine;

/// <summary>
/// Example script showing how to customize loading tips
/// </summary>
public class LoadingTipsExample : MonoBehaviour
{
    [Header("Custom Tips Examples")]
    public string[] customTips = {
        "⚖️ Under Republic Act No. 8550 — using dynamite or cyanide for fishing is illegal and punishable by imprisonment.",
        "♻️ Republic Act No. 9003 encourages waste segregation and recycling — every piece of trash you dispose of properly keeps our seas clean.",
        "🌊 Republic Act No. 9275, the Clean Water Act, protects rivers and oceans from pollution — clean water on land means cleaner seas.",
        "🐋 Republic Act No. 9147 makes it illegal to catch, sell, or harm endangered marine species.",
        "🏝️ Through Republic Act No. 7586, over 200 marine protected areas were created — safe zones where fish can thrive again.",
        "🐟 Mang Kulas buys mutated and juvenile fish at high prices — but at what cost to the sea?",
        "✨ Andeng runs an honest stall. She buys clean, healthy fish and pays fair prices.",
        "🎣 Andeng promotes traditional tools like bubo and bungsod — eco-friendly fishing the Filipino way.",
        "⚓ In Lusong, your actions have consequences. Sail with conscience, fisher.",
        "🌊 Every fish you catch and every piece of trash you throw affects the sea's future."
    };
    
    [Header("Tip Categories")]
    public string[] republicActTips = {
        "⚖️ Under Republic Act No. 8550 — using dynamite or cyanide for fishing is illegal and punishable by imprisonment.",
        "♻️ Republic Act No. 9003 encourages waste segregation and recycling — every piece of trash you dispose of properly keeps our seas clean.",
        "🌊 Republic Act No. 9275, the Clean Water Act, protects rivers and oceans from pollution — clean water on land means cleaner seas.",
        "🐋 Republic Act No. 9147 makes it illegal to catch, sell, or harm endangered marine species."
    };
    
    public string[] npcLoreTips = {
        "🐟 Mang Kulas buys mutated and juvenile fish at high prices — but at what cost to the sea?",
        "✨ Andeng runs an honest stall. She buys clean, healthy fish and pays fair prices.",
        "🎣 Andeng promotes traditional tools like bubo and bungsod — eco-friendly fishing the Filipino way.",
        "👴 Apo Daluyong knows the old ways of the sea — listen closely; his stories hide deeper truths."
    };
    
    public string[] gameplayEthicsTips = {
        "⚓ In Lusong, your actions have consequences. Sail with conscience, fisher.",
        "🌊 Every fish you catch and every piece of trash you throw affects the sea's future.",
        "💰 Greed fills your pockets, but it poisons the ocean.",
        "🤝 Choose your buyers wisely — not all pesos are worth earning."
    };
    
    /// <summary>
    /// Example: Add custom tips to LoadingSceneManager
    /// </summary>
    [ContextMenu("Add Custom Tips to Loading Manager")]
    public void AddCustomTipsToLoadingManager()
    {
        var loadingManager = FindObjectOfType<LoadingSceneManager>();
        if (loadingManager != null)
        {
            // This would require modifying the LoadingSceneManager to accept external tips
            Debug.Log("LoadingSceneManager found! You can manually add these tips to the Loading Tips array in the inspector.");
            Debug.Log("Custom tips available: " + customTips.Length);
        }
        else
        {
            Debug.LogWarning("LoadingSceneManager not found in scene!");
        }
    }
    
    /// <summary>
    /// Example: Get a random tip from a specific category
    /// </summary>
    public string GetRandomTipFromCategory(string category)
    {
        switch (category.ToLower())
        {
            case "republicact":
            case "laws":
                return republicActTips[Random.Range(0, republicActTips.Length)];
            case "npclore":
            case "characters":
                return npcLoreTips[Random.Range(0, npcLoreTips.Length)];
            case "ethics":
            case "gameplay":
                return gameplayEthicsTips[Random.Range(0, gameplayEthicsTips.Length)];
            default:
                return customTips[Random.Range(0, customTips.Length)];
        }
    }
    
    /// <summary>
    /// Example: Get a random tip from all categories
    /// </summary>
    public string GetRandomTipFromAllCategories()
    {
        string[] allTips = new string[
            customTips.Length + 
            republicActTips.Length + 
            npcLoreTips.Length + 
            gameplayEthicsTips.Length
        ];
        
        int index = 0;
        foreach (string tip in customTips) allTips[index++] = tip;
        foreach (string tip in republicActTips) allTips[index++] = tip;
        foreach (string tip in npcLoreTips) allTips[index++] = tip;
        foreach (string tip in gameplayEthicsTips) allTips[index++] = tip;
        
        return allTips[Random.Range(0, allTips.Length)];
    }
}
