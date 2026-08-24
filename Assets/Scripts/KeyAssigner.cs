using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class KeyAssigner : NetworkBehaviour
{
    public static KeyAssigner Instance { get; private set; }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        // 서버에서만, 잠깐 기다린 뒤 자동 배정
        if (IsServer)
            StartCoroutine(AutoAssignWhenReady());
    }

    IEnumerator AutoAssignWhenReady()
    {
        // 플레이어 오브젝트들이 다 스폰될 시간을 잠깐 줌
        yield return new WaitForSeconds(1f);
        AssignKeys();
    }

    public void AssignKeys()
    {
        if (!IsServer) return;

        var clients = NetworkManager.Singleton.ConnectedClientsList;
        int playerCount = clients.Count;
        if (playerCount == 0) return;

        // 4개 키(0,1,2,3)를 섞기
        List<int> keys = new List<int> { 0, 1, 2, 3 };
        Shuffle(keys);

        // 각 플레이어가 몇 개씩 가질지 계산
        // 예: 3명이면 4/3 = 1개씩 + 나머지 1개를 앞사람에게 → 2/1/1
        int[] keyCountPer = new int[playerCount];
        for (int i = 0; i < 4; i++)
            keyCountPer[i % playerCount]++;   // 키를 플레이어에게 순환 분배

        // 섞인 키를 순서대로 각 플레이어에게 할당
        int keyPos = 0;
        for (int p = 0; p < playerCount; p++)
        {
            int mask = 0;
            for (int c = 0; c < keyCountPer[p]; c++)
            {
                mask |= (1 << keys[keyPos]);  // 이 키를 마스크에 추가
                keyPos++;
            }

            var player = clients[p].PlayerObject.GetComponent<PlayerController>();
            if (player != null)
                player.AssignedKeyMask.Value = mask;
        }

        Debug.Log($"키 배정 완료! (인원: {playerCount})");
    }

    void Shuffle(List<int> list)
    {
        for (int n = list.Count - 1; n > 0; n--)
        {
            int k = Random.Range(0, n + 1);
            (list[n], list[k]) = (list[k], list[n]);
        }
    }

    // 테스트용 수동 배정은 남겨둠 (R키로 다시 섞기 등, 필요없으면 삭제)
    void Update()
    {
        if (IsServer && Input.GetKeyDown(KeyCode.K))
            AssignKeys();
    }
}