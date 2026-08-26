using Unity.Netcode;
using UnityEngine;

public class CheckpointManager : NetworkBehaviour
{
    public static CheckpointManager Instance { get; private set; }

    // 현재 체크포인트 위치/회전 (서버가 갱신, 모두 동기화)
    public NetworkVariable<Vector3> CurrentCheckpointPos = new NetworkVariable<Vector3>(
        Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<Quaternion> CurrentCheckpointRot = new NetworkVariable<Quaternion>(
        Quaternion.identity, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    // 시작 지점 (첫 체크포인트 도달 전 기본 복귀 위치)
    [SerializeField] Transform startPoint;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        // 서버가 시작 지점을 초기 체크포인트로 설정
        if (IsServer && startPoint != null)
        {
            CurrentCheckpointPos.Value = startPoint.position;
            CurrentCheckpointRot.Value = startPoint.rotation;
        }
    }

    // 서버에서 호출: 체크포인트 갱신
    public void SetCheckpoint(Vector3 pos, Quaternion rot)
    {
        if (!IsServer) return;
        CurrentCheckpointPos.Value = pos;
        CurrentCheckpointRot.Value = rot;
        Debug.Log($"체크포인트 갱신: {pos}");
    }
}