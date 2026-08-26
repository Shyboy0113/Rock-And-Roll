using System.Linq;
using Unity.Netcode;
using UnityEngine;

// 나선 진행률(progressMin~progressMax) 구간에 있는 동안, 체크포인트와 별개로
// 일정 주기마다 KeyAssigner로 키를 추가로 재배정해서 그 구간만 더 정신없게 만듦
public class KeyReshuffleZone : MonoBehaviour
{
    [Header("적용 구간 (나선 진행률 0~1)")]
    [SerializeField] float progressMin = 0.25f;
    [SerializeField] float progressMax = 0.5f;

    [Header("재배정 주기(초)")]
    [SerializeField] float reshuffleInterval = 6f;

    float timer;
    bool wasInZone;

    void FixedUpdate()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
        if (MountainSpiralInfo.Instance == null || KeyAssigner.Instance == null) return;

        var boulder = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .OfType<IRollable>()
            .FirstOrDefault();
        if (boulder == null) return;

        Transform t = ((MonoBehaviour)boulder).transform;
        float progress = MountainSpiralInfo.Instance.GetProgress(t.position);
        bool inZone = progress >= progressMin && progress <= progressMax;

        if (inZone && !wasInZone)
            timer = reshuffleInterval; // 구간 진입 시 바로 섞지 않고 한 주기 기다렸다가 시작
        wasInZone = inZone;

        if (!inZone) return;

        timer -= Time.fixedDeltaTime;
        if (timer <= 0f)
        {
            KeyAssigner.Instance.AssignKeys();
            timer = reshuffleInterval;
        }
    }
}
