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

    [Header("우클릭 드래그로 카메라 회전")]
    [SerializeField] float rotateSensitivity = 3f;
    [SerializeField] float minPitch = -20f;
    [SerializeField] float maxPitch = 80f;

    float findTimer;
    float yaw;
    float pitch;
    float orbitDistance;
    bool orbitInitialized;

    void InitOrbitFromOffset()
    {
        orbitDistance = Mathf.Max(offset.magnitude, 0.01f);
        Vector3 dir = offset / orbitDistance;
        pitch = Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
        yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        orbitInitialized = true;
    }

    void LateUpdate()
    {
        if (!orbitInitialized)
            InitOrbitFromOffset();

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

        // 우클릭을 누른 채 드래그하면 카메라가 대상 주위를 회전
        if (Input.GetMouseButton(1))
        {
            yaw += Input.GetAxis("Mouse X") * rotateSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * rotateSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        float pitchRad = pitch * Mathf.Deg2Rad;
        float yawRad = yaw * Mathf.Deg2Rad;
        Vector3 orbitOffset = new Vector3(
            Mathf.Cos(pitchRad) * Mathf.Sin(yawRad),
            Mathf.Sin(pitchRad),
            Mathf.Cos(pitchRad) * Mathf.Cos(yawRad)
        ) * orbitDistance;

        Vector3 desiredPosition = target.position + orbitOffset;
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