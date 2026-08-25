using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Rigidbody))]
public class BoulderRoller : NetworkBehaviour, IRollable
{
    [Header("미는 힘 (누르고 있는 동안 지속)")]
    [SerializeField] float pushForce = 15f;
    [SerializeField] float hitOffset = 0.8f;
    [SerializeField] float hitDepth = 0.5f;

    [Header("점프 (스페이스바, 공용)")]
    [SerializeField] float jumpForce = 5f;
    [Header("공중 조종")]
    [SerializeField] float airPushForce = 3f;

    [Header("무게중심 보정")]
    [SerializeField] Vector3 centerOfMassOffset = Vector3.zero;

    readonly KeyCode[] playerKeys = { KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D };
    readonly bool[] keyHeld = new bool[4];
    Rigidbody rb;
    bool isGrounded;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = centerOfMassOffset;
        rb.constraints = RigidbodyConstraints.None;
        rb.maxAngularVelocity = 7f;
    }

    // ===== 플레이어가 서버에서 호출: 키를 누르고 있는지 여부 갱신 =====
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

    // ===== 물리 계산 (서버에서만 실행) =====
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
            case KeyCode.W: dir = Vector3.forward;  break;
            case KeyCode.S: dir = Vector3.back;     break;
            case KeyCode.A: dir = Vector3.left;     break;
            case KeyCode.D: dir = Vector3.right;    break;
            default: return;
        }

        if (isGrounded)
        {
            Vector3 com = rb.worldCenterOfMass;
            Vector3 hitPoint = com + dir * hitOffset + Vector3.down * hitDepth;
            Vector3 force = Vector3.up * pushForce;
            rb.AddForceAtPosition(force, hitPoint, ForceMode.Force);
        }
        else
        {
            Vector3 force = -dir * airPushForce;
            rb.AddForce(force, ForceMode.Force);
        }
    }

    void OnTriggerStay(Collider col) => isGrounded = true;
    void OnTriggerExit(Collider col) => isGrounded = false;

    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            rb.isKinematic = true;
    }
}