using System.Collections;
using UnityEngine;

public class Chest : MonoBehaviour
{
    public float openDistance = 2f;
    public string prizeName = "Catnip";
    public int prizeAmount = 1;

    // Must match the state name in the Animator
    public string startStateName = "Start";

    // How long to keep the open chest visible before it disappears
    public float hideAfterOpenSeconds = 2f;

    // The panel that lists the rewards
    public ChestPanel panel;

    private Renderer[] renderers;
    private Collider[] colliders;
    private Animator animator;
    private Transform player;
    private bool unlocked = false;
    private bool opened = false;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);
        animator = GetComponentInChildren<Animator>();

        // Frozen and hidden until the fight is won
        if (animator != null)
            animator.speed = 0f;

        SetVisible(false);
    }

    void Start()
    {
        PlayerController p = FindFirstObjectByType<PlayerController>();
        if (p != null)
            player = p.transform;

        if (panel == null)
            panel = FindFirstObjectByType<ChestPanel>();
    }

    void Update()
    {
        if (!unlocked || opened || player == null) return;

        if (Input.GetKeyDown(KeyCode.F) && IsNearPlayer())
            Open();
    }

    // Called by FightZone when the fight is won: show the chest and play the fall
    public void Show()
    {
        unlocked = true;
        SetVisible(true);

        if (animator != null)
        {
            animator.speed = 1f;
            animator.Play(startStateName, 0, 0f);
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayChestFall();

        Debug.Log("Chest appeared");
    }

    void Open()
    {
        opened = true;

        if (animator != null)
            animator.SetTrigger("Open");

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayChestOpen();

        Inventory.Instance.Add(prizeName, prizeAmount);

        if (panel != null)
            panel.ShowRewards(prizeName, prizeAmount);

        Debug.Log("Chest opened");

        StartCoroutine(HideAfterDelay());
    }

    IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(hideAfterOpenSeconds);

        SetVisible(false);
        Debug.Log("Chest disappeared");
    }

    bool IsNearPlayer()
    {
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        return d.magnitude <= openDistance;
    }

    void OnGUI()
    {
        if (!unlocked || opened || player == null) return;
        if (!IsNearPlayer()) return;

        GUI.Label(new Rect(Screen.width / 2f - 80, Screen.height - 80, 160, 30), "Press F to open");
    }

    void SetVisible(bool on)
    {
        foreach (Renderer r in renderers) r.enabled = on;
        foreach (Collider c in colliders) c.enabled = on;
    }
}