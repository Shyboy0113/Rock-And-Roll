using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Rigidbody))]
public class SphereRoller : NetworkBehaviour, IRollable
{
    enum PushMode { Default, TapImpulse, TapForce, HoldImpulseCooldown, HoldForceCooldown }

    [Header("미는 힘 (누르고 있는 동안 지속)")]
    [SerializeField] float pushForce = 15f;

    [Header("디버그: 미는 힘 방식 (넘버패드 1~4)")]
    [SerializeField] float pushCooldown = 0.5f;

    [Header("점프 (스페이스바, 공용)")]
    [SerializeField] float jumpForce = 5f;

    readonly KeyCode[] playerKeys = { KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D };
    readonly bool[] keyHeld = new bool[4];
    readonly bool[] prevKeyHeld = new bool[4];
    readonly float[] lastPushTime = { -999f, -999f, -999f, -999f };
    PushMode currentPushMode = PushMode.Default;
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

    public void SetKeyDirection(int keyIndex, Vector3 worldDir)
    {
        // 더 이상 사용하지 않는 바위 스타일이라 고정 방향(W/A/S/D)을 그대로 유지
    }

    public void ApplyExternalForce(Vector3 force)
    {
        if (IsServer) rb.AddForce(force, ForceMode.Force);
    }

    public void ReceiveJumpInput()
    {
        if (isGrounded)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            isGrounded = false;
        }
    }

    // ===== 디버그: 넘버패드 1~4로 미는 힘 방식 전환 =====
    public void SetPushMode(int modeIndex)
    {
        currentPushMode = modeIndex switch
        {
            1 => PushMode.TapImpulse,
            2 => PushMode.TapForce,
            3 => PushMode.HoldImpulseCooldown,
            4 => PushMode.HoldForceCooldown,
            _ => PushMode.Default,
        };
        Debug.Log($"[PushMode] {name}: {currentPushMode}");
    }

    void FixedUpdate()
    {
        if (!IsServer) return;

        for (int i = 0; i < playerKeys.Length; i++)
        {
            bool justPressed = keyHeld[i] && !prevKeyHeld[i];
            if (keyHeld[i]) ApplyPush(i, playerKeys[i], justPressed);
            prevKeyHeld[i] = keyHeld[i];
        }
    }

    void ApplyPush(int keyIndex, KeyCode key, bool justPressed)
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

        switch (currentPushMode)
        {
            case PushMode.Default:
                rb.AddForce(dir * pushForce, ForceMode.Force);
                break;
            case PushMode.TapImpulse:
                if (justPressed)
                    rb.AddForce(dir * pushForce, ForceMode.Impulse);
                break;
            case PushMode.TapForce:
                if (justPressed)
                    rb.AddForce(dir * pushForce, ForceMode.Force);
                break;
            case PushMode.HoldImpulseCooldown:
                if (Time.time >= lastPushTime[keyIndex] + pushCooldown)
                {
                    rb.AddForce(dir * pushForce, ForceMode.Impulse);
                    lastPushTime[keyIndex] = Time.time;
                }
                break;
            case PushMode.HoldForceCooldown:
                if (Time.time >= lastPushTime[keyIndex] + pushCooldown)
                {
                    rb.AddForce(dir * pushForce, ForceMode.Force);
                    lastPushTime[keyIndex] = Time.time;
                }
                break;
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