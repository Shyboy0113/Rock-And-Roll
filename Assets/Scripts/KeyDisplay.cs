using UnityEngine;
using UnityEngine.UI;

public class KeyDisplay : MonoBehaviour
{
    [System.Serializable]
    public class KeyButton
    {
        public KeyCode key;       // 감지할 키
        public Image buttonImage; // 색을 바꿀 버튼 이미지
    }

    [Header("키-버튼 매핑")]
    [SerializeField] KeyButton[] keyButtons;

    [Header("색상")]
    [SerializeField] Color pressedColor = new Color(0.5f, 1f, 0.5f);  // 눌렸을 때 (연두)
    [SerializeField] Color normalColor = Color.white;                 // 안 눌렸을 때

    void Update()
    {
        foreach (var kb in keyButtons)
        {
            if (kb.buttonImage == null) continue;

            // 키를 누르고 있으면 초록, 아니면 흰색
            bool isPressed = Input.GetKey(kb.key);
            kb.buttonImage.color = isPressed ? pressedColor : normalColor;
        }
    }
}