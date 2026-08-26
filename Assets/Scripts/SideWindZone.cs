using System.Linq;
using Unity.Netcode;
using UnityEngine;

// 나선 진행률(progressMin~progressMax) 구간에 있는 동안 바위에 옆바람(접선 방향 힘)을 가함
public class SideWindZone : MonoBehaviour
{
    [Header("적용 구간 (나선 진행률 0~1)")]
    [SerializeField] float progressMin = 0.75f;
    [SerializeField] float progressMax = 1.0f;

    [Header("바람 세기")]
    [SerializeField] float windForce = 6f;
    [SerializeField] bool reverseDirection = false; // 접선 반대 방향으로 불게 하고 싶을 때

    void FixedUpdate()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
        if (MountainSpiralInfo.Instance == null) return;

        var boulder = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .OfType<IRollable>()
            .FirstOrDefault();
        if (boulder == null) return;

        Transform t = ((MonoBehaviour)boulder).transform;
        float progress = MountainSpiralInfo.Instance.GetProgress(t.position);
        if (progress < progressMin || progress > progressMax) return;

        Vector3 tangent = MountainSpiralInfo.Instance.GetTangentDirection(t.position);
        if (reverseDirection) tangent = -tangent;

        boulder.ApplyExternalForce(tangent * windForce);
    }
}
