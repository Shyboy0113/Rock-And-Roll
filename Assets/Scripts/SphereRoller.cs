using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Rigidbody))]
public class SphereRoller : NetworkBehaviour, IRollable
{
    [Header("미는 힘 (누르고 있는 동안 지속)")]
    [SerializeField] float pushForce = 15f;

    [Header("점프 (스페이스바, 공용)")]
    [SerializeField] float jumpForce = 5f;

    readonly KeyCode[] playerKeys = { KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D };
    readonly bool[] keyHeld = new bool[4];
    Rigidbody rb;
    bool isGrounded;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.None;
        rb.maxAngularVelocity = 7f;
    }

    public void SetKeyHeld(int keyIndex, bool held)
    {
        if (keyIndex < 0 || keyIndex >= keyHeld.Length) return;
        keyHeld[keyIndex] = held;
    }

    public void ReceiveJumpInput()
    {
        if (isGrounded)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            isGrounded = false;
        }
    }

    void FixedUpdate()
    {
        if (!IsServer) return;

        for (int i = 0; i < playerKeys.Length; i++)
        {
            if (keyHeld[i]) ApplyPush(playerKeys[i]);
        }
    }

    void ApplyPush(KeyCode key)
    {
        Vector3 dir;
        switch (key)
        {
            case KeyCode.W: dir = Vector3.back;  break;
            case KeyCode.S: dir = Vector3.forward;     break;
            case KeyCode.A: dir = Vector3.right;     break;
            case KeyCode.D: dir = Vector3.left;    break;
            default: return;
        }

        rb.AddForce(dir * pushForce, ForceMode.Force);
    }

    void OnTriggerStay(Collider col) => isGrounded = true;
    void OnTriggerExit(Collider col) => isGrounded = false;

    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            rb.isKinematic = true;
    }
}