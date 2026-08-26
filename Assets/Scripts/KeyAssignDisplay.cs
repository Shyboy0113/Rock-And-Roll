using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class KeyButtonDisplay : MonoBehaviour
{
    [System.Serializable]
    public class KeyButton
    {
        public int keyIndex;       // 0=W, 1=A, 2=S, 3=D
        public KeyCode keyCode;    // 실제 키 (누름 감지용)
        public Image buttonImage;
    }

    [Header("WASD 버튼")]
    [SerializeField] KeyButton[] keyButtons;

    [Header("색상 - 3가지 상태")]
    [SerializeField] Color notMineColor = new Color(0.6f, 0.6f, 0.6f, 0.4f);   // 내 키 아님 (흐림)
    [SerializeField] Color myKeyIdleColor = new Color(0.5f, 0.9f, 0.5f);        // 내 키, 대기 (연두)
    [SerializeField] Color myKeyPressedColor = new Color(0.1f, 0.7f, 0.1f);     // 내 키, 누르는 중 (진초록)

    PlayerController myPlayer;

    void Update()
    {
        // 내 플레이어 찾기
        if (myPlayer == null)
        {
            myPlayer = FindMyPlayer();
            return;
        }

        foreach (var kb in keyButtons)
        {
            if (kb.buttonImage == null) continue;

            bool isMine = myPlayer.HasKey(kb.keyIndex);       // 내 키인가?
            bool isPressed = isMine && Input.GetKey(kb.keyCode); // 내 키이고 누르는 중?

            // 3가지 상태에 따라 색 결정
            if (!isMine)
                kb.buttonImage.color = notMineColor;          // 내 키 아님
            else if (isPressed)
                kb.buttonImage.color = myKeyPressedColor;     // 누르는 중!
            else
                kb.buttonImage.color = myKeyIdleColor;        // 내 키, 대기
        }
    }

    PlayerController FindMyPlayer()
    {
        return Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None)
            .FirstOrDefault(p => p.IsOwner);
    }
}