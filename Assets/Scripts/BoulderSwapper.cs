using Unity.Netcode;
using UnityEngine;
using System.Linq;

public class BoulderSwapper : NetworkBehaviour
{
    public static BoulderSwapper Instance { get; private set; }

    [Header("바위 프리팹들")]
    [SerializeField] GameObject boulderPrefab;   // 울퉁불퉁 바위
    [SerializeField] GameObject spherePrefab;    // 공

    NetworkObject currentBoulder;  // 현재 바위 추적

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    // 서버에서 호출: 특정 위치에 특정 바위로 교체
    public void SwapBoulder(int boulderType, Vector3 position)
    {
        if (!IsServer) return;

        // 씬에 있는 모든 바위(IRollable)를 찾아서 제거
        var existingBoulders = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .OfType<IRollable>();
        foreach (var b in existingBoulders)
        {
            var netObj = ((MonoBehaviour)b).GetComponent<NetworkObject>();
            if (netObj != null && netObj.IsSpawned)
                netObj.Despawn(true);
        }

        // 새 바위 생성
        GameObject prefab = (boulderType == 0) ? boulderPrefab : spherePrefab;
        GameObject newBoulder = Instantiate(prefab, position, Quaternion.identity);
        newBoulder.GetComponent<NetworkObject>().Spawn(true);

        Debug.Log($"바위 교체됨: 타입 {boulderType}");
    }

    // 현재 바위 등록 (씬 시작 시 이미 있는 바위를 추적하려면)
    public void RegisterInitialBoulder(NetworkObject boulder)
    {
        currentBoulder = boulder;
    }
}