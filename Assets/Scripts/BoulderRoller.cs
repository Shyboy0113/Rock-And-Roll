using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Rigidbody))]
public class BoulderRoller : NetworkBehaviour, IRollable
{
    enum PushMode { Force, Rotation }

    [Header("미는 힘 (누르고 있는 동안 지속)")]
    [SerializeField] float pushForce = 15f;
    [SerializeField] float hitOffset = 0.8f;
    [SerializeField] float hitDepth = 0.5f;

    [Header("디버그: 미는 방식 (넘버패드 1=Force, 2=Rotation)")]
    [SerializeField] float rotationSpeed = 5f; // Rotation 모드에서 설정할 각속도 (rad/s, maxAngularVelocity=7 이내)

    [Header("점프 (스페이스바, 공용)")]
    [SerializeField] float jumpForce = 5f;
    [SerializeField] float jumpCooldown = 0.5f;
    [Header("공중 조종")]
    [SerializeField] float airPushForce = 3f;

    [Header("무게중심 보정")]
    [SerializeField] Vector3 centerOfMassOffset = Vector3.zero;

    readonly bool[] keyHeld = new bool[4];
    readonly Vector3[] keyDir = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left }; // 0=W,1=A,2=S,3=D 기본값 (카메라 방향 수신 전 대비)
    PushMode currentPushMode = PushMode.Force;
    Rigidbody rb;
    bool isGrounded;
    float lastJumpTime = -999f;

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

    // ===== 플레이어 카메라 기준 방향 갱신 (누르고 있는 동안 계속 호출됨) =====
    public void SetKeyDirection(int keyIndex, Vector3 worldDir)
    {
        if (keyIndex < 0 || keyIndex >= keyDir.Length) return;
        if (worldDir.sqrMagnitude < 0.0001f) return;
        keyDir[keyIndex] = worldDir.normalized;
    }

    public void ApplyExternalForce(Vector3 force)
    {
        if (IsServer) rb.AddForce(force, ForceMode.Force);
    }

    public void ReceiveJumpInput()
    {
        if (isGrounded && Time.time >= lastJumpTime + jumpCooldown)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            isGrounded = false;
            lastJumpTime = Time.time;
        }
    }

    // ===== 디버그: 넘버패드 1=Force, 2=Rotation =====
    public void SetPushMode(int modeIndex)
    {
        currentPushMode = modeIndex switch
        {
            2 => PushMode.Rotation,
            _ => PushMode.Force,
        };
        Debug.Log($"[PushMode] {name}: {currentPushMode}");
    }

    // ===== 물리 계산 (서버에서만 실행) =====
    void FixedUpdate()
    {
        if (!IsServer) return;

        for (int i = 0; i < keyHeld.Length; i++)
        {
            if (keyHeld[i]) ApplyPush(keyDir[i]);
        }
    }

    void ApplyPush(Vector3 dir)
    {
        if (isGrounded)
        {
            if (currentPushMode == PushMode.Rotation)
            {
                // 밀기 방향으로 굴러가도록 각속도를 직접 설정 (마찰로 실제 이동이 발생)
                Vector3 axis = Vector3.Cross(Vector3.up, dir).normalized;
                rb.angularVelocity = axis * rotationSpeed;
            }
            else
            {
                // 위쪽 방향 성분은 순수 회전력(토크)으로만 적용 - 선형 상승력(뜨는 느낌)을 만들지 않음
                Vector3 offset = dir * hitOffset + Vector3.down * hitDepth;
                Vector3 force = Vector3.up * pushForce;
                Vector3 torque = Vector3.Cross(offset, force);
                rb.AddTorque(torque, ForceMode.Force);
            }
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