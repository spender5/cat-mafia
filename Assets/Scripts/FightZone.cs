using System.Collections.Generic;
using UnityEngine;

public class FightZone : MonoBehaviour
{
    public enum Result { None, Win, Lose }

    public GameObject gun;
    public CameraFollow cameraFollow;

    [Header("Rules")]
    public float fightTime = 30f;
    public float graceTime = 3f;

    [Header("State (read only)")]
    public bool fightStarted = false;
    public bool fightWon = false;
    public float timeLeft = 0f;
    public Result lastResult = Result.None;

    private readonly List<EnemyTarget> enemies = new List<EnemyTarget>();
    private Animator playerAnimator;
    private PlayerController lastPlayer;
    private bool playerInside = false;
    private float leftTimer = 0f;

    private Chest chest;
    private SceneFader fader;

    // Radius of the circle, taken from the cylinder's collider
    public float Radius
    {
        get
        {
            CapsuleCollider cap = GetComponent<CapsuleCollider>();
            float r = cap != null ? cap.radius : 0.5f;
            return r * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);
        }
    }

    void Start()
    {
        if (cameraFollow == null)
            cameraFollow = FindFirstObjectByType<CameraFollow>();

        chest = FindFirstObjectByType<Chest>();
        fader = FindFirstObjectByType<SceneFader>();

        // Collect every enemy inside the circle
        foreach (EnemyTarget e in FindObjectsByType<EnemyTarget>(FindObjectsSortMode.None))
        {
            Vector3 d = e.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude <= Radius)
                enemies.Add(e);
        }

        Debug.Log("Enemies in zone: " + enemies.Count);
    }

    void Update()
    {
        // The cat left during a fight: count the grace period
        if (fightStarted && !playerInside)
        {
            leftTimer += Time.deltaTime;
            if (leftTimer >= graceTime)
                ResetFight(false, false);
            return;
        }

        if (!fightStarted || fightWon) return;

        // All enemies dead: win
        if (CountAlive() == 0)
        {
            fightWon = true;
            fightStarted = false;
            lastResult = Result.Win;
            Debug.Log("Fight won!");
            ExitFightVisuals();

            if (chest != null) chest.Show();
            return;
        }

        // Timer running out: lose, revive enemies, fade, and teleport the cat back
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            Debug.Log("Time's up. Fight lost.");
            PlayerRespawn respawn = lastPlayer != null ? lastPlayer.GetComponent<PlayerRespawn>() : null;

            ResetFight(false, true);

            if (fader != null)
                fader.FadeAndRespawn(respawn);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null) return;

        playerInside = true;
        lastPlayer = player;
        leftTimer = 0f;

        if (fightStarted || fightWon) return;

        StartFight(player);
    }

    void OnTriggerExit(Collider other)
    {
        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null) return;

        playerInside = false;
        leftTimer = 0f;
    }

    void StartFight(PlayerController player)
    {
        fightStarted = true;
        timeLeft = fightTime;
        Debug.Log("Fight started");

        playerAnimator = player.GetComponentInChildren<Animator>();
        if (playerAnimator != null)
            playerAnimator.SetBool("Armed", true);

        if (gun != null)
            gun.SetActive(true);

        if (cameraFollow != null)
            cameraFollow.aimMode = true;

        if (AudioManager.Instance != null)
            AudioManager.Instance.StartFightMusic();
    }

    // Bring every enemy back and leave the fight.
    // showLose: set the lose message and play the lose sound (only for a timeout).
    // retryIfInside: restart right away if the cat is still in the circle.
    void ResetFight(bool retryIfInside, bool showLose)
    {
        fightStarted = false;
        timeLeft = 0f;
        Debug.Log("Fight reset");

        if (showLose)
        {
            lastResult = Result.Lose;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayLose();
        }

        foreach (EnemyTarget e in enemies)
            e.Revive();

        ExitFightVisuals();

        if (retryIfInside && playerInside && lastPlayer != null)
            StartFight(lastPlayer);
    }

    void ExitFightVisuals()
    {
        if (playerAnimator != null)
            playerAnimator.SetBool("Armed", false);

        if (gun != null)
            gun.SetActive(false);

        if (cameraFollow != null)
            cameraFollow.aimMode = false;

        if (AudioManager.Instance != null)
            AudioManager.Instance.StopFightMusic();
    }

    int CountAlive()
    {
        int alive = 0;
        foreach (EnemyTarget e in enemies)
            if (e.IsAlive) alive++;
        return alive;
    }
}