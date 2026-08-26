using TMPro;
using Unity.Netcode;
using Steamworks;
using UnityEngine;

// 기존에 GameNetworkManager.OnGUI()가 그리던 로비 UI를 실제 uGUI 버튼으로 대체.
// 상태에 따라 어떤 패널을 보여줄지만 관리하고, 실제 로직은 전부 GameNetworkManager에 위임.
public class LobbyUIController : MonoBehaviour
{
    [Header("최상위 패널")]
    [SerializeField] GameObject notConnectedPanel;
    [SerializeField] GameObject connectedPanel;

    [Header("연결 전 - 모드별 패널")]
    [SerializeField] GameObject steamPanel;
    [SerializeField] GameObject localPanel;
    [SerializeField] TMP_Text modeButtonLabel;

    [Header("연결 전 - 스팀 방 코드 입력")]
    [SerializeField] TMP_InputField roomCodeInputField;

    [Header("연결 후")]
    [SerializeField] TMP_Text roomInfoText;
    [SerializeField] GameObject steamRoomPanel;
    [SerializeField] TMP_Text roomCodeDisplayText;
    [SerializeField] GameObject startGameButton;
    [SerializeField] GameObject waitingText;

    void Update()
    {
        var nm = NetworkManager.Singleton;
        bool notConnected = nm == null || (!nm.IsClient && !nm.IsServer);

        if (notConnectedPanel != null) notConnectedPanel.SetActive(notConnected);
        if (connectedPanel != null) connectedPanel.SetActive(!notConnected);

        if (GameNetworkManager.Instance == null) return;

        if (notConnected)
        {
            bool steamMode = GameNetworkManager.Instance.Mode == NetworkMode.Steam;
            if (steamPanel != null) steamPanel.SetActive(steamMode);
            if (localPanel != null) localPanel.SetActive(!steamMode);
            if (modeButtonLabel != null)
                modeButtonLabel.text = $"모드 전환 (현재: {GameNetworkManager.Instance.Mode})";
        }
        else
        {
            int connectedCount = nm.ConnectedClients.Count;
            if (roomInfoText != null)
                roomInfoText.text = $"== 대기실 ==\n접속 인원: {connectedCount}";

            bool steamRoom = GameNetworkManager.Instance.Mode == NetworkMode.Steam && GameNetworkManager.Instance.CurrentLobby.HasValue;
            if (steamRoomPanel != null) steamRoomPanel.SetActive(steamRoom);
            if (steamRoom && roomCodeDisplayText != null)
                roomCodeDisplayText.text = $"방 코드: {GameNetworkManager.Instance.CurrentRoomCode}";

            if (startGameButton != null) startGameButton.SetActive(nm.IsServer);
            if (waitingText != null) waitingText.SetActive(!nm.IsServer);
        }
    }

    // ===== 버튼 OnClick에서 호출 =====
    public void OnModeToggle() => GameNetworkManager.Instance.ToggleMode();
    public void OnHost() => GameNetworkManager.Instance.StartHost();
    public void OnLocalClient() => GameNetworkManager.Instance.StartLocalClient();

    public void OnPaste()
    {
        if (roomCodeInputField != null)
            roomCodeInputField.text = GUIUtility.systemCopyBuffer;
    }

    public void OnJoinByCode()
    {
        if (roomCodeInputField != null)
            GameNetworkManager.Instance.JoinByCode(roomCodeInputField.text);
    }

    public void OnCopyRoomCode() => GUIUtility.systemCopyBuffer = GameNetworkManager.Instance.CurrentRoomCode;

    public void OnFriendInvite()
    {
        if (GameNetworkManager.Instance.CurrentLobby.HasValue)
            SteamFriends.OpenGameInviteOverlay(GameNetworkManager.Instance.CurrentLobby.Value.Id);
    }

    public void OnStartGame() => GameNetworkManager.Instance.StartGame();
    public void OnLeave() => GameNetworkManager.Instance.Disconnect();
}
