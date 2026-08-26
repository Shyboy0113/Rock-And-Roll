using UnityEngine;

// 디버그: 넘버패드 1~4 미는 힘 모드 안내를 화면에 텍스트로 표시
public class PushModeDisplay : MonoBehaviour
{
    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, Screen.height - 90, 360, 80));
        GUILayout.Label("== 디버그: 미는 방식 ==");
        GUILayout.Label("Numberpad 1 : Force Mode");
        GUILayout.Label("Numberpad 2 : Rotation Mode");
        GUILayout.EndArea();
    }
}
