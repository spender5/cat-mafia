using UnityEngine;

/// <summary>
/// A drink display on the bar top. The bartender (player) can take one drink at a time; after a
/// pickup the station restocks itself and shows a countdown label.
/// </summary>
public sealed class CatMafiaDrinkStation : MonoBehaviour
{
    [Header("Drink")]
    [SerializeField] CatDrink drink = CatDrink.Beer;
    [Tooltip("Prefab spawned in the bartender's paw when this drink is picked up.")]
    [SerializeField] GameObject drinkVisualPrefab;
    [SerializeField] float restockSeconds = 2f;

    [Header("Scene references")]
    [Tooltip("The drink visual on the bar; hidden while the station is restocking.")]
    [SerializeField] Transform visualRoot;
    [SerializeField] TextMesh titleLabel;
    [SerializeField] TextMesh detailLabel;

    [Header("Interaction")]
    [SerializeField] float interactRange = 1.55f;

    float restockTimer;
    bool labelDirty = true;

    public CatDrink Drink => drink;
    public GameObject DrinkVisualPrefab => drinkVisualPrefab;
    public float InteractRange => interactRange;
    public float RestockSeconds => restockSeconds;
    public bool IsAvailable => restockTimer <= 0f;
    public float RestockRemaining => Mathf.Max(0f, restockTimer);
    public string TitleText => titleLabel ? titleLabel.text : string.Empty;
    public string DetailText => detailLabel ? detailLabel.text : string.Empty;

    void Awake()
    {
        ApplyVisual();
        RefreshLabels();
    }

    void Update()
    {
        if (restockTimer > 0f)
        {
            restockTimer -= Time.deltaTime;
            if (restockTimer <= 0f)
            {
                restockTimer = 0f;
                ApplyVisual();
            }
            labelDirty = true;
        }

        if (labelDirty)
        {
            labelDirty = false;
            RefreshLabels();
        }
    }

    /// <summary>Takes the drink if the station is stocked. Starts the restock timer.</summary>
    public bool TryTake()
    {
        if (!IsAvailable) return false;
        restockTimer = Mathf.Max(.05f, restockSeconds / CatMafiaStore.RestockSpeedMultiplier);
        ApplyVisual();
        labelDirty = true;
        RefreshLabels();
        return true;
    }

    public void RestockNow()
    {
        restockTimer = 0f;
        ApplyVisual();
        labelDirty = true;
        RefreshLabels();
    }

    void ApplyVisual()
    {
        if (!visualRoot) return;
        bool visible = IsAvailable;
        if (visualRoot.gameObject.activeSelf != visible) visualRoot.gameObject.SetActive(visible);
    }

    void RefreshLabels()
    {
        Color accent = CatMafiaDrinks.Accent(drink);
        if (titleLabel)
        {
            titleLabel.color = IsAvailable ? accent : new Color(.72f, .66f, .58f, 1f);
            titleLabel.text = IsAvailable ? CatMafiaDrinks.ShortName(drink) : "RESTOCKING";
        }
        if (detailLabel)
        {
            detailLabel.color = IsAvailable ? new Color(1f, .93f, .80f, 1f) : new Color(.80f, .72f, .62f, 1f);
            detailLabel.text = IsAvailable
                ? "+" + CatMafiaDrinks.StrengthPercent(drink) + "% · " + CatMafiaDrinks.Tip(drink) + "c"
                : RestockRemaining.ToString("0.0") + "s";
        }
    }
}
