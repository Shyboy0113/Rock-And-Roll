using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Rigidbody))]
public class BoulderRespawn : NetworkBehaviour
{
    [Header("리스폰 설정")]
    [SerializeField] float fallThreshold = -10f;

    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (!IsServer) return;  // 서버만 낙하 감지

        if (transform.position.y < fallThreshold)
            Respawn();
    }

    public void Respawn()
    {
        if (!IsServer) return;  // 트리거는 클라이언트에서도 로컬로 발동되므로 서버만 실제 복귀 처리
        if (CheckpointManager.Instance == null) return;

        // 마지막 체크포인트로 복귀
        transform.position = CheckpointManager.Instance.CurrentCheckpointPos.Value;
        transform.rotation = CheckpointManager.Instance.CurrentCheckpointRot.Value;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        RespawnedClientRpc();
    }

    [ClientRpc]
    void RespawnedClientRpc()
    {
        Debug.Log("마지막 체크포인트로 복귀했습니다.");
    }
}