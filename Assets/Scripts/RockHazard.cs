using Unity.Netcode;
using UnityEngine;

// 스폰된 낙석 하나의 수명 관리 + 나선 경로를 따라가도록 지속적으로 조향
// (일정 시간 지나거나 지형 밖으로 떨어지면 서버에서 정리)
[RequireComponent(typeof(Rigidbody))]
public class RockHazard : NetworkBehaviour
{
    [SerializeField] float lifeTime = 12f;
    [SerializeField] float fallThreshold = -20f;

    [Header("나선 경로 추종 (매 틱 내리막 방향으로 재조향)")]
    [SerializeField] float steerForce = 20f;
    [SerializeField] float spinSpeed = 6f;
    [SerializeField] float steerSampleDelta = 0.01f;

    float spawnTime;
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public override void OnNetworkSpawn()
    {
        spawnTime = Time.time;
    }

    void FixedUpdate()
    {
        if (!IsServer) return;
        if (!IsSpawned) return;

        SteerAlongSpiral();
    }

    void Update()
    {
        if (!IsServer) return;
        if (!IsSpawned) return;

        if (Time.time - spawnTime >= lifeTime || transform.position.y < fallThreshold)
            NetworkObject.Despawn(true);
    }

    // 현재 위치의 나선 진행률 앞/뒤를 살짝 샘플링해 실제 내리막 접선 방향을 구하고,
    // 그 방향으로 매 틱 힘을 계속 가해서 나선이 휘는 대로 계속 따라 내려가게 함
    void SteerAlongSpiral()
    {
        if (MountainSpiralInfo.Instance == null) return;

        float progress = MountainSpiralInfo.Instance.GetProgress(transform.position);
        Vector3 ahead = MountainSpiralInfo.Instance.GetPositionAtProgress(progress + steerSampleDelta);
        Vector3 behind = MountainSpiralInfo.Instance.GetPositionAtProgress(progress - steerSampleDelta);

        Vector3 downhill = behind - ahead;
        downhill.y = 0f;
        if (downhill.sqrMagnitude < 0.0001f) return;
        downhill.Normalize();

        rb.AddForce(downhill * steerForce, ForceMode.Force);

        // 이동 방향에 맞춰 회전시켜 실제로 굴러가는 것처럼 보이게 함
        Vector3 axis = Vector3.Cross(Vector3.up, downhill).normalized;
        rb.angularVelocity = axis * spinSpeed;
    }
}
