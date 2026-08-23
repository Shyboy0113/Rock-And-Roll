using UnityEngine;

public class BoulderRoller : MonoBehaviour
{
    [SerializeField] KeyCode rollKey = KeyCode.Space; // 플레이어별로 다르게 지정
    [SerializeField] float pushTorque = 8f;
    [SerializeField] Vector3 rollAxis = Vector3.right; // 굴러가는 방향 축

    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        // 연타할수록 회전력이 누적 → 점점 빨라짐
        if (Input.GetKeyDown(rollKey))
            rb.AddTorque(rollAxis * pushTorque, ForceMode.Impulse);
    }
}