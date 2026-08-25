using UnityEngine;

public interface IRollable
{
    void SetKeyHeld(int keyIndex, bool held);   // 키를 누르고 있는지 여부 (0=W,1=A,2=S,3=D)
    void ReceiveJumpInput();               // 점프 입력 받기
}
