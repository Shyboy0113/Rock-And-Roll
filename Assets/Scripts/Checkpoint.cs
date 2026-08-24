using Unity.Netcode;
using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    [SerializeField] string boulderTag = "Boulder";

    [Header("바위 교체 (선택)")]
    [SerializeField] bool swapBoulder = false;   // 이 체크포인트에서 바위 교체?
    [SerializeField] int boulderType = 0;        // 0=Boulder, 1=Sphere

    bool activated = false;

    void OnTriggerEnter(Collider other)
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
        if (activated) return;

        if (other.CompareTag(boulderTag))
        {
            activated = true;

            // 체크포인트 갱신
            CheckpointManager.Instance.SetCheckpoint(transform.position, transform.rotation);

            // 체크포인트 통과 시 키 재배정 (매 구간마다 다시 섞어서 긴장감 유지)
            if (KeyAssigner.Instance != null)
                KeyAssigner.Instance.AssignKeys();

            // 바위 교체 옵션이 켜져 있으면 교체
            if (swapBoulder && BoulderSwapper.Instance != null)
                BoulderSwapper.Instance.SwapBoulder(boulderType, transform.position);
        }
    }
}