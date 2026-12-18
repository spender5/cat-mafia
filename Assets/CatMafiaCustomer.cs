using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public enum CatDrink { Beer, Wine, Shot, DoubleShot, Catnip }

public sealed class CatMafiaCustomer : MonoBehaviour
{
    [Header("Customer")]
    [SerializeField] bool mafia;
    [SerializeField] Animator animator;
    [SerializeField] Transform visualRoot;
    [Header("Movement")]
    [SerializeField] float walkSpeed = 2.2f;
    [Header("Meters")]
    [SerializeField] Vector3 meterOffset = new Vector3(0, 2.45f, 0);
    [SerializeField] float frustrationGrowth = .005f;
    [SerializeField] float frustrationDecay = .001f;

    public bool IsMafia => mafia;
    public float Drunkenness => drunk;
    public float Frustration => Mathf.Pow(frustration, 1.2f);
    public string LastOrder { get; private set; } = "Waiting";
    public bool HasSecret { get; private set; }
    public int SecretValue { get; private set; }

    float drunk, frustration, orderTimer, secretTimer;
    bool seated, leaving, resolved;
    bool fighting;
    Vector3 destination;
    Vector3 visualRestPosition;
    bool hasVisualRestPosition;
    string currentAnimation;
    CatMafiaChair chair;
    Transform[] entryRoute = new Transform[0];
    Transform[] exitRoute = new Transform[0];
    Transform outsideEntrance;
    int exitRouteIndex;
    int routeIndex;
    float seatedRootOffset;
    GameObject meterCanvas;
    TextMesh orderLabel;
    Transform drunkFill, frustrationFill;
    static readonly Color DrunkColor = new Color(.38f, .72f, 1f);
    static readonly Color FrustrationColor = new Color(1f, .34f, .22f);

    void Start()
    {
        if (!visualRoot) visualRoot = transform.childCount > 0 ? transform.GetChild(0) : transform;
        if (!animator) animator = GetComponentInChildren<Animator>();
        if (!hasVisualRestPosition && visualRoot)
        {
            visualRestPosition = visualRoot.localPosition;
            hasVisualRestPosition = true;
        }
        BuildMeters();
        var labelObject = new GameObject("Customer order and role");
        labelObject.transform.SetParent(transform, false);
        labelObject.transform.localPosition = meterOffset + Vector3.up * .34f;
        orderLabel = labelObject.AddComponent<TextMesh>();
        orderLabel.font = RuntimeFont();
        orderLabel.fontSize = 24;
        orderLabel.characterSize = .012f;
        orderLabel.anchor = TextAnchor.LowerCenter;
        orderLabel.alignment = TextAlignment.Center;
        orderLabel.color = mafia ? new Color(1f, .62f, .42f) : Color.white;
        orderLabel.text = mafia ? "MAFIA" : "";
        orderTimer = Random.Range(3f, 6f);
        SetAnimation("Walk");
    }

    public void Configure(bool isMafia, Transform modelRoot, Animator modelAnimator)
    {
        mafia = isMafia;
        visualRoot = modelRoot;
        if (visualRoot)
        {
            visualRestPosition = visualRoot.localPosition;
            hasVisualRestPosition = true;
        }
        animator = modelAnimator;
        var collider = GetComponent<SphereCollider>();
        if (!collider) collider = gameObject.AddComponent<SphereCollider>();
        collider.center = new Vector3(0, .65f, 0);
        collider.radius = .45f;
    }

    void Update()
    {
        if (resolved) return;
        if (fighting) return;
        if (seated && chair)
        {
            transform.position = chair.CustomerRootPoint + Vector3.up * seatedRootOffset;
            transform.rotation = chair.SeatPoint.rotation;
        }
        if (!seated)
        {
            MoveToDestination();
            AnimateBody();
            if (chair && HorizontalDistance(transform.position, chair.SeatPoint.position) < .2f) SitDown();
            else if (leaving && exitRouteIndex >= exitRoute.Length && HorizontalDistance(transform.position, destination) < .25f) ResolveAndDestroy();
            return;
        }
        AnimateBody();

        frustration = Mathf.Clamp01(frustration + (frustrationGrowth - frustrationDecay) * Time.deltaTime);
        orderTimer -= Time.deltaTime;
        if (orderTimer <= 0f) ConsumeOrder();
        if (mafia && drunk >= .8f && Frustration < .4f)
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
            orderLabel.text = (mafia ? "MAFIA · " : "") + LastOrder;
            if (Camera.main) orderLabel.transform.rotation = Quaternion.LookRotation(orderLabel.transform.position - Camera.main.transform.position);
        }
    }

    void MoveToDestination()
    {
        if (leaving)
        {
            while (exitRouteIndex < exitRoute.Length && !exitRoute[exitRouteIndex]) exitRouteIndex++;
            destination = exitRouteIndex < exitRoute.Length ? exitRoute[exitRouteIndex].position : outsideEntrance ? outsideEntrance.position : destination;
            if (HorizontalDistance(transform.position, destination) < .3f && exitRouteIndex < exitRoute.Length)
            {
                exitRouteIndex++;
                return;
            }
        }
        else
        {
            if (entryRoute == null) entryRoute = new Transform[0];
            while (routeIndex < entryRoute.Length && !entryRoute[routeIndex]) routeIndex++;
            if (routeIndex < entryRoute.Length) destination = entryRoute[routeIndex].position;
            if (routeIndex < entryRoute.Length && HorizontalDistance(transform.position, destination) < .3f)
            {
                routeIndex++;
                return;
            }
            if (routeIndex >= entryRoute.Length && chair) destination = chair.CustomerRootPoint;
        }
        Vector3 current = transform.position;
        Vector3 horizontalDestination = new Vector3(destination.x, current.y, destination.z);
        Vector3 delta = horizontalDestination - current;
        if (delta.sqrMagnitude > .02f)
        {
            SetAnimation("Walk");
            transform.position = Vector3.MoveTowards(current, horizontalDestination, walkSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(delta), Time.deltaTime * 6f);
        }
    }

    static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        a.y = 0;
        b.y = 0;
        return Vector3.Distance(a, b);
    }

    public bool AssignChair(CatMafiaChair target, Transform[] waypoints, Transform[] leaveWaypoints, Transform entrance)
    {
        if (!target || !target.Reserve(this)) return false;
        chair = target;
        entryRoute = waypoints ?? new Transform[0];
        exitRoute = leaveWaypoints ?? new Transform[0];
        outsideEntrance = entrance;
        routeIndex = 0;
        exitRouteIndex = 0;
        destination = entryRoute.Length > 0 && entryRoute[0] ? entryRoute[0].position : target.SeatPoint.position;
        return true;
    }

    public void CancelBeforeSeating()
    {
        if (chair) chair.Release(this);
        chair = null;
        resolved = true;
        Destroy(gameObject);
    }

    void SitDown()
    {
        if (!chair || seated) return;
        seated = true;
        seatedRootOffset = 0f;
        transform.position = chair.CustomerRootPoint;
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
        leaving = true; seated = false; fighting = false; LastOrder = reason;
        if (chair) chair.Release(this);
        chair = null;
        routeIndex = 0;
        exitRouteIndex = 0;
        if (exitRoute.Length == 0 && outsideEntrance) exitRoute = new[] { outsideEntrance };
        destination = exitRoute.Length > 0 && exitRoute[0] ? exitRoute[0].position : outsideEntrance ? outsideEntrance.position : transform.position;
        SetAnimation("Walk");
    }

    void StartFight()
    {
        if (resolved) return;
        fighting = true; seated = false; LastOrder = "Starts a fight";
        SetAnimation("Fight");
        if (chair) chair.Release(this);
        chair = null;
        foreach (var other in FindObjectsByType<CatMafiaCustomer>())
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
        foreach (var other in FindObjectsByType<CatMafiaCustomer>())
            if (other != this) other.BeginLeave("Leaves disgusted after someone vomits");
        BeginLeave("Throws up and leaves");
    }

    IEnumerator FightExit()
    {
        yield return new WaitForSeconds(2.4f);
        BeginLeave("Leaves after the fight");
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
        if (!animator || currentAnimation == action) return;
        foreach (var parameter in animator.parameters)
            if (parameter.type == AnimatorControllerParameterType.Bool)
                animator.SetBool(parameter.name, false);
        if (!animator.HasState(0, Animator.StringToHash(action))) return;
        currentAnimation = action;
        animator.CrossFadeInFixedTime(action, .24f, 0);
    }

    void AnimateBody()
    {
        if (!visualRoot || !hasVisualRestPosition) return;
        float amplitude = seated ? .003f : 0f;
        float bob = Mathf.Sin(Time.time * 2.4f) * amplitude;
        visualRoot.localPosition = visualRestPosition + Vector3.up * bob;
    }

    static Font RuntimeFont()
    {
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
        text.font = RuntimeFont();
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
        SetFill(frustrationFill, Mathf.Pow(frustration, 1.2f));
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


