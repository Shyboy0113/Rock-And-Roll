using System.Linq;
using Unity.Netcode;
using UnityEngine;

// 1구간(진행률 0~0.25)에 플레이어가 있는 동안, 주기적으로 위쪽에서 낙석을 굴려보냄
public class RockslideSpawner : MonoBehaviour
{
    [Header("적용 구간 (나선 진행률 0~1)")]
    [SerializeField] float progressMin = 0f;
    [SerializeField] float progressMax = 0.25f;

    [Header("스폰 주기(초, 최소~최대 랜덤)")]
    [SerializeField] float intervalMin = 4f;
    [SerializeField] float intervalMax = 7f;

    [Header("스폰 위치")]
    [SerializeField] float lookaheadProgress = 0.04f; // 플레이어보다 이만큼 앞(위쪽)에 스폰
    [SerializeField] float lateralRange = 5f;          // 길 폭 안에서 좌우 랜덤 오프셋

    [Header("낙석 속도")]
    [SerializeField] float initialSpeed = 8f;

    [SerializeField] GameObject rockPrefab;

    float timer;

    void Start()
    {
        timer = Random.Range(intervalMin, intervalMax);
    }

    void Update()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
        if (MountainSpiralInfo.Instance == null || rockPrefab == null) return;

        var boulder = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .OfType<IRollable>()
            .FirstOrDefault();
        if (boulder == null) return;

        Transform t = ((MonoBehaviour)boulder).transform;
        float progress = MountainSpiralInfo.Instance.GetProgress(t.position);
        if (progress < progressMin || progress > progressMax) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Random.Range(intervalMin, intervalMax);

        SpawnRock(progress);
    }

    void SpawnRock(float playerProgress)
    {
        float spawnProgress = Mathf.Clamp(playerProgress + lookaheadProgress, progressMin, progressMax);
        Vector3 center = MountainSpiralInfo.Instance.GetPositionAtProgress(spawnProgress);

        // 길 폭 안에서 좌우(반지름 방향)로 랜덤 오프셋
        Vector3 radialDir = (center - MountainSpiralInfo.Instance.Center);
        radialDir.y = 0f;
        radialDir = radialDir.sqrMagnitude > 0.0001f ? radialDir.normalized : Vector3.right;
        float lateral = Random.Range(-lateralRange, lateralRange);
        Vector3 spawnPos = center + radialDir * lateral + Vector3.up * 3f;

        // 내리막 방향(진행률이 줄어드는 쪽) 계산
        Vector3 ahead = MountainSpiralInfo.Instance.GetPositionAtProgress(spawnProgress + 0.01f);
        Vector3 behind = MountainSpiralInfo.Instance.GetPositionAtProgress(spawnProgress - 0.01f);
        Vector3 downhill = (behind - ahead);
        downhill.y = 0f;
        downhill = downhill.sqrMagnitude > 0.0001f ? downhill.normalized : Vector3.forward;

        GameObject rock = Instantiate(rockPrefab, spawnPos, Random.rotation);
        var netObj = rock.GetComponent<NetworkObject>();
        netObj.Spawn(true);

        var rb = rock.GetComponent<Rigidbody>();
        rb.linearVelocity = downhill * initialSpeed;
    }
}
