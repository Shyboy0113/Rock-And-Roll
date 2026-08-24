using System.Linq;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("따라갈 대상 (자동으로 현재 바위를 찾음)")]
    [SerializeField] Transform target;   // 수동 지정도 가능하지만, 없으면 자동으로 찾음

    [Header("카메라 위치")]
    [SerializeField] Vector3 offset = new Vector3(0f, 3f, -10f);
    [SerializeField] float followSpeed = 5f;

    [Header("수직 등반 시야")]
    [SerializeField] bool lookAtTarget = true;   // 켜면 카메라가 항상 바위를 바라봄 (가파른 지형에서 시야 확보용)

    [Header("바위 자동 추적")]
    [SerializeField] bool autoFindBoulder = true;  // 현재 바위를 자동으로 찾을지
    [SerializeField] float findInterval = 0.5f;    // 얼마나 자주 바위를 다시 찾을지(초)

    float findTimer;

    void LateUpdate()
    {
        // 바위가 없거나 주기적으로 현재 바위를 다시 찾기
        if (autoFindBoulder)
        {
            findTimer -= Time.deltaTime;
            if (target == null || findTimer <= 0f)
            {
                FindCurrentBoulder();
                findTimer = findInterval;
            }
        }

        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, followSpeed * Time.deltaTime);

        if (lookAtTarget)
            transform.LookAt(target);
    }

    void FindCurrentBoulder()
    {
        // 씬에서 IRollable(바위)을 찾아 target으로
        var boulder = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .OfType<IRollable>()
            .FirstOrDefault();

        if (boulder != null)
            target = ((MonoBehaviour)boulder).transform;
    }
}