using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Holds the single drink the black mafia cat is currently carrying. The visual follows the cat's
/// raised paw (HoldAnchor) and is kept upright. Q drops the drink on the floor.
/// </summary>
public sealed class CatMafiaDrinkCarrier : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Transform holdAnchor;

    [Header("Input")]
    [SerializeField] Key dropKey = Key.Q;
    [SerializeField] float dropCooldown = .25f;

    CatDrink currentDrink;
    GameObject heldVisual;
    float currentScale = 1f;
    float yawOffset;
    float dropReadyTime;

    public bool HasDrink => heldVisual != null;
    public CatDrink CarriedDrink => currentDrink;
    public GameObject HeldVisual => heldVisual;
    public Transform HoldAnchor => holdAnchor;

    void Awake()
    {
        if (!holdAnchor) holdAnchor = FindDeep(transform, "HoldAnchor");
    }

    void Update()
    {
        if (!HasDrink) return;
        if (Keyboard.current == null) return;
        if (Time.time >= dropReadyTime && Keyboard.current[dropKey].wasPressedThisFrame)
            Drop();
    }

    void LateUpdate()
    {
        if (!HasDrink || !heldVisual) return;
        if (holdAnchor)
        {
            heldVisual.transform.position = holdAnchor.position;
            // Stay upright and facing the same way as the cat, regardless of the paw's rotation.
            heldVisual.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + yawOffset, 0f);
        }
    }

    /// <summary>Puts a drink into the cat's paw. Fails when a drink is already being carried.</summary>
    public bool TryPickUp(CatDrink drink, GameObject visualPrefab, float scale = 1f, float carryYawOffset = 0f)
    {
        if (HasDrink || !visualPrefab) return false;
        if (!holdAnchor) holdAnchor = FindDeep(transform, "HoldAnchor");
        if (!holdAnchor) return false;

        currentDrink = drink;
        currentScale = scale;
        yawOffset = carryYawOffset;
        heldVisual = Instantiate(visualPrefab, holdAnchor);
        heldVisual.name = "Carried " + CatMafiaDrinks.DisplayName(drink);
        foreach (var collider in heldVisual.GetComponentsInChildren<Collider>(true)) Destroy(collider);
        heldVisual.transform.localScale = Vector3.one * scale;
        heldVisual.transform.position = holdAnchor.position;
        heldVisual.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + yawOffset, 0f);
        dropReadyTime = Time.time + dropCooldown;
        return true;
    }

    /// <summary>Removes the carried drink without dropping it (used after a successful serve).</summary>
    public bool Consume()
    {
        if (!HasDrink) return false;
        Destroy(heldVisual);
        heldVisual = null;
        return true;
    }

    /// <summary>Drops the carried drink on the floor in front of the cat.</summary>
    public bool Drop()
    {
        if (!HasDrink) return false;
        GameObject dropped = heldVisual;
        Vector3 floor = transform.position + transform.forward * .75f;
        floor.y = transform.position.y + .04f;
        dropped.transform.SetParent(null, true);
        dropped.transform.position = floor;
        dropped.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + yawOffset, 0f);
        dropped.transform.localScale = Vector3.one * currentScale;
        Destroy(dropped, 12f);
        CatMafiaHud.Notify("Dropped " + CatMafiaDrinks.DisplayName(currentDrink), new Color(1f, .78f, .45f));
        heldVisual = null;
        return true;
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (var child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == name) return child;
        return null;
    }
}
