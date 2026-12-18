using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public enum CatDrink { Beer, Wine, Shot, DoubleShot, Catnip }

[DisallowMultipleComponent]
public sealed class CatMafiaChair : MonoBehaviour
{
    [SerializeField] Transform seatPoint;
    void Awake()
    {
        if (seatPoint) return;
        var point = new GameObject("Cat Seat Point");
        point.transform.SetParent(transform, false);
        point.transform.localPosition = new Vector3(0, .55f, 0);
        seatPoint = point.transform;
    }
    public Transform SeatPoint => seatPoint ? seatPoint : transform;
    public CatMafiaCustomer Occupant { get; private set; }
    public bool IsOccupied => Occupant != null;

    public bool Reserve(CatMafiaCustomer customer)
    {
        if (Occupant && Occupant != customer) return false;
        Occupant = customer;
        return true;
    }
    public void Release(CatMafiaCustomer customer) { if (Occupant == customer) Occupant = null; }
}

public sealed class CatMafiaCustomer : MonoBehaviour
{
    [Header("Customer")]
    [SerializeField] bool mafia;
    [SerializeField] Animator animator;
    [SerializeField] Transform visualRoot;
    [Header("Movement")]
    [SerializeField] float walkSpeed = 2.2f;
    [Header("Meters")]
    [SerializeField] Vector3 meterOffset = new Vector3(0, 2.1f, 0);
    [SerializeField] float frustrationGrowth = .005f;
    [SerializeField] float frustrationDecay = .001f;

    public bool IsMafia => mafia;
    public float Drunkenness => drunk;
    public float Frustration => frustration;
    public string LastOrder { get; private set; } = "Waiting";
    public bool HasSecret { get; private set; }
    public int SecretValue { get; private set; }

    float drunk, frustration, orderTimer, secretTimer;
    bool seated, leaving, resolved;
    Vector3 destination;
    CatMafiaChair chair;
    Transform[] entryRoute = new Transform[0];
    int routeIndex;
    GameObject meterCanvas;
    TextMesh orderLabel;
    Transform drunkFill, frustrationFill;
    static readonly Color DrunkColor = new Color(.38f, .72f, 1f);
    static readonly Color FrustrationColor = new Color(1f, .34f, .22f);

    void Start()
    {
        if (!visualRoot) visualRoot = transform.childCount > 0 ? transform.GetChild(0) : transform;
        if (!animator) animator = GetComponentInChildren<Animator>();
        BuildMeters();
        var labelObject = new GameObject("Customer order and role");
        labelObject.transform.SetParent(transform, false);
        labelObject.transform.localPosition = meterOffset + Vector3.up * .34f;
        orderLabel = labelObject.AddComponent<TextMesh>();
        orderLabel.fontSize = 44;
        orderLabel.characterSize = .035f;
        orderLabel.anchor = TextAnchor.LowerCenter;
        orderLabel.alignment = TextAlignment.Center;
        orderLabel.color = mafia ? new Color(1f, .62f, .42f) : Color.white;
        orderLabel.text = mafia ? "MAFIA" : "CUSTOMER";
        orderTimer = Random.Range(3f, 6f);
        SetAnimation("Walk");
    }

    public void Configure(bool isMafia, Transform modelRoot, Animator modelAnimator)
    {
        mafia = isMafia;
        visualRoot = modelRoot;
        animator = modelAnimator;
        var collider = GetComponent<SphereCollider>();
        if (!collider) collider = gameObject.AddComponent<SphereCollider>();
        collider.center = new Vector3(0, .65f, 0);
        collider.radius = .45f;
    }

    void Update()
    {
        if (resolved) return;
        if (seated && chair)
        {
            transform.position = chair.SeatPoint.position;
            transform.rotation = chair.SeatPoint.rotation;
        }
        if (!seated)
        {
            MoveToDestination();
            if (chair && Vector3.Distance(transform.position, chair.SeatPoint.position) < .12f) SitDown();
            else if (leaving && Vector3.Distance(transform.position, destination) < .25f) ResolveAndDestroy();
            return;
        }

        frustration = Mathf.Clamp01(frustration + frustrationGrowth * Mathf.Pow(Mathf.Max(frustration, .15f), .2f) * Time.deltaTime - frustrationDecay * Time.deltaTime);
        orderTimer -= Time.deltaTime;
        if (orderTimer <= 0f) ConsumeOrder();
        if (mafia && drunk >= .8f && frustration < .4f)
        {
            secretTimer += Time.deltaTime;
            if (secretTimer > 9f && !HasSecret)
            {
                HasSecret = true;
                SecretValue = Random.Range(18, 61);
                LastOrder = "Whispering a secret (click to eavesdrop)";
            }
        }
        else secretTimer = 0f;

        if (drunk >= 1f) VomitAndLeave();
        else if (frustration >= 1f)
        {
            if (drunk < .5f) BeginLeave("Leaves in frustration");
            else StartFight();
        }
        UpdateMeters();
        if (orderLabel)
        {
            orderLabel.text = (mafia ? "MAFIA" : "CUSTOMER") + " · " + LastOrder;
            if (Camera.main) orderLabel.transform.rotation = Quaternion.LookRotation(orderLabel.transform.position - Camera.main.transform.position);
        }
    }

    void MoveToDestination()
    {
        if (leaving) { }
        else if (entryRoute != null && routeIndex < entryRoute.Length && entryRoute[routeIndex])
        {
            destination = entryRoute[routeIndex].position;
            Vector3 waypointDelta = destination - transform.position;
            waypointDelta.y = 0;
            if (waypointDelta.sqrMagnitude < .09f)
            {
                routeIndex++;
                return;
            }
        }
        else if (chair) destination = chair.SeatPoint.position;
        Vector3 delta = destination - transform.position;
        delta.y = 0;
        if (delta.sqrMagnitude > .02f)
        {
            transform.position += delta.normalized * walkSpeed * Time.deltaTime;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(delta), Time.deltaTime * 6f);
        }
    }

    public bool AssignChair(CatMafiaChair target, Transform[] waypoints)
    {
        if (!target || !target.Reserve(this)) return false;
        chair = target;
        entryRoute = waypoints ?? new Transform[0];
        routeIndex = 0;
        destination = entryRoute.Length > 0 && entryRoute[0] ? entryRoute[0].position : target.SeatPoint.position;
        return true;
    }

    void SitDown()
    {
        seated = true;
        transform.position = chair.SeatPoint.position;
        transform.rotation = chair.SeatPoint.rotation;
        SetAnimation("Sit");
        orderTimer = Random.Range(2f, 4f);
    }

    void ConsumeOrder()
    {
        CatDrink order = ChooseOrder();
        LastOrder = order.ToString();
        drunk = Mathf.Clamp01(drunk + DrinkStrength(order));
        if (order == CatDrink.Catnip) frustration = Mathf.Max(0, frustration - .18f);
        orderTimer = Random.Range(5.5f, 9f);
        SetAnimation("Drink");
        StartCoroutine(ReturnToSit());
    }

    CatDrink ChooseOrder()
    {
        if (drunk > .72f) return Random.value < .65f ? CatDrink.Catnip : CatDrink.Beer;
        float roll = Random.value;
        if (roll < .10f) return CatDrink.Catnip;
        if (roll < .48f) return CatDrink.Beer;
        if (roll < .75f) return CatDrink.Wine;
        if (roll < .94f) return CatDrink.Shot;
        return CatDrink.DoubleShot;
    }

    static float DrinkStrength(CatDrink drink)
    {
        switch (drink)
        {
            case CatDrink.Beer: return .10f;
            case CatDrink.Wine: return .12f;
            case CatDrink.Shot: return .28f;
            case CatDrink.DoubleShot: return .48f;
            default: return .025f;
        }
    }

    IEnumerator ReturnToSit()
    {
        yield return new WaitForSeconds(1.1f);
        if (seated && !resolved) SetAnimation("Sit");
    }

    void BeginLeave(string reason)
    {
        if (leaving || resolved) return;
        leaving = true; seated = false; LastOrder = reason;
        if (chair) chair.Release(this);
        chair = null;
        destination = new Vector3(transform.position.x > 0 ? 8.5f : -8.5f, transform.position.y, 3.8f);
        SetAnimation("Walk");
    }

    void StartFight()
    {
        if (resolved) return;
        resolved = true; LastOrder = "Starts a fight";
        SetAnimation("Fight");
        if (chair) chair.Release(this);
        chair = null;
        foreach (var other in FindObjectsByType<CatMafiaCustomer>(FindObjectsSortMode.None))
            if (other != this) other.BeginLeave("Customers flee from the fight");
        StartCoroutine(FightExit());
    }

    void VomitAndLeave()
    {
        if (leaving || resolved) return;
        var puddle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        puddle.name = "Vomit puddle";
        puddle.transform.position = new Vector3(transform.position.x, .015f, transform.position.z);
        puddle.transform.localScale = new Vector3(.55f, .012f, .4f);
        var renderer = puddle.GetComponent<Renderer>();
        renderer.material.color = new Color(.42f, .48f, .12f);
        var collider = puddle.GetComponent<Collider>();
        if (collider) Destroy(collider);
        Destroy(puddle, 14f);
        foreach (var other in FindObjectsByType<CatMafiaCustomer>(FindObjectsSortMode.None))
            if (other != this) other.BeginLeave("Leaves disgusted after someone vomits");
        BeginLeave("Throws up and leaves");
    }

    IEnumerator FightExit()
    {
        yield return new WaitForSeconds(2.4f);
        Destroy(gameObject);
    }

    void ResolveAndDestroy()
    {
        resolved = true;
        Destroy(gameObject);
    }

    public bool Eavesdrop(out int payment)
    {
        payment = 0;
        if (!HasSecret || resolved) return false;
        payment = SecretValue; HasSecret = false; LastOrder = "Secret sold for " + payment + " coins";
        SecretValue = 0;
        return true;
    }

    void SetAnimation(string action)
    {
        if (!animator) return;
        foreach (var parameter in animator.parameters)
            if (parameter.type == AnimatorControllerParameterType.Bool)
                animator.SetBool(parameter.name, false);
        if (animator.HasState(0, Animator.StringToHash(action))) animator.CrossFade(action, .15f);
    }

    void BuildMeters()
    {
        meterCanvas = new GameObject("Customer meters");
        meterCanvas.transform.SetParent(transform, false);
        meterCanvas.transform.localPosition = meterOffset;
        meterCanvas.transform.localRotation = Quaternion.identity;
        var canvas = meterCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.transform.localScale = Vector3.one * .008f;
        var rect = canvas.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(170, 42);
        drunkFill = MakeMeterBar(canvas.transform, new Vector2(25, 10), DrunkColor);
        frustrationFill = MakeMeterBar(canvas.transform, new Vector2(25, -10), FrustrationColor);
        MakeMeterLabel(canvas.transform, "DRUNK", new Vector2(-67, 10));
        MakeMeterLabel(canvas.transform, "FRUSTRATION", new Vector2(-62, -10));
    }

    static void MakeMeterLabel(Transform parent, string value, Vector2 position)
    {
        var label = new GameObject(value, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        label.transform.SetParent(parent, false);
        var rect = label.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(46, 12);
        rect.anchoredPosition = position;
        var text = label.GetComponent<Text>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = 7;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleLeft;
    }

    Transform MakeMeterBar(Transform parent, Vector2 pos, Color color)
    {
        var back = new GameObject("Meter background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        back.transform.SetParent(parent, false);
        var br = back.GetComponent<RectTransform>(); br.sizeDelta = new Vector2(104, 8); br.anchoredPosition = pos;
        back.GetComponent<Image>().color = new Color(.06f, .04f, .04f, .9f);
        var fill = new GameObject("Meter fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fill.transform.SetParent(back.transform, false);
        var fr = fill.GetComponent<RectTransform>(); fr.anchorMin = new Vector2(0, 0); fr.anchorMax = new Vector2(0, 1); fr.pivot = new Vector2(0, .5f); fr.sizeDelta = new Vector2(0, 0);
        var image = fill.GetComponent<Image>(); image.color = color;
        // Canvas images expose their graphic through the fill's transform and are scaled by width.
        fill.transform.localScale = new Vector3(1, 1, 1);
        return fill.transform;
    }

    void UpdateMeters()
    {
        SetFill(drunkFill, drunk);
        SetFill(frustrationFill, frustration);
        if (meterCanvas && Camera.main) meterCanvas.transform.rotation = Quaternion.LookRotation(meterCanvas.transform.position - Camera.main.transform.position);
    }

    static void SetFill(Transform fill, float value)
    {
        if (!fill) return;
        var rect = fill.GetComponent<RectTransform>();
        rect.anchorMax = new Vector2(Mathf.Clamp01(value), 1);
        rect.sizeDelta = Vector2.zero;
    }

}

public sealed class CatMafiaBarManager : MonoBehaviour
{
    public static int Money { get; private set; }
    static string hudMessage = "Customers are arriving";
    [SerializeField] GameObject[] catModels;
    [SerializeField] RuntimeAnimatorController customerController;
    [SerializeField] Transform entrance;
    [SerializeField] Transform[] entryRoute = new Transform[0];
    [SerializeField] float customerHeight = 1.25f;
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

        var model = usableModels[Random.Range(0, usableModels.Count)];
        bool isMafia = spawnCount++ % 2 == 1;
        var customer = new GameObject(isMafia ? "Mafia Cat Customer" : "Tavern Cat Customer");
        customer.transform.position = entrance ? entrance.position : chair.SeatPoint.position + Vector3.back * 3f;
        customer.transform.rotation = Quaternion.identity;
        var visual = Instantiate(model, customer.transform);
        visual.name = model.name;
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;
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
        if (customerController) animator.runtimeAnimatorController = customerController;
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
