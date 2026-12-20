using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CatMafiaBarManager : MonoBehaviour
{
    public static int Money { get; private set; }
    static string hudMessage = "Customers are arriving";
    [SerializeField] GameObject[] catModels;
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

    void Start()
    {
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
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
            {
                var customer = hit.collider.GetComponentInParent<CatMafiaCustomer>();
                if (customer)
                {
                    int payment;
                    if (customer.Eavesdrop(out payment)) AddSecretMoney(payment);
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
            if (CatMafiaChair.IsChairCandidate(candidate.gameObject))
                chairs.Add(candidate.gameObject.AddComponent<CatMafiaChair>());
        var tables = FindObjectsByType<CatMafiaRoundTable>();
        if (tables.Length > 0) tables[0].RegisterSeats();
        else foreach (var chair in chairs) if (chair) chair.SetRoundTable(null);
    }

    public CatMafiaCustomer SpawnCustomer()
    {
        if (catModels == null || catModels.Length == 0) return null;
        var usableModels = new List<GameObject>();
        foreach (var candidateModel in catModels)
            if (candidateModel) usableModels.Add(candidateModel);
        if (usableModels.Count == 0) return null;
        var occupiedCustomers = FindObjectsByType<CatMafiaCustomer>();
        if (occupiedCustomers.Length >= maximumCustomers) return null;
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
        if (occupiedCount + 4 > maximumCustomers) return false;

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

    public static void AddSecretMoney(int amount)
    {
        Money += amount;
        hudMessage = "Secret sold: +" + amount + " coins";
    }

    void OnGUI()
    {
        GUI.Box(new Rect(16, 16, 300, 92), "CAT MAFIA TAVERN\nCoins: " + Money + "\n" + spawnStatus + "\n" + hudMessage);
    }
}


