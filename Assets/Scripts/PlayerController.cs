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
        }

        if (Input.GetKeyDown(KeyCode.Space))
            SendJumpServerRpc();
    }

    [ServerRpc]
    void SetKeyHeldServerRpc(int keyIndex, bool held)
    {
        FindCurrentBoulder()?.SetKeyHeld(keyIndex, held);
    }

    [ServerRpc]
    void SendJumpServerRpc()
    {
        FindCurrentBoulder()?.ReceiveJumpInput();
    }

    IRollable FindCurrentBoulder()
    {
        return Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .OfType<IRollable>()
            .FirstOrDefault();
    }
}