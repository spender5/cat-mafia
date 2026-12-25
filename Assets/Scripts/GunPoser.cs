using UnityEngine;

public class GunPoser : MonoBehaviour
{
    public Transform gun;
    public Animator animator;

    [Header("Idle (standing, gun up)")]
    public Vector3 idlePosition = new Vector3(-0.01f, 0.05f, 0.04f);
    public Vector3 idleRotation = new Vector3(45f, 90f, -15f);

    [Header("Walking forward (Pistol Walk)")]
    public Vector3 walkPosition = new Vector3(-0.01f, 0.05f, 0.04f);
    public Vector3 walkRotation = new Vector3(45f, 90f, -15f);

    [Header("Walking backward (Pistol Walk Backward)")]
    public Vector3 backwardPosition = new Vector3(-0.01f, 0.05f, 0.04f);
    public Vector3 backwardRotation = new Vector3(45f, 90f, -15f);

    [Header("Shooting")]
    public Vector3 shootPosition = new Vector3(-0.01f, 0.05f, 0.04f);
    public Vector3 shootRotation = new Vector3(45f, 90f, -15f);

    public string shootStateName = "Shooting";
    public float blendSpeed = 10f;

    void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    void LateUpdate()
    {
        if (gun == null || !gun.gameObject.activeInHierarchy) return;

        Vector3 targetPos;
        Vector3 targetRot;

        if (animator != null && animator.GetCurrentAnimatorStateInfo(0).IsName(shootStateName))
        {
            targetPos = shootPosition;
            targetRot = shootRotation;
        }
        else if (animator != null && animator.GetBool("Backward"))
        {
            targetPos = backwardPosition;
            targetRot = backwardRotation;
        }
        else
        {
            bool moving = animator != null && animator.GetFloat("Speed") > 0.1f;
            targetPos = moving ? walkPosition : idlePosition;
            targetRot = moving ? walkRotation : idleRotation;
        }

        float t = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);
        gun.localPosition = Vector3.Lerp(gun.localPosition, targetPos, t);
        gun.localRotation = Quaternion.Slerp(gun.localRotation, Quaternion.Euler(targetRot), t);
    }
}
