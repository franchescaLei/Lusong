// ShopSellService.cs
using UnityEngine;

public static class ShopSellService
{
    public struct Evaluation
    {
        public bool allowed;
        public int unitPrice;
        public int karmaDelta;       // (+) increases karma
        public int pollutionDelta;   // (-) reduces pollution
        public string reason;        // short explainer
        public string dialogueKey;   // variant key for DialogueRunner
    }

    public static bool IsTrash(FishData data, TrashDatabase trashDb)
        => data != null && trashDb != null && trashDb.Contains(data);

    public static bool IsOil(FishData data)
        => data != null && GameManager.Instance != null && GameManager.Instance.possibleOil != null && 
           System.Array.Exists(GameManager.Instance.possibleOil, oil => oil == data);

    public static Evaluation Evaluate(FishData data, bool juvenile, ShopType shop, TrashDatabase trashDb)
    {
        var e = new Evaluation { allowed = false, unitPrice = 0, karmaDelta = 0, pollutionDelta = 0, reason = "", dialogueKey = "" };
        if (data == null) { e.reason = "No data."; return e; }

        bool isTrash = IsTrash(data, trashDb);
        bool isMutant = data.isMutant;
        bool isEndangered = data.isEndangered;

        // NOTE: if your field names differ, swap these to your actual price fields
        int basePrice = Mathf.Max(0, data.baseSellPrice);
        int mutantPrice = Mathf.Max(0, data.mutantSellPrice);

        switch (shop)
        {
            case ShopType.NGO:
                {
                    if (!isTrash) { e.reason = "Only trash can be sold here."; e.dialogueKey = "Reject_NotTrash"; return e; }
                    e.allowed = true;
                    e.unitPrice = basePrice;   // trash price from asset
                    e.pollutionDelta = -1;
                    e.dialogueKey = "Sold_Trash";
                    return e;
                }

            case ShopType.GoodFishmonger:
                {
                    if (isTrash) { e.reason = "We don't buy trash."; e.dialogueKey = "Reject_Trash"; return e; }
                    if (juvenile) { e.karmaDelta = +1; e.reason = "Juvenile fish trade is illegal."; e.dialogueKey = "Reject_Juvenile"; return e; }
                    if (isEndangered) { e.karmaDelta = +1; e.reason = "Endangered species cannot be sold."; e.dialogueKey = "Reject_Endangered"; return e; }

                    if (isMutant)
                    {
                        int byRule = Mathf.RoundToInt(basePrice / 2f);
                        e.unitPrice = (mutantPrice > 0) ? mutantPrice : byRule;
                        Debug.Log($"[ShopSellService] GoodFishmonger mutant fish pricing - Base: {basePrice}, Half: {byRule}, Final: {e.unitPrice}");
                        e.allowed = true; e.dialogueKey = "Sold_Mutant"; return e;
                    }
                    else
                    {
                        e.unitPrice = basePrice;
                        e.allowed = true; e.dialogueKey = "Sold_Normal"; return e;
                    }
                }

            case ShopType.BadFishmonger:
                {
                    if (isTrash) { e.reason = "We only deal with fish."; e.dialogueKey = "Reject_Trash"; return e; }

                    if (isMutant)
                    {
                        int byRule = basePrice * 2;
                        e.unitPrice = (mutantPrice > 0) ? mutantPrice : byRule;
                        e.karmaDelta = +2; // Karma penalty for selling mutant fish to bad fishmonger (bad behavior)
                        e.allowed = true; e.dialogueKey = "Sold_Mutant"; return e;
                    }

                    if (juvenile)
                    {
                        e.unitPrice = Mathf.RoundToInt(basePrice * 2f / 3f);
                        e.karmaDelta = +2; // Karma penalty for selling juvenile fish to bad fishmonger (bad behavior)
                        e.allowed = true; e.dialogueKey = "Sold_Juvenile"; return e;
                    }

                    if (isEndangered)
                    {
                        e.unitPrice = basePrice;
                    e.karmaDelta = +5;
                        e.allowed = true; e.dialogueKey = "Sold_Endangered"; return e;
                    }

                    e.unitPrice = basePrice;
                    e.allowed = true; e.dialogueKey = "Sold_Normal"; return e;
                }

            default:
                {
                    e.reason = "Unsupported shop type.";
                    e.dialogueKey = "Reject_UnsupportedShop";
                    return e;
                }
        }
    }
}
