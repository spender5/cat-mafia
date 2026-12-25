using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Finds what the bartender can interact with (drink stations on the bar and seated customers
/// with a pending order), publishes the prompt shown by the HUD, and handles the E key:
/// take a drink from a station, or serve the carried drink to a customer when it matches the order.
/// </summary>
public sealed class CatMafiaInteractor : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] Key interactKey = Key.E;

    [Header("Ranges")]
    [SerializeField] float customerRange = 3.5f;

    [Header("References (auto-resolved)")]
    [SerializeField] CatMafiaDrinkCarrier carrier;
    [SerializeField] CatMafiaCatAnimator catAnimator;

    public string CurrentPrompt { get; private set; } = string.Empty;
    public CatMafiaDrinkStation FocusStation { get; private set; }
    public CatMafiaCustomer FocusCustomer { get; private set; }

    CatMafiaDrinkStation[] stations = new CatMafiaDrinkStation[0];
    float refreshTimer;
    float lastDenyTime = -10f;

    void Awake()
    {
        if (!carrier) carrier = GetComponent<CatMafiaDrinkCarrier>();
        if (!catAnimator) catAnimator = GetComponentInChildren<CatMafiaCatAnimator>(true);
    }

    void Update()
    {
        if (!carrier) carrier = GetComponent<CatMafiaDrinkCarrier>();
        if (!catAnimator) catAnimator = GetComponentInChildren<CatMafiaCatAnimator>(true);

        refreshTimer -= Time.deltaTime;
        if (refreshTimer <= 0f || stations.Length == 0)
        {
            refreshTimer = 2f;
            stations = FindObjectsByType<CatMafiaDrinkStation>();
        }

        UpdateFocus();

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard[interactKey].wasPressedThisFrame) Interact();
    }

    void UpdateFocus()
    {
        bool carrying = carrier && carrier.HasDrink;
        CatDrink carried = carrying ? carrier.CarriedDrink : CatDrink.Beer;

        Vector3 chest = transform.position + Vector3.up * 1.15f;
        CatMafiaDrinkStation bestStation = null;
        float bestStationScore = float.MaxValue;
        foreach (var station in stations)
        {
            if (!station) continue;
            float distance = Vector3.Distance(chest, station.transform.position);
            if (distance > station.InteractRange) continue;
            Vector3 flat = station.transform.position - transform.position;
            flat.y = 0f;
            float facing = flat.sqrMagnitude > .001f ? Vector3.Dot(transform.forward, flat.normalized) : 0f;
            float score = distance - facing * .45f;
            if (score < bestStationScore) { bestStationScore = score; bestStation = station; }
        }

        CatMafiaCustomer bestCustomer = null;
        float bestCustomerScore = float.MaxValue;
        foreach (var customer in FindObjectsByType<CatMafiaCustomer>())
        {
            if (!customer || !customer.IsSeated || !customer.HasPendingOrder) continue;
            Vector3 delta = customer.transform.position - transform.position;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance > customerRange) continue;
            float facing = distance > .01f ? Vector3.Dot(transform.forward, delta / distance) : 1f;
            float score = distance - facing * 1.1f;
            if (score < bestCustomerScore) { bestCustomerScore = score; bestCustomer = customer; }
        }

        FocusStation = null;
        FocusCustomer = null;
        string prompt = string.Empty;

        if (carrying)
        {
            if (bestCustomer)
            {
                FocusCustomer = bestCustomer;
                string catName = bestCustomer.IsMafia ? "the mafia cat" : "the tabby";
                if (bestCustomer.PendingOrder == carried)
                    prompt = "Serve " + CatMafiaDrinks.DisplayName(carried) + " to " + catName + "   [E]";
                else
                    prompt = catName + " wants " + CatMafiaDrinks.DisplayName(bestCustomer.PendingOrder) + " — you have " + CatMafiaDrinks.DisplayName(carried);
            }
            else if (bestStation)
            {
                prompt = "Paw full (" + CatMafiaDrinks.DisplayName(carried) + ") — press Q to drop";
            }
        }
        else
        {
            if (bestStation)
            {
                FocusStation = bestStation;
                string name = CatMafiaDrinks.DisplayName(bestStation.Drink);
                prompt = bestStation.IsAvailable
                    ? "Take " + name + "   [E]"
                    : name + " restocking… " + bestStation.RestockRemaining.ToString("0.0") + "s";
            }
            else if (bestCustomer)
            {
                FocusCustomer = bestCustomer;
                string catName = bestCustomer.IsMafia ? "The mafia cat" : "The tabby";
                prompt = catName + " wants " + CatMafiaDrinks.DisplayName(bestCustomer.PendingOrder) + " — grab it from the bar";
            }
        }

        CurrentPrompt = prompt;
    }

    void Interact()
    {
        if (!carrier) return;

        if (carrier.HasDrink)
        {
            var customer = FocusCustomer;
            if (!customer || !customer.IsSeated || !customer.HasPendingOrder) return;
            CatDrink drink = carrier.CarriedDrink;
            if (customer.ServeDrink(drink))
            {
                carrier.Consume();
                int tip = CatMafiaDrinks.Tip(drink);
                int xp = CatMafiaDrinks.Xp(drink);
                CatMafiaBarManager.AddCoins(tip, "Served " + CatMafiaDrinks.DisplayName(drink) + " · +" + tip + " coins · +" + xp + " XP");
                CatMafiaBarManager.AddXp(xp);
                if (catAnimator) catAnimator.PlayServe();
                float seatY = customer.Chair ? customer.Chair.SeatPoint.position.y : 0f;
                Vector3 popup = customer.transform.position + Vector3.up * (Mathf.Max(2.7f, seatY + 2.0f));
                CatMafiaFloatingText.Spawn(popup, "+" + tip, new Color(1f, .86f, .42f), .58f);
                CatMafiaFloatingText.Spawn(popup + Vector3.up * .42f, "+" + xp + " XP", new Color(.62f, .86f, 1f), .40f);
            }
            else if (Time.time - lastDenyTime > .35f)
            {
                lastDenyTime = Time.time;
                if (catAnimator) catAnimator.PlayDeny();
                CatMafiaHud.Notify("Wrong drink — that cat ordered " + CatMafiaDrinks.DisplayName(customer.PendingOrder), new Color(1f, .5f, .42f));
            }
            return;
        }

        var station = FocusStation;
        if (!station) return;
        if (!station.IsAvailable)
        {
            CatMafiaHud.Notify(CatMafiaDrinks.DisplayName(station.Drink) + " is still restocking", new Color(1f, .78f, .45f));
            return;
        }
        CatDrink picked = station.Drink;
        if (carrier.TryPickUp(picked, station.DrinkVisualPrefab, CatMafiaDrinks.CarryScale(picked)))
        {
            station.TryTake();
            CatMafiaHud.Notify("Picked up " + CatMafiaDrinks.DisplayName(picked), CatMafiaDrinks.Accent(picked));
        }
    }
}
