using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CatMafiaBarManager : MonoBehaviour
{
    public static int Money { get; private set; }
    static string hudMessage = "Customers are arriving";
    public string SpawnStatus => spawnStatus;
    public static string HudMessage => hudMessage;

    // --- Bartender progression (XP + tavern level) ---
    public static int Level { get; private set; } = 1;
    public static int XpInLevel { get; private set; }
    public static int TotalXp { get; private set; }
    public static int ServedCount { get; private set; }
    public static int LevelUpCount { get; private set; }
    public static string LevelUpMessage { get; private set; } = "";
    public static int XpForNextLevel => XpForLevel(Level);

    /// <summary>XP needed to advance from <paramref name="level"/> to the next tavern level.</summary>
    public static int XpForLevel(int level)
    {
        return 100 + Mathf.Max(0, level - 1) * 50;
    }
    [SerializeField] GameObject[] catModels;
    [Tooltip("Optional: model used for the rare mafia customer (black suit and fedora).")]
    [SerializeField] GameObject mafiaModel;
    [SerializeField] Material[] customerMaterials;
    [SerializeField] Avatar[] customerAvatars;
    [SerializeField] RuntimeAnimatorController[] customerControllers;
    [SerializeField] Transform entrance;
    [SerializeField] Transform[] entryRoute = new Transform[0];
    [SerializeField] Transform[] exitRoute = new Transform[0];
    [SerializeField] float customerHeight = 2.2f;
    [SerializeField] float spawnInterval = 14f;
    [SerializeField] int maximumCustomers = 13;
    [SerializeField] bool spawnOnPlay = true;
    float spawnTimer;
    float chairRefreshTimer;
    int spawnCount;
    string spawnStatus = "Waiting for first customer";
    readonly List<CatMafiaChair> chairs = new List<CatMafiaChair>();

    static bool progressInitialized;

    /// <summary>Makes sure a fresh play session starts clean even when domain reload is disabled.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStaticsForNewSession()
    {
        progressInitialized = false;
        CatMafiaStore.ResetAll();
        Money = 0;
        Level = 1;
        XpInLevel = 0;
        TotalXp = 0;
        ServedCount = 0;
        LevelUpCount = 0;
        LevelUpMessage = "";
        hudMessage = "Customers are arriving";
    }

    void Start()
    {
        // Coins, tavern level and store upgrades survive leaving and re-entering the tavern.
        if (!progressInitialized)
        {
            progressInitialized = true;
            ResetProgress();
        }
        RefreshChairs();
        spawnTimer = spawnInterval;
        if (spawnOnPlay && !SpawnTableGroup() && !SpawnCustomer())
        {
            if (catModels == null || catModels.Length == 0)
                spawnStatus = "No cat models assigned";
            else if (chairs.Count == 0)
                spawnStatus = "No bar chairs found";
            else
                spawnStatus = "Customer could not spawn; check scene setup";
            Debug.LogError("Cat Mafia customer spawn failed: " + spawnStatus, this);
        }
    }

    void Update()
    {
        chairRefreshTimer -= Time.deltaTime;
        if (chairRefreshTimer <= 0f)
        {
            chairRefreshTimer = 2f;
            RefreshChairs();
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Camera.main)
        {
            var ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
            CatMafiaCustomer customer = null;
            float bestDistance = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(ray, 100f, ~0, QueryTriggerInteraction.Collide))
            {
                var hitCustomer = hit.collider.GetComponentInParent<CatMafiaCustomer>();
                if (hitCustomer && hit.distance < bestDistance) { bestDistance = hit.distance; customer = hitCustomer; }
            }
            if (!customer)
            {
                // Customers sit behind tables and stools, so fall back to the closest secret-holder near the click ray.
                foreach (var candidate in FindObjectsByType<CatMafiaCustomer>())
                {
                    if (!candidate || !candidate.HasSecret) continue;
                    float seatY = candidate.Chair ? candidate.Chair.SeatPoint.position.y : 0f;
                    Vector3 center = candidate.transform.position + Vector3.up * Mathf.Max(1.4f, seatY + .9f);
                    Vector3 toCenter = center - ray.origin;
                    float along = Vector3.Dot(toCenter, ray.direction);
                    if (along <= 0f || along >= bestDistance) continue;
                    float perpendicular = Vector3.Cross(ray.direction, toCenter).magnitude;
                    if (perpendicular < 1.15f) { bestDistance = along; customer = candidate; }
                }
            }
            if (customer)
            {
                int payment;
                if (customer.Eavesdrop(out payment))
                {
                    AddSecretMoney(payment);
                    float seatY = customer.Chair ? customer.Chair.SeatPoint.position.y : 0f;
                    CatMafiaFloatingText.Spawn(customer.transform.position + Vector3.up * (Mathf.Max(2.7f, seatY + 2.0f)), "+" + payment + " secret", new Color(1f, .84f, .42f), .55f);
                }
            }
        }
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            spawnTimer = spawnInterval;
            if (spawnOnPlay && !SpawnTableGroup()) SpawnCustomer();
        }
    }

    public void RefreshChairs()
    {
        chairs.Clear();
        chairs.AddRange(FindObjectsByType<CatMafiaChair>());
        foreach (var candidate in FindObjectsByType<Transform>())
        {
            if (!CatMafiaChair.IsChairCandidate(candidate.gameObject)) continue;
            chairs.Add(candidate.gameObject.AddComponent<CatMafiaChair>());
        }
        var tables = FindObjectsByType<CatMafiaRoundTable>();
        if (tables.Length > 0) foreach (var table in tables) if (table) table.RegisterSeats();
        else foreach (var chair in chairs) if (chair) chair.SetRoundTable(null);
    }

    /// <summary>Shows a HUD toast when a store upgrade adds new tables, stools or bar space.</summary>
    public void NotifyTavernExpanded()
    {
        hudMessage = "Tavern expanded! New seats are open for guests";
    }

    public CatMafiaCustomer SpawnCustomer()
    {
        if (catModels == null || catModels.Length == 0) return null;
        var usableModels = new List<GameObject>();
        foreach (var candidateModel in catModels)
            if (candidateModel) usableModels.Add(candidateModel);
        if (usableModels.Count == 0) return null;
        var occupiedCustomers = FindObjectsByType<CatMafiaCustomer>();
        int maxCustomers = maximumCustomers + CatMafiaStore.TablesBought * 4 + CatMafiaStore.BarBought * 2;
        if (occupiedCustomers.Length >= maxCustomers) return null;
        if (chairs.Count == 0) RefreshChairs();
        CatMafiaChair chair = null;
        foreach (var candidate in chairs)
            if (candidate && candidate.RoundTable == null && !candidate.IsOccupied) { chair = candidate; break; }
        if (!chair) return null;

        bool isMafia = Random.value < .18f;
        return SpawnAtChair(chair, isMafia, usableModels, 0);
    }

    bool SpawnTableGroup()
    {
        var tables = FindObjectsByType<CatMafiaRoundTable>();
        if (tables.Length == 0 || catModels == null) return false;
        var usableModels = new List<GameObject>();
        foreach (var candidateModel in catModels) if (candidateModel) usableModels.Add(candidateModel);
        if (usableModels.Count == 0) return false;
        int occupiedCount = FindObjectsByType<CatMafiaCustomer>().Length;
        int maxCustomers = maximumCustomers + CatMafiaStore.TablesBought * 4 + CatMafiaStore.BarBought * 2;
        if (occupiedCount + 4 > maxCustomers) return false;

        foreach (var table in tables)
        {
            if (!table) continue;
            var group = table.GetFreeGroup();
            if (group.Count != 4) continue;
            var spawned = new List<CatMafiaCustomer>(4);
            bool groupSucceeded = true;
            for (int i = 0; i < group.Count; i++)
            {
                var customer = SpawnAtChair(group[i], false, usableModels, i);
                if (!customer) { groupSucceeded = false; break; }
                spawned.Add(customer);
            }
            if (groupSucceeded)
            {
                spawnStatus = "Four normal customers arrived at a round table";
                return true;
            }
            foreach (var customer in spawned) if (customer) customer.CancelBeforeSeating();
            return false;
        }
        return false;
    }

    CatMafiaCustomer SpawnAtChair(CatMafiaChair chair, bool isMafia, List<GameObject> usableModels, int queueIndex)
    {
        if (!chair || chair.IsOccupied) return null;
        int modelIndex = Random.Range(0, usableModels.Count);
        var model = usableModels[modelIndex];
        if (isMafia && mafiaModel)
        {
            model = mafiaModel;
            int mafiaIndex = System.Array.IndexOf(catModels, mafiaModel);
            if (mafiaIndex >= 0) modelIndex = mafiaIndex;
        }
        if (isMafia) spawnCount++;
        var customer = new GameObject(isMafia ? "Mafia Cat Customer" : "Tavern Cat Customer");
        customer.transform.position = entrance ? entrance.position : chair.CustomerRootPoint + Vector3.back * 3f;
        if (entrance && queueIndex > 0 && entryRoute != null && entryRoute.Length > 0 && entryRoute[0])
        {
            Vector3 outward = entrance.position - entryRoute[0].position;
            outward.y = 0f;
            if (outward.sqrMagnitude > .01f) customer.transform.position += outward.normalized * (queueIndex * .9f);
        }
        customer.transform.rotation = Quaternion.identity;
        var visual = Instantiate(model, customer.transform);
        visual.name = model.name;
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;
        Material customerMaterial = customerMaterials != null && modelIndex < customerMaterials.Length ? customerMaterials[modelIndex] : null;
        if (customerMaterial)
        {
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                var shared = renderer.sharedMaterials;
                if (shared.Length == 0) shared = new[] { customerMaterial };
                else for (int slot = 0; slot < shared.Length; slot++) shared[slot] = customerMaterial;
                renderer.sharedMaterials = shared;
            }
        }
        var renderers = visual.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            if (bounds.size.y > .001f)
            {
                float modelScale = customerHeight / bounds.size.y;
                Vector3 localCenter = customer.transform.InverseTransformPoint(bounds.center);
                Vector3 localMin = customer.transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
                visual.transform.localScale = Vector3.one * modelScale;
                visual.transform.localPosition = new Vector3(-localCenter.x * modelScale, -localMin.y * modelScale, -localCenter.z * modelScale);
            }
        }
        var agent = customer.AddComponent<CatMafiaCustomer>();
        var animator = visual.GetComponentInChildren<Animator>();
        if (!animator) animator = visual.AddComponent<Animator>();
        if (customerAvatars != null && modelIndex < customerAvatars.Length && customerAvatars[modelIndex])
            animator.avatar = customerAvatars[modelIndex];
        if (customerControllers != null && modelIndex < customerControllers.Length && customerControllers[modelIndex])
            animator.runtimeAnimatorController = customerControllers[modelIndex];
        animator.applyRootMotion = false;
        animator.enabled = true;
        agent.Configure(isMafia, visual.transform, animator);
        if (!agent.AssignChair(chair, entryRoute, exitRoute, entrance)) { Destroy(customer); return null; }
        spawnStatus = isMafia ? "Mafia customer arrived" : "Customer arrived";
        return agent;
    }

    static void ResetProgress()
    {
        CatMafiaStore.ResetAll();
        Money = 0;
        Level = 1;
        XpInLevel = 0;
        TotalXp = 0;
        ServedCount = 0;
        LevelUpCount = 0;
        LevelUpMessage = "";
        hudMessage = "Customers are arriving";
    }

    /// <summary>
    /// Grants experience for a successfully served drink. When the XP bar fills, the tavern level
    /// increases (with a small coin bonus) and the next level needs more XP.
    /// </summary>
    public static void AddXp(int amount)
    {
        if (amount <= 0) return;
        ServedCount++;
        TotalXp += amount;
        XpInLevel += amount;
        int gained = 0;
        int bonus = 0;
        while (XpInLevel >= XpForLevel(Level))
        {
            XpInLevel -= XpForLevel(Level);
            Level++;
            gained++;
            bonus += 5 * Level;
        }
        if (gained > 0)
        {
            if (bonus > 0) Money += bonus;
            LevelUpMessage = "LEVEL UP!  Tavern Level " + Level + (bonus > 0 ? "  ·  +" + bonus + " bonus coins" : "");
            LevelUpCount++;
        }
    }

    public static void AddSecretMoney(int amount)
    {
        AddCoins(amount, "Secret sold: +" + amount + " coins");
    }

    public static void AddCoins(int amount, string message)
    {
        Money += amount;
        if (!string.IsNullOrEmpty(message)) hudMessage = message;
    }
}


