using System.Linq;
using Unity.Netcode;
using UnityEngine;

public class PlayerController : NetworkBehaviour
{
    // 배정된 키들 (비트마스크: W=1, A=2, S=4, D=8)
    public NetworkVariable<int> AssignedKeyMask = new NetworkVariable<int>(
        0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public static readonly KeyCode[] KeyTable = { KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D };

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
            Debug.Log($"[내 플레이어] 스폰됨! ClientId: {OwnerClientId}");
        AssignedKeyMask.OnValueChanged += OnKeyAssigned;
    }

    public override void OnNetworkDespawn()
    {
        AssignedKeyMask.OnValueChanged -= OnKeyAssigned;
    }

    void OnKeyAssigned(int oldMask, int newMask)
    {
        string owner = IsOwner ? "내" : $"플레이어 {OwnerClientId}의";
        string keys = "";
        for (int i = 0; i < 4; i++)
            if ((newMask & (1 << i)) != 0) keys += KeyTable[i] + " ";
        Debug.Log($"[{owner} 키 배정] → {keys}");
    }

    // 이 플레이어가 특정 키를 가졌는지
    public bool HasKey(int keyIndex)
    {
        return (AssignedKeyMask.Value & (1 << keyIndex)) != 0;
    }

    void Update()
    {
        if (!IsOwner) return;

        // 내가 가진 키들 중에 눌리거나 뗀 순간(상태 변화)에만 전달
        for (int i = 0; i < KeyTable.Length; i++)
        {
            if (!HasKey(i)) continue;
            if (Input.GetKeyDown(KeyTable[i]))
                SetKeyHeldServerRpc(i, true);
            else if (Input.GetKeyUp(KeyTable[i]))
                SetKeyHeldServerRpc(i, false);

            // 누르고 있는 동안 내 카메라 기준 방향을 계속 갱신 (회전한 카메라를 따라감)
            if (Input.GetKey(KeyTable[i]))
                SendKeyDirectionServerRpc(i, CameraRelativeDirection(i));
        }

        if (Input.GetKeyDown(KeyCode.Space))
            SendJumpServerRpc();

        // ===== 공용 안전장치: R키로 마지막 체크포인트(세이브 포인트)로 즉시 복귀 =====
        if (Input.GetKeyDown(KeyCode.R))
            RespawnToCheckpointServerRpc();

        // ===== 디버그: 넘버패드 1=Force, 2=Rotation =====
        if (Input.GetKeyDown(KeyCode.Keypad1))
            SetPushModeServerRpc(1);
        else if (Input.GetKeyDown(KeyCode.Keypad2))
            SetPushModeServerRpc(2);

        // ===== 디버그: 넘버패드 6/7로 바위 스타일 교체 =====
        if (Input.GetKeyDown(KeyCode.Keypad6))
            SwapBoulderServerRpc(0); // 울퉁불퉁 바위
        else if (Input.GetKeyDown(KeyCode.Keypad7))
            SwapBoulderServerRpc(1); // 공
    }

    [ServerRpc]
    void SetKeyHeldServerRpc(int keyIndex, bool held)
    {
        FindCurrentBoulder()?.SetKeyHeld(keyIndex, held);
    }

    // 내 카메라의 수평 방향을 기준으로 W/A/S/D에 해당하는 월드 방향 계산
    Vector3 CameraRelativeDirection(int keyIndex)
    {
        var cam = Camera.main;
        Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
        Vector3 right = cam != null ? cam.transform.right : Vector3.right;
        fwd.y = 0f;
        right.y = 0f;
        fwd = fwd.sqrMagnitude > 0.0001f ? fwd.normalized : Vector3.forward;
        right = right.sqrMagnitude > 0.0001f ? right.normalized : Vector3.right;

        switch (keyIndex)
        {
            case 0: return -fwd;   // W
            case 1: return right;  // A
            case 2: return fwd;    // S
            case 3: return -right; // D
            default: return Vector3.forward;
        }
    }

    [ServerRpc]
    void SendKeyDirectionServerRpc(int keyIndex, Vector3 worldDir)
    {
        FindCurrentBoulder()?.SetKeyDirection(keyIndex, worldDir);
    }

    [ServerRpc]
    void SendJumpServerRpc()
    {
        FindCurrentBoulder()?.ReceiveJumpInput();
    }

    [ServerRpc]
    void RespawnToCheckpointServerRpc()
    {
        var boulder = FindCurrentBoulder();
        if (boulder == null) return;
        ((MonoBehaviour)boulder).GetComponent<BoulderRespawn>()?.Respawn();
    }

    [ServerRpc]
    void SetPushModeServerRpc(int mode)
    {
        FindCurrentBoulder()?.SetPushMode(mode);
    }

    [ServerRpc]
    void SwapBoulderServerRpc(int boulderType)
    {
        var boulder = FindCurrentBoulder();
        if (boulder == null || BoulderSwapper.Instance == null) return;

        Vector3 pos = ((MonoBehaviour)boulder).transform.position;
        BoulderSwapper.Instance.SwapBoulder(boulderType, pos);
    }

    IRollable FindCurrentBoulder()
    {
        return Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .OfType<IRollable>()
            .FirstOrDefault();
    }
}