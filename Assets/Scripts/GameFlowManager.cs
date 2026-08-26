using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class GameFlowManager : NetworkBehaviour
{
    public static GameFlowManager Instance { get; private set; }

    [SerializeField] string lobbySceneName = "Lobby";
    [SerializeField] float returnDelay = 3f;  // 클리어 후 대기실 복귀까지 시간

    bool gameEnded = false;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    // 서버에서 호출: 게임 클리어
    public void GameClear()
    {
        if (!IsServer) return;
        if (gameEnded) return;
        gameEnded = true;

        // 모두에게 클리어 알림
        GameClearClientRpc();

        // 잠깐 뒤 대기실로 복귀
        StartCoroutine(ReturnToLobbyAfterDelay());
    }

    [ClientRpc]
    void GameClearClientRpc()
    {
        Debug.Log("게임 클리어! 잠시 후 대기실로 돌아갑니다.");
        // 여기서 클리어 UI를 켜면 모두에게 표시됨 (나중에)
    }

    IEnumerator ReturnToLobbyAfterDelay()
    {
        yield return new WaitForSeconds(returnDelay);

        // 모두 함께 대기실 씬으로
        NetworkManager.Singleton.SceneManager.LoadScene(
            lobbySceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
    }
}