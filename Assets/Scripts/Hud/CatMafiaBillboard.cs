using UnityEngine;

/// <summary>Keeps a TextMesh turned toward the main camera so labels stay readable while orbiting.</summary>
public sealed class CatMafiaBillboard : MonoBehaviour
{
    [SerializeField] bool lockUpright = false;

    void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam) return;
        Vector3 dir = transform.position - cam.transform.position;
        if (lockUpright) dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.LookRotation(dir);
    }
}
