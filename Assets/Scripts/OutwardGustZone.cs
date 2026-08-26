using System.Linq;
using Unity.Netcode;
using UnityEngine;

// 나선 진행률(progressMin~progressMax) 구간, 즉 정상 근처에 있는 동안
// 일정 주기로(gustPeriod 중 gustActiveDuration만) 나선 중심 기준 바깥쪽(낙사 방향)으로 바위를 밀어낸다.
// SideWindZone과 동일하게 IRollable.ApplyExternalForce를 통해 서버 권위로만 실제 힘이 적용된다.
public class OutwardGustZone : MonoBehaviour
{
    [Header("적용 구간 (나선 진행률 0~1, 정상에 가까울수록 1)")]
    [SerializeField] float progressMin = 0.85f;
    [SerializeField] float progressMax = 1.0f;

    [Header("돌풍 세기")]
    [SerializeField] float windForce = 12f;

    [Header("돌풍 주기 (gustPeriod 중 gustActiveDuration 동안만 바람이 붐)")]
    [SerializeField] float gustPeriod = 6f;
    [SerializeField] float gustActiveDuration = 2f;

    void FixedUpdate()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
        if (MountainSpiralInfo.Instance == null) return;

        // 돌풍 주기 판정: 이 구간 동안이 아니면 조용히 대기
        if (Time.time % gustPeriod >= gustActiveDuration) return;

        var boulder = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .OfType<IRollable>()
            .FirstOrDefault();
        if (boulder == null) return;

        Transform t = ((MonoBehaviour)boulder).transform;
        float progress = MountainSpiralInfo.Instance.GetProgress(t.position);
        if (progress < progressMin || progress > progressMax) return;

        Vector3 outward = t.position - MountainSpiralInfo.Instance.Center;
        outward.y = 0f;
        if (outward.sqrMagnitude < 0.0001f) return;
        outward.Normalize();

        boulder.ApplyExternalForce(outward * windForce);
    }
}
