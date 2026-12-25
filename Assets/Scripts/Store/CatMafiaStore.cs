using UnityEngine;

public enum CatMafiaStoreItem
{
    AddTable = 0,
    ExtendBar = 1,
    Chandelier = 2,
    PremiumDrinks = 3
}

/// <summary>
/// Static tavern store: spending coins earned from tips on permanent upgrades. Everything unlocks
/// at Tavern Level 4; the first table and bar extension each cost 200 coins.
/// </summary>
public static class CatMafiaStore
{
    public const int UnlockLevel = 4;
    public const int ItemCount = 4;

    public static int TablesBought { get; private set; }
    public static int BarBought { get; private set; }
    public static bool ChandelierBought { get; private set; }
    public static bool PremiumBought { get; private set; }

    /// <summary>Premium Drinks upgrade makes every station restock 25% faster.</summary>
    public static float RestockSpeedMultiplier => PremiumBought ? 1.25f : 1f;

    public static bool StoreUnlocked => CatMafiaBarManager.Level >= UnlockLevel;

    public static string ItemName(CatMafiaStoreItem item)
    {
        switch (item)
        {
            case CatMafiaStoreItem.AddTable: return "Add Round Table";
            case CatMafiaStoreItem.ExtendBar: return "Extend the Bar";
            case CatMafiaStoreItem.Chandelier: return "Crystal Chandelier";
            case CatMafiaStoreItem.PremiumDrinks: return "Premium Drinks";
            default: return item.ToString();
        }
    }

    public static string ItemDescription(CatMafiaStoreItem item)
    {
        switch (item)
        {
            case CatMafiaStoreItem.AddTable: return "Adds a new round table with 4 stools and brings in more guests.";
            case CatMafiaStoreItem.ExtendBar: return "Widens the bar with side counters, 4 extra stools and lanterns.";
            case CatMafiaStoreItem.Chandelier: return "Hangs a glowing chandelier and rolls out a red carpet.";
            case CatMafiaStoreItem.PremiumDrinks: return "Gilded stations that restock 25% faster.";
            default: return "";
        }
    }

    public static int MaxCount(CatMafiaStoreItem item)
    {
        switch (item)
        {
            case CatMafiaStoreItem.AddTable: return 3;
            default: return 1;
        }
    }

    public static int Owned(CatMafiaStoreItem item)
    {
        switch (item)
        {
            case CatMafiaStoreItem.AddTable: return TablesBought;
            case CatMafiaStoreItem.ExtendBar: return BarBought;
            case CatMafiaStoreItem.Chandelier: return ChandelierBought ? 1 : 0;
            case CatMafiaStoreItem.PremiumDrinks: return PremiumBought ? 1 : 0;
            default: return 0;
        }
    }

    public static int Cost(CatMafiaStoreItem item)
    {
        switch (item)
        {
            case CatMafiaStoreItem.AddTable: return 200 + TablesBought * 50;
            case CatMafiaStoreItem.ExtendBar: return 200;
            case CatMafiaStoreItem.Chandelier: return 150;
            case CatMafiaStoreItem.PremiumDrinks: return 200;
            default: return 200;
        }
    }

    public static bool IsSoldOut(CatMafiaStoreItem item)
    {
        return Owned(item) >= MaxCount(item);
    }

    public static bool CanBuy(CatMafiaStoreItem item, out string reason)
    {
        reason = "";
        if (!StoreUnlocked)
        {
            reason = "Reach Tavern Level " + UnlockLevel;
            return false;
        }
        if (IsSoldOut(item))
        {
            reason = "Sold out";
            return false;
        }
        int cost = Cost(item);
        if (CatMafiaBarManager.Money < cost)
        {
            reason = "Need " + (cost - CatMafiaBarManager.Money) + " more coins";
            return false;
        }
        return true;
    }

    /// <summary>Attempts to buy one upgrade. Deducts coins and updates the owned count.</summary>
    public static bool TryBuy(CatMafiaStoreItem item)
    {
        string reason;
        if (!CanBuy(item, out reason))
        {
            CatMafiaHud.Notify(reason, new Color(1f, .62f, .5f));
            return false;
        }
        int cost = Cost(item);
        switch (item)
        {
            case CatMafiaStoreItem.AddTable: TablesBought++; break;
            case CatMafiaStoreItem.ExtendBar: BarBought++; break;
            case CatMafiaStoreItem.Chandelier: ChandelierBought = true; break;
            case CatMafiaStoreItem.PremiumDrinks: PremiumBought = true; break;
        }
        CatMafiaBarManager.AddCoins(-cost, "Bought " + ItemName(item) + " · -" + cost + " coins");
        return true;
    }

    public static void ResetAll()
    {
        TablesBought = 0;
        BarBought = 0;
        ChandelierBought = false;
        PremiumBought = false;
    }
}
