using UnityEngine;
using Steamworks;

public class SteamManager : MonoBehaviour
{
    public static SteamManager Instance { get; private set; }

    // 개발용 테스트 App ID (Spacewar). 나중에 실제 App ID로 교체.
    [SerializeField] uint appId = 480;

    void Awake()
    {
        // 중복 방지 + 씬 전환에도 유지
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        try
        {
            SteamClient.Init(appId, true);
            Debug.Log($"Steam 초기화 성공! 내 이름: {SteamClient.Name}, SteamID: {SteamClient.SteamId}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Steam 초기화 실패: {e.Message}");
        }
    }

    void Update()
    {
        // FacepunchTransport.Shutdown()이 "나가기" 등으로 호출되면 SteamClient.Shutdown()까지
        // 같이 불러버려서 Steam 연결이 끊기는데, SteamManager가 이걸 감지해서 되살림
        // (Steam 생명주기는 앱 전체 기준으로 SteamManager가 전담).
        if (!SteamClient.IsValid)
        {
            try
            {
                SteamClient.Init(appId, true);
                Debug.Log("Steam 연결이 끊겨서 다시 초기화했습니다.");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Steam 재초기화 실패: {e.Message}");
            }
            return;
        }

        // Steam 콜백을 매 프레임 처리 (필수)
        SteamClient.RunCallbacks();
    }

    void OnApplicationQuit()
    {
        SteamClient.Shutdown();
    }
}