using UnityEngine;
using Unity.Netcode;

// 배치된 나무/버섯/식물류 배경 오브젝트에 바위가 부딪히면 바깥쪽으로 튕겨낸다.
// SideWindZone과 동일하게 IRollable.ApplyExternalForce를 통해 힘을 넣으므로
// 서버 권위 처리(클라이언트 중복 적용 방지)가 그대로 적용된다.
public class PlantBounce : MonoBehaviour
{
    [SerializeField] float force = 8f;
    [SerializeField] string boulderTag = "Boulder";

    void OnCollisionEnter(Collision collision)
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
        if (!collision.gameObject.CompareTag(boulderTag)) return;

        var rollable = collision.gameObject.GetComponent<IRollable>();
        if (rollable == null) return;

        Vector3 dir = collision.transform.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = collision.transform.forward;
        dir.Normalize();

        rollable.ApplyExternalForce(dir * force);
    }
}
