using UnityEngine;

public class EnemyTarget : MonoBehaviour
{
    public bool IsAlive { get; private set; } = true;

    private Vector3 startPos;
    private Quaternion startRot;

    void Awake()
    {
        startPos = transform.position;
        startRot = transform.rotation;
    }

    public void Die()
    {
        if (!IsAlive) return;

        IsAlive = false;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayBirdDeath();

        gameObject.SetActive(false);
        Debug.Log("Enemy down: " + name);
    }

    public void Revive()
    {
        transform.position = startPos;
        transform.rotation = startRot;
        IsAlive = true;
        gameObject.SetActive(true);
    }
}