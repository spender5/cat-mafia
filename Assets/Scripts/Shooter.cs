using UnityEngine;

public class Shooter : MonoBehaviour
{
    public float range = 50f;

    // Tag on the top-level enemy object
    public string enemyTag = "Rat";

    // Found automatically if left empty
    public FightZone fightZone;

    void Awake()
    {
        if (fightZone == null)
            fightZone = FindFirstObjectByType<FightZone>();
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (fightZone == null || !fightZone.fightStarted)
            {
                Debug.Log("Shot blocked: fight not active");
                return;
            }

            Shoot();
        }
    }

    void Shoot()
    {
        // The gunshot plays on every shot, hit or miss
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayGunshot();

        Camera cam = Camera.main;
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        RaycastHit[] hits = Physics.RaycastAll(ray, range);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform.IsChildOf(transform))
                continue;
            if (hit.collider.isTrigger)
                continue;

            Debug.Log("Hit: " + hit.collider.name);

            EnemyTarget enemy = hit.collider.GetComponent<EnemyTarget>();
            if (enemy != null && hit.collider.CompareTag(enemyTag))
                enemy.Die();

            break;
        }
    }
}