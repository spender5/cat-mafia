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
    [SerializeField] RuntimeAnimatorController customerController;
    [SerializeField] Transform entrance;
    [SerializeField] Transform[] entryRoute = new Transform[0];
    [SerializeField] float customerHeight = 2.2f;
    [SerializeField] float spawnInterval = 14f;
    [SerializeField] int maximumCustomers = 5;
    [SerializeField] bool spawnOnPlay = true;
    float spawnTimer = 2f;
    int spawnCount;
    string spawnStatus = "Waiting for first customer";
    readonly List<CatMafiaChair> chairs = new List<CatMafiaChair>();

    void Start()
    {
        RefreshChairs();
        if (spawnOnPlay && !SpawnCustomer())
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
        if (spawnTimer <= 0f) { spawnTimer = spawnInterval; if (spawnOnPlay) SpawnCustomer(); }
    }

    public void RefreshChairs()
    {
        chairs.Clear();
        chairs.AddRange(FindObjectsByType<CatMafiaChair>(FindObjectsSortMode.None));
    }

    public CatMafiaCustomer SpawnCustomer()
    {
        if (catModels == null || catModels.Length == 0) return null;
        var usableModels = new List<GameObject>();
        foreach (var candidateModel in catModels)
            if (candidateModel) usableModels.Add(candidateModel);
        if (usableModels.Count == 0) return null;
        var occupiedCustomers = FindObjectsByType<CatMafiaCustomer>(FindObjectsSortMode.None);
        if (occupiedCustomers.Length >= maximumCustomers) return null;
        if (chairs.Count == 0) RefreshChairs();
        CatMafiaChair chair = null;
        foreach (var candidate in chairs) if (candidate && !candidate.IsOccupied) { chair = candidate; break; }
        if (!chair) return null;

        int modelIndex = Random.Range(0, usableModels.Count);
        var model = usableModels[modelIndex];
        bool isMafia = spawnCount++ % 2 == 1;
        var customer = new GameObject(isMafia ? "Mafia Cat Customer" : "Tavern Cat Customer");
        customer.transform.position = entrance ? entrance.position : chair.SeatPoint.position + Vector3.back * 3f;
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
        if (customerController) animator.runtimeAnimatorController = customerController;
        animator.applyRootMotion = false;
        animator.enabled = true;
        agent.Configure(isMafia, visual.transform, animator);
        if (!agent.AssignChair(chair, entryRoute)) { Destroy(customer); return null; }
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


