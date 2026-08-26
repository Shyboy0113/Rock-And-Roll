using UnityEngine;
using Unity.Netcode;

public class GoalZone : NetworkBehaviour
{
    [SerializeField] string boulderTag = "Boulder";
    bool cleared = false;

    void OnTriggerEnter(Collider other)
    {
        if (!IsServer) return;
        if (cleared) return;

        if (other.CompareTag(boulderTag))
        {
            cleared = true;
            // 게임 흐름 매니저에 클리어 알림
            if (GameFlowManager.Instance != null)
                GameFlowManager.Instance.GameClear();
        }
    }
}