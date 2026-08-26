using UnityEngine;

public class Knockback : MonoBehaviour
{
    public float force = 10f;

    void OnCollisionEnter(Collision collision)
    {
        if(!collision.gameObject.CompareTag("Boulder")) return;
        
        Rigidbody rb = collision.rigidbody;
        if (rb == null) return;

        Vector3 dir = collision.transform.position - transform.position;
        dir.y = 0f;
        dir.Normalize();

        rb.AddForce(dir * force, ForceMode.Impulse);

    }
}