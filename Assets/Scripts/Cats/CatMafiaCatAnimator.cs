using UnityEngine;

/// <summary>
/// Procedural chibi-cat pose driver. It lives on the visual prefab root (below the customer or
/// player root) and animates the rig hierarchy (body, head, arms, legs, tail, ears, eyes) directly,
/// so the cats get walk / idle / sit / drink / carry / serve motion without imported animation clips.
/// Customer mode follows the Animator state set by CatMafiaCustomer (Sit, Walk, Drink).
/// Player mode follows the CharacterController and the carried drink.
/// </summary>
public sealed class CatMafiaCatAnimator : MonoBehaviour
{
    [Header("Rig references (auto-resolved by name when empty)")]
    [SerializeField] Animator animator;
    [SerializeField] Transform body;
    [SerializeField] Transform head;
    [SerializeField] Transform armL;
    [SerializeField] Transform armR;
    [SerializeField] Transform legL;
    [SerializeField] Transform legR;
    [SerializeField] Transform tailBase;
    [SerializeField] Transform earL;
    [SerializeField] Transform earR;
    [SerializeField] Transform eyeL;
    [SerializeField] Transform eyeR;
    [SerializeField] Transform holdAnchor;

    public Transform HoldAnchor => holdAnchor;
    public bool IsPlayerMode => playerMode;
    public bool IsShooterMode => shooterMode;

    bool playerMode;
    bool shooterMode;
    bool initialized;
    CharacterController controller;
    CatMafiaDrinkCarrier carrier;
    PlayerController shooter;

    Vector3 bodyRestPos;
    Quaternion headRest, armLRest, armRRest, legLRest, legRRest, tailRest, earLRest, earRRest;
    Vector3 eyeLRestScale, eyeRRestScale;
    Transform[] tailSegments = new Transform[0];
    Quaternion[] tailSegmentRest = new Quaternion[0];

    float seatHeightWorld = 1f;
    float sitBlend, walkBlend, runBlend, drinkBlend, carryBlend;
    float serveTimer, denyTimer;
    float phase, seed, blinkTimer, blinkTime;
    string stateName = "Walk";
    Vector3 lastPosition;
    float planarSpeed;

    void Awake()
    {
        Resolve();
    }

    void Resolve()
    {
        if (initialized) return;
        initialized = true;
        if (!animator) animator = GetComponent<Animator>();
        if (!body) body = FindDeep(transform, "Body");
        if (!head) head = FindDeep(transform, "Head");
        if (!armL) armL = FindDeep(transform, "ArmL");
        if (!armR) armR = FindDeep(transform, "ArmR");
        if (!legL) legL = FindDeep(transform, "LegL");
        if (!legR) legR = FindDeep(transform, "LegR");
        if (!tailBase) tailBase = FindDeep(transform, "Tail");
        if (!earL) earL = FindDeep(transform, "EarL");
        if (!earR) earR = FindDeep(transform, "EarR");
        if (!eyeL) eyeL = FindDeep(transform, "EyeL");
        if (!eyeR) eyeR = FindDeep(transform, "EyeR");
        if (!holdAnchor) holdAnchor = FindDeep(transform, "HoldAnchor");

        if (body) bodyRestPos = body.localPosition;
        if (head) headRest = head.localRotation;
        if (armL) armLRest = armL.localRotation;
        if (armR) armRRest = armR.localRotation;
        if (legL) legLRest = legL.localRotation;
        if (legR) legRRest = legR.localRotation;
        if (tailBase) tailRest = tailBase.localRotation;
        if (earL) earLRest = earL.localRotation;
        if (earR) earRRest = earR.localRotation;
        if (eyeL) eyeLRestScale = eyeL.localScale;
        if (eyeR) eyeRRestScale = eyeR.localScale;

        if (tailBase)
        {
            var segments = new System.Collections.Generic.List<Transform>();
            foreach (var child in tailBase.GetComponentsInChildren<Transform>(true))
                if (child != tailBase && child.name.StartsWith("TailSeg")) segments.Add(child);
            segments.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            tailSegments = segments.ToArray();
            tailSegmentRest = new Quaternion[tailSegments.Length];
            for (int i = 0; i < tailSegments.Length; i++) tailSegmentRest[i] = tailSegments[i].localRotation;
        }

        playerMode = GetComponentInParent<CatMafiaPlayerController>() != null;
        if (!playerMode)
        {
            // The shooter's playable cat uses the same visual prefab, so drive the rig from the
            // shooter's CharacterController and aim state instead of the bar's bartender script.
            shooter = GetComponentInParent<PlayerController>();
            shooterMode = shooter != null;
        }
        if (playerMode || shooterMode)
        {
            if (animator) animator.enabled = false;
            controller = GetComponentInParent<CharacterController>();
            if (playerMode) carrier = GetComponentInParent<CatMafiaDrinkCarrier>();
        }
        else if (animator)
        {
            animator.enabled = true;
        }
        seed = Random.Range(0f, 20f);
        blinkTimer = Random.Range(1.5f, 4.5f);
        lastPosition = transform.position;
    }

    /// <summary>Tells the sitting pose how high the chair seat is (world metres).</summary>
    public void SetSeatHeight(float worldSeatY)
    {
        seatHeightWorld = Mathf.Max(0.2f, worldSeatY);
    }

    /// <summary>Plays a short serving reach with the right paw.</summary>
    public void PlayServe()
    {
        serveTimer = 0.65f;
    }

    /// <summary>Plays a short "wrong drink" head shake.</summary>
    public void PlayDeny()
    {
        denyTimer = 0.55f;
    }

    void LateUpdate()
    {
        if (!initialized) Resolve();
        if (!body) return;
        float dt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);
        float t = Time.time;

        Vector3 pos = transform.position;
        Vector3 delta = pos - lastPosition;
        lastPosition = pos;
        float measuredSpeed = new Vector2(delta.x, delta.z).magnitude / dt;
        if (measuredSpeed > 25f) measuredSpeed = 0f;
        planarSpeed = Mathf.Lerp(planarSpeed, measuredSpeed, 1f - Mathf.Exp(-14f * dt));

        float targetSit = 0f, targetWalk = 0f, targetRun = 0f, targetDrink = 0f, targetCarry = 0f;
        if (shooterMode)
        {
            if (!shooter) shooter = GetComponentInParent<PlayerController>();
            if (!controller) controller = GetComponentInParent<CharacterController>();
            float speed = controller ? new Vector2(controller.velocity.x, controller.velocity.z).magnitude : planarSpeed;
            // Shooter speeds: walk 8, sprint 12. Raise the right paw while aiming the pistol in a fight.
            targetWalk = Mathf.Clamp01(speed / 0.8f);
            targetRun = Mathf.Clamp01((speed - 8.5f) / 3.5f);
            targetCarry = shooter && shooter.aimMode ? 1f : 0f;
        }
        else if (playerMode)
        {
            if (!controller) controller = GetComponentInParent<CharacterController>();
            if (!carrier) carrier = GetComponentInParent<CatMafiaDrinkCarrier>();
            float speed = controller ? new Vector2(controller.velocity.x, controller.velocity.z).magnitude : planarSpeed;
            targetWalk = Mathf.Clamp01(speed / 0.55f);
            targetRun = Mathf.Clamp01((speed - 3.9f) / 1.4f);
            targetCarry = carrier && carrier.HasDrink ? 1f : 0f;
        }
        else
        {
            if (animator && animator.isActiveAndEnabled && animator.layerCount > 0)
            {
                var st = animator.GetCurrentAnimatorStateInfo(0);
                if (st.IsName("Walk")) stateName = "Walk";
                else if (st.IsName("Sit")) stateName = "Sit";
                else if (st.IsName("Drink")) stateName = "Drink";
            }
            bool moving = stateName == "Walk" && planarSpeed > 0.12f;
            targetWalk = moving ? Mathf.Clamp01(planarSpeed / 1.1f) : 0f;
            targetSit = stateName == "Sit" || stateName == "Drink" ? 1f : 0f;
            targetDrink = stateName == "Drink" ? 1f : 0f;
        }

        sitBlend = Damp(sitBlend, targetSit, 5.5f, dt);
        walkBlend = Damp(walkBlend, targetWalk, 9f, dt);
        runBlend = Damp(runBlend, targetRun, 6f, dt);
        drinkBlend = Damp(drinkBlend, targetDrink, 7f, dt);
        carryBlend = Damp(carryBlend, targetCarry, 8f, dt);

        if (serveTimer > 0f) serveTimer = Mathf.Max(0f, serveTimer - dt);
        if (denyTimer > 0f) denyTimer = Mathf.Max(0f, denyTimer - dt);
        float serveBlend = serveTimer > 0f ? Mathf.Sin(Mathf.Clamp01(1f - serveTimer / 0.65f) * Mathf.PI) : 0f;
        float denyBlend = denyTimer > 0f ? Mathf.Sin(Mathf.Clamp01(1f - denyTimer / 0.55f) * Mathf.PI) : 0f;

        float cadence = (playerMode || shooterMode) ? Mathf.Lerp(7.2f, 11.5f, runBlend) : 7.6f;
        if (walkBlend > 0.02f) phase += dt * cadence * Mathf.Lerp(0.55f, 1f, walkBlend);

        // --- Body: sit lift, step bounce, breathing, lean ---
        float scaleY = Mathf.Max(0.0001f, transform.lossyScale.y);
        float localSeat = seatHeightWorld / scaleY;
        float sitLift = Mathf.Max(0f, localSeat - 0.31f);
        float breathe = Mathf.Sin(t * 2.1f + seed) * 0.012f;
        float stepBounce = Mathf.Abs(Mathf.Sin(phase)) * (0.05f + 0.04f * runBlend);
        float air = 0f;
        if ((playerMode || shooterMode) && controller && !controller.isGrounded)
            air = Mathf.Clamp01(Mathf.Abs(controller.velocity.y) / 8f);
        float bodyY = sitBlend * sitLift + walkBlend * stepBounce + (1f - sitBlend) * breathe - air * 0.06f;
        float lean = walkBlend * (5f + 6f * runBlend) - drinkBlend * 5f + serveBlend * 8f;
        float sway = walkBlend * Mathf.Sin(phase) * 3.2f * (1f + 0.5f * runBlend);
        body.localPosition = bodyRestPos + new Vector3(0f, bodyY, 0f);
        body.localRotation = Quaternion.Euler(lean, 0f, sway);

        // --- Legs ---
        float swing = walkBlend * Mathf.Sin(phase) * (30f + 16f * runBlend);
        float sitLeg = -60f * sitBlend - air * 22f;
        float splay = 7f * sitBlend;
        if (legL) legL.localRotation = legLRest * Quaternion.Euler(sitLeg + swing, 0f, -splay);
        if (legR) legR.localRotation = legRRest * Quaternion.Euler(sitLeg - swing, 0f, splay);

        // --- Arms ---
        float armSwing = walkBlend * Mathf.Sin(phase) * (26f + 12f * runBlend);
        if (armL) armL.localRotation = armLRest * Quaternion.Euler(-armSwing + denyBlend * -10f, 0f, 0f);
        if (armR)
        {
            float busy = Mathf.Max(carryBlend, Mathf.Max(serveBlend, drinkBlend));
            float swingR = armSwing * (1f - 0.85f * busy);
            float forward = carryBlend * 76f + serveBlend * 94f + drinkBlend * 112f;
            float inward = carryBlend * 20f + serveBlend * 12f + drinkBlend * 28f;
            armR.localRotation = armRRest * Quaternion.Euler(swingR - forward, 0f, -inward);
        }

        // --- Head ---
        float lookYaw = Mathf.Sin(t * 0.55f + seed) * 7f * (1f - 0.6f * walkBlend) * (1f - 0.5f * drinkBlend);
        float headX = walkBlend * Mathf.Sin(phase * 2f) * 2.5f - drinkBlend * 16f + serveBlend * 5f + sitBlend * 2f;
        float headZ = Mathf.Sin(t * 0.8f + seed * 2f) * 1.8f;
        float denyShake = 0f;
        if (denyTimer > 0f)
        {
            float u = 1f - denyTimer / 0.55f;
            denyShake = Mathf.Sin(u * Mathf.PI * 4f) * 20f * Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
        }
        if (head) head.localRotation = Quaternion.Euler(headX, lookYaw + denyShake, headZ) * headRest;

        // --- Ears ---
        float earTwitch = Mathf.Sin(t * 2.3f + seed * 3f) * 2.5f + walkBlend * Mathf.Sin(phase * 2f + 0.6f) * 4f;
        float earFlatten = denyBlend * 16f + drinkBlend * 6f + sitBlend * 3f;
        if (earL) earL.localRotation = earLRest * Quaternion.Euler(0f, 0f, earTwitch + earFlatten);
        if (earR) earR.localRotation = earRRest * Quaternion.Euler(0f, 0f, -earTwitch - earFlatten);

        // --- Eyes: blinking (closed while happily drinking) ---
        blinkTimer -= dt;
        if (blinkTimer <= 0f)
        {
            blinkTimer = Random.Range(2.2f, 5.2f);
            blinkTime = 0.16f;
        }
        float blink = 1f;
        if (blinkTime > 0f)
        {
            blinkTime -= dt;
            float u = 1f - Mathf.Clamp01(blinkTime / 0.16f);
            blink = 1f - Mathf.Sin(u * Mathf.PI) * 0.9f;
        }
        if (drinkBlend > 0.5f) blink = Mathf.Min(blink, 0.2f);
        if (eyeL) eyeL.localScale = new Vector3(eyeLRestScale.x, eyeLRestScale.y * blink, eyeLRestScale.z);
        if (eyeR) eyeR.localScale = new Vector3(eyeRRestScale.x, eyeRRestScale.y * blink, eyeRRestScale.z);

        // --- Tail ---
        if (tailBase)
        {
            float wag = Mathf.Sin(t * 1.7f + seed) * 10f + walkBlend * Mathf.Sin(phase * 0.5f) * 10f;
            float lift = Mathf.Sin(t * 1.3f + seed * 1.7f) * 5f + sitBlend * 14f + drinkBlend * 10f;
            tailBase.localRotation = tailRest * Quaternion.Euler(lift, wag, 0f);
        }
        for (int i = 0; i < tailSegments.Length; i++)
        {
            if (!tailSegments[i]) continue;
            float s = Mathf.Sin(t * 1.9f + seed + i * 0.7f) * (5f + 2.5f * i);
            tailSegments[i].localRotation = tailSegmentRest[i] * Quaternion.Euler(0f, s, 0f);
        }
    }

    static float Damp(float current, float target, float sharpness, float dt)
    {
        return Mathf.Lerp(current, target, 1f - Mathf.Exp(-sharpness * dt));
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (var child in root.GetComponentsInChildren<Transform>(true))
            if (child != root && child.name == name) return child;
        return null;
    }
}
