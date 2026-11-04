using UnityEngine;

// oyuncu yürürken varil, kutu, bidon gibi eşyaları iter; hafif olan kolay, ağır olan yavaş gider
[RequireComponent(typeof(CharacterController))]
public class OyuncuItme : MonoBehaviour
{
    public float itmeGucu = 1f;
    [Tooltip("Bundan agir esya itilmez (kg).")]
    public float azamiKutle = 60f;

    CharacterController cc;
    Rigidbody hedef;
    Vector3 yon, nokta;
    float hedefHiz, sonTemas = -1f;

    void Awake() => cc = GetComponent<CharacterController>();

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        Rigidbody rb = hit.collider.attachedRigidbody;
        if (rb == null || rb.isKinematic || rb.mass > azamiKutle || !rb.CompareTag("DevrilenObje")) return;
        // üstüne basıyorsa itme
        if (hit.moveDirection.y < -0.3f) return;
        Vector3 y = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
        if (y.sqrMagnitude < 0.01f) return;
        Vector3 v = cc.velocity;
        v.y = 0f;
        hedef = rb;
        yon = y.normalized;
        hedefHiz = Mathf.Max(v.magnitude, 1.5f) * Mathf.Clamp(10f / rb.mass, 0.15f, 0.85f) * itmeGucu;
        // alttan it: devrilmesin, kaysın / yuvarlansın
        Bounds b = hit.collider.bounds;
        nokta = new Vector3(hit.point.x, b.min.y + b.size.y * 0.3f, hit.point.z);
        sonTemas = Time.time;
    }

    // kare hızı ne olursa olsun fizik adımı başına bir itme, hız yavaş artar (bir anda verince devriliyordu)
    void FixedUpdate()
    {
        if (hedef == null) return;
        if (Time.time - sonTemas > 0.1f) { hedef = null; return; }
        float simdiki = Vector3.Dot(hedef.velocity, yon);
        float artis = Mathf.Min(hedefHiz - simdiki, 0.12f);
        if (artis > 0f) hedef.AddForceAtPosition(yon * (artis * hedef.mass), nokta, ForceMode.Impulse);
        hedef = null;
    }
}
