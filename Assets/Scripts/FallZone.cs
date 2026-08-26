using Unity.Netcode;
using UnityEngine;

// 점프맵처럼 발판 아래가 빈 공간(허공)인 구간에서, 틈으로 떨어지면
// BoulderRespawn.fallThreshold(맵 완전 이탈 기준)까지 기다리지 않고 즉시 체크포인트로 복귀시킴.
public class FallZone : MonoBehaviour
{
    [SerializeField] string boulderTag = "Boulder";

    void OnTriggerEnter(Collider other)
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
        if (!other.CompareTag(boulderTag)) return;

        other.GetComponentInParent<BoulderRespawn>()?.Respawn();
    }
}
