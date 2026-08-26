using UnityEngine;

// 나선형 산 지형과 동일한 파라미터를 들고 있어서, 다른 스크립트(바람/키 재배정 구간 등)가
// "바위가 지금 나선을 몇 % 올라왔는지"를 계산할 수 있게 해줌.
// 지형을 다시 생성할 때 이 값들도 같이 맞춰야 함.
public class MountainSpiralInfo : MonoBehaviour
{
    public static MountainSpiralInfo Instance { get; private set; }

    [SerializeField] float footprint = 460f;
    [SerializeField] float outerRadius = 210f;
    [SerializeField] float innerRadius = 8f;
    [SerializeField] float loops = 2.5f;

    float TotalThetaMax => loops * Mathf.PI * 2f;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    public Vector3 Center => transform.position + new Vector3(footprint / 2f, 0f, footprint / 2f);

    // 그 지점에서 나선을 따라 도는 방향(접선, 수평면 기준 단위벡터) - 횡풍 등에 사용
    public Vector3 GetTangentDirection(Vector3 worldPos)
    {
        Vector3 c = Center;
        Vector3 radial = new Vector3(worldPos.x - c.x, 0f, worldPos.z - c.z);
        if (radial.sqrMagnitude < 0.0001f) return Vector3.right;
        return Vector3.Cross(Vector3.up, radial).normalized;
    }

    // 월드 좌표 -> 나선 진행률(0=시작 바깥쪽, 1=정상)
    public float GetProgress(Vector3 worldPos)
    {
        Vector3 c = Center;
        float dx = worldPos.x - c.x;
        float dz = worldPos.z - c.z;
        float r = Mathf.Sqrt(dx * dx + dz * dz);

        if (r >= outerRadius) return 0f;
        if (r <= innerRadius) return 1f;

        float theta = Mathf.Atan2(dz, dx);
        if (theta < 0f) theta += Mathf.PI * 2f;

        float thetaTotalIdeal = TotalThetaMax * (outerRadius - r) / (outerRadius - innerRadius);
        float n = Mathf.Round((thetaTotalIdeal - theta) / (Mathf.PI * 2f));
        float thetaTotal = theta + n * Mathf.PI * 2f;
        thetaTotal = Mathf.Clamp(thetaTotal, 0f, TotalThetaMax);

        return thetaTotal / TotalThetaMax;
    }

    // 나선 진행률(0~1) -> 그 지점 나선 중심선의 월드 좌표 (지형 높이는 실제로 샘플링해서 얹음)
    public Vector3 GetPositionAtProgress(float t)
    {
        t = Mathf.Clamp01(t);
        float thetaTotal = t * TotalThetaMax;
        float r = outerRadius - (outerRadius - innerRadius) * t;
        float theta = thetaTotal % (Mathf.PI * 2f);

        Vector3 c = Center;
        float wx = c.x + r * Mathf.Cos(theta);
        float wz = c.z + r * Mathf.Sin(theta);

        var terrain = GetComponent<Terrain>();
        float wy = terrain != null ? terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y : c.y;

        return new Vector3(wx, wy, wz);
    }
}
