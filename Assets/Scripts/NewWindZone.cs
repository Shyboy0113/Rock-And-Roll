using UnityEngine;

public class NewWindZone : MonoBehaviour
{
    [Tooltip("바람이 부는 방향 (이 오브젝트 기준 로컬 방향")]
    public Vector3 windDirection = Vector3.right;

    [Tooltip("바람의 세기")] public float windForce = 20f;

    void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Boulder")) return;

        Rigidbody rb = other.attachedRigidbody;

        if (rb == null) return;
        
        // 오브젝트가 회전해도 바람 방향이 함께 돌도록 월드 방향으로 변환
        Vector3 dir = transform.TransformDirection(windDirection.normalized);
        dir.y = 0f;
        dir.Normalize();
        
        // 닿아 있는 동안 지속적으로 미는 힘
        rb.AddForce(dir * windForce, ForceMode.Force);
        
    }

}