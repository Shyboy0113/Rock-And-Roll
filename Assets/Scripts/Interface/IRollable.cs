using UnityEngine;

public interface IRollable
{
    void SetKeyHeld(int keyIndex, bool held);   // 키를 누르고 있는지 여부 (0=W,1=A,2=S,3=D)
    void SetKeyDirection(int keyIndex, Vector3 worldDir); // 해당 키를 누른 플레이어의 카메라 기준 월드 방향
    void ReceiveJumpInput();               // 점프 입력 받기

    // 디버그: 미는 방식 전환 (1=Force, 2=Rotation, 그 외=기본값(Force))
    void SetPushMode(int modeIndex);

    // 환경 요소(바람 등)가 바위에 외부 힘을 가할 때 사용
    void ApplyExternalForce(Vector3 force);
}
