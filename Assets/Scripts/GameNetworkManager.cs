using Netcode.Transports.Facepunch;
using Steamworks;
using Steamworks.Data;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public enum NetworkMode { Steam, Local }

public class GameNetworkManager : MonoBehaviour
{
    public static GameNetworkManager Instance { get; private set; }

    [Header("씬 이름")]
    [SerializeField] string gameSceneName = "Game";  // Game 씬 이름 (정확히 일치해야 함)
    
    [Header("네트워크 모드")]
    [SerializeField] NetworkMode mode = NetworkMode.Local;
    [SerializeField] string localIp = "127.0.0.1";
    [SerializeField] ushort localPort = 7777;

    [SerializeField] int maxPlayers = 4;

    FacepunchTransport steamTransport;
    public Lobby? CurrentLobby { get; private set; }

    // 현재 방 코드 (짧은 영숫자 코드로 표시)
    public string CurrentRoomCode => CurrentLobby.HasValue ? EncodeCode(CurrentLobby.Value.Id) : "";

    public NetworkMode Mode => mode;
    public void ToggleMode() => mode = (mode == NetworkMode.Steam) ? NetworkMode.Local : NetworkMode.Steam;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        steamTransport = NetworkManager.Singleton.GetComponent<FacepunchTransport>();

        SteamMatchmaking.OnLobbyCreated += OnLobbyCreated;
        SteamMatchmaking.OnLobbyEntered += OnLobbyEntered;
        SteamMatchmaking.OnLobbyMemberJoined += OnLobbyMemberJoined;
        SteamMatchmaking.OnLobbyMemberLeave += OnLobbyMemberLeave;
        SteamFriends.OnGameLobbyJoinRequested += OnGameLobbyJoinRequested;

        NetworkManager.Singleton.OnClientConnectedCallback += (clientId) =>
            Debug.Log($"[NGO] 클라이언트 연결됨! ID: {clientId}, 접속 인원: {NetworkManager.Singleton.ConnectedClients.Count}");
    }
    
    // ===== 호스트가 게임 시작 (모두 Game 씬으로) =====
    public void StartGame()
    {
        // 서버(호스트)만 씬 전환을 시작할 수 있음
        if (!NetworkManager.Singleton.IsServer)
        {
            Debug.LogWarning("호스트만 게임을 시작할 수 있습니다.");
            return;
        }

        // NGO SceneManager로 전환 → 모든 클라이언트가 함께 이동
        NetworkManager.Singleton.SceneManager.LoadScene(gameSceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
        Debug.Log($"게임 씬으로 전환: {gameSceneName}");
    }

    void OnDestroy()
    {
        SteamMatchmaking.OnLobbyCreated -= OnLobbyCreated;
        SteamMatchmaking.OnLobbyEntered -= OnLobbyEntered;
        SteamMatchmaking.OnLobbyMemberJoined -= OnLobbyMemberJoined;
        SteamMatchmaking.OnLobbyMemberLeave -= OnLobbyMemberLeave;
        SteamFriends.OnGameLobbyJoinRequested -= OnGameLobbyJoinRequested;

        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnect;
    }

    // ===== 방 코드 인코딩/디코딩 (Base36: 0-9, A-Z) =====
    static string EncodeCode(ulong id)
    {
        const string chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        if (id == 0) return "0";

        string result = "";
        while (id > 0)
        {
            result = chars[(int)(id % 36)] + result;
            id /= 36;
        }
        return result;
    }

    static ulong DecodeCode(string code)
    {
        const string chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        ulong result = 0;
        foreach (char c in code.Trim().ToUpper())
        {
            int val = chars.IndexOf(c);
            if (val < 0) return 0;  // 잘못된 문자
            result = result * 36 + (ulong)val;
        }
        return result;
    }

    // Transport를 모드에 맞게 선택
    void ApplyTransport()
    {
        var nm = NetworkManager.Singleton;
        if (mode == NetworkMode.Steam)
        {
            nm.NetworkConfig.NetworkTransport = steamTransport;
        }
        else
        {
            var utp = nm.GetComponent<UnityTransport>();
            utp.SetConnectionData(localIp, localPort);
            nm.NetworkConfig.NetworkTransport = utp;
        }
    }

    // ===== 호스트 시작 =====
    public async void StartHost()
    {
        ApplyTransport();
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;
        NetworkManager.Singleton.StartHost();

        if (mode == NetworkMode.Steam)
        {
            CurrentLobby = await SteamMatchmaking.CreateLobbyAsync(maxPlayers);
        }
        else
        {
            Debug.Log($"로컬 호스트 시작: {localIp}:{localPort}");
        }
    }

    // ===== 로컬 클라이언트 접속 (IP로) =====
    public void StartLocalClient()
    {
        mode = NetworkMode.Local;
        ApplyTransport();
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;
        NetworkManager.Singleton.StartClient();
        Debug.Log($"로컬 클라이언트 접속: {localIp}:{localPort}");
    }

    // ===== 스팀 클라이언트 접속 (SteamId로) =====
    public void StartSteamClient(SteamId hostSteamId)
    {
        mode = NetworkMode.Steam;
        ApplyTransport();
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;
        steamTransport.targetSteamId = hostSteamId;
        NetworkManager.Singleton.StartClient();
        Debug.Log($"스팀 클라이언트 접속 시도: {hostSteamId}");
    }

    // ===== 방 코드로 참가 =====
    public async void JoinByCode(string code)
    {
        ulong lobbyId = DecodeCode(code);
        if (lobbyId == 0)
        {
            Debug.LogError($"잘못된 방 코드입니다: {code}");
            return;
        }

        mode = NetworkMode.Steam;

        Lobby? joined = await SteamMatchmaking.JoinLobbyAsync(lobbyId);

        if (joined.HasValue)
            Debug.Log($"방 코드 {code} 참가 성공!");
        else
            Debug.LogError($"방 참가 실패: {code}");
    }

    public void Disconnect()
    {
        CurrentLobby?.Leave();
        CurrentLobby = null;
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.Shutdown();
    }

    // ===== Steam 콜백들 =====
    void OnLobbyCreated(Result result, Lobby lobby)
    {
        if (result != Result.OK)
        {
            Debug.LogError($"로비 생성 실패: {result}");
            return;
        }
        lobby.SetPublic();
        lobby.SetJoinable(true);
        lobby.SetData("HostSteamId", SteamClient.SteamId.ToString());
        Debug.Log($"로비 생성 성공! 로비 ID: {lobby.Id}, 방 코드: {EncodeCode(lobby.Id)}");
    }

    void OnLobbyEntered(Lobby lobby)
    {
        CurrentLobby = lobby;
        if (NetworkManager.Singleton.IsHost) return;

        if (ulong.TryParse(lobby.GetData("HostSteamId"), out ulong hostId))
            StartSteamClient(hostId);
    }

    void OnGameLobbyJoinRequested(Lobby lobby, SteamId id) => lobby.Join();

    void OnLobbyMemberJoined(Lobby lobby, Friend friend)
        => Debug.Log($"{friend.Name} 님이 입장했습니다.");

    void OnLobbyMemberLeave(Lobby lobby, Friend friend)
        => Debug.Log($"{friend.Name} 님이 퇴장했습니다.");

    void OnClientDisconnect(ulong clientId)
        => Debug.Log($"클라이언트 {clientId} 연결 끊김.");
}