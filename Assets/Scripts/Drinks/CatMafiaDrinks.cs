using UnityEngine;

/// <summary>
/// Presentation/tuning helpers for the four tavern drinks. The drunkenness strength itself lives in
/// <see cref="CatMafiaCustomer.GetDrinkStrength"/> so the customer logic stays the single source of truth.
/// </summary>
public static class CatMafiaDrinks
{
    public static readonly CatDrink[] All = { CatDrink.Beer, CatDrink.Wine, CatDrink.Shot, CatDrink.DoubleShot };

    public static string DisplayName(CatDrink drink)
    {
        switch (drink)
        {
            case CatDrink.Beer: return "Beer";
            case CatDrink.Wine: return "Wine";
            case CatDrink.Shot: return "Shot";
            case CatDrink.DoubleShot: return "Double Shot";
            default: return drink.ToString();
        }
    }

    public static string ShortName(CatDrink drink)
    {
        switch (drink)
        {
            case CatDrink.Beer: return "BEER";
            case CatDrink.Wine: return "WINE";
            case CatDrink.Shot: return "SHOT";
            case CatDrink.DoubleShot: return "DOUBLE SHOT";
            default: return drink.ToString().ToUpperInvariant();
        }
    }

    public static Color Accent(CatDrink drink)
    {
        switch (drink)
        {
            case CatDrink.Beer: return new Color(1f, .72f, .24f);
            case CatDrink.Wine: return new Color(.88f, .24f, .34f);
            case CatDrink.Shot: return new Color(1f, .86f, .38f);
            case CatDrink.DoubleShot: return new Color(.72f, .47f, 1f);
            default: return Color.white;
        }
    }

    /// <summary>Coins the bartender earns for a successful serve.</summary>
    public static int Tip(CatDrink drink)
    {
        switch (drink)
        {
            case CatDrink.Beer: return 6;
            case CatDrink.Wine: return 9;
            case CatDrink.Shot: return 15;
            case CatDrink.DoubleShot: return 25;
            default: return 0;
        }
    }

    /// <summary>Experience the bartender earns for serving this drink to a customer.</summary>
    public static int Xp(CatDrink drink)
    {
        switch (drink)
        {
            case CatDrink.Beer: return 20;
            case CatDrink.Wine: return 25;
            case CatDrink.Shot: return 35;
            case CatDrink.DoubleShot: return 50;
            default: return 0;
        }
    }

    /// <summary>Scale applied to the carried drink visual in the cat's paw.</summary>
    public static float CarryScale(CatDrink drink)
    {
        switch (drink)
        {
            case CatDrink.Beer: return 1.0f;
            case CatDrink.Wine: return 1.05f;
            case CatDrink.Shot: return 1.45f;
            case CatDrink.DoubleShot: return 1.35f;
            default: return 1f;
        }
    }

    public static int StrengthPercent(CatDrink drink)
    {
        return Mathf.RoundToInt(CatMafiaCustomer.GetDrinkStrength(drink) * 100f);
    }
}
