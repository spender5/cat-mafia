using UnityEngine;

public class PlayerRespawn : MonoBehaviour
{
    private Vector3 startPos;
    private Quaternion startRot;
    private CharacterController controller;

    void Awake()
    {
        startPos = transform.position;
        startRot = transform.rotation;
        controller = GetComponent<CharacterController>();
    }

    public void Teleport()
    {
        // The Character Controller must be off while moving the cat, or Unity pushes it back
        if (controller != null) controller.enabled = false;
        transform.position = startPos;
        transform.rotation = startRot;
        if (controller != null) controller.enabled = true;
    }
}