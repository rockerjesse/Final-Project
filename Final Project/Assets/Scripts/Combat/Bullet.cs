using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float damage = 10f;
    public float lifetime = 3f;

    [Header("Noise Test")]
    public float noiseRadius = 50f;
    public float noiseLifeSeconds = 0.10f;
    public bool showNoiseSphere = false;

    private void Start()
    {
        // Noise happens at creation (gunshot), not on impact.
        NoisePing.Spawn(transform.position, noiseRadius, noiseLifeSeconds, showNoiseSphere);

        Destroy(gameObject, lifetime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryDamage(collision.collider);
        Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        TryDamage(other);
        Destroy(gameObject);
    }

    private void TryDamage(Collider hit)
    {
        if (hit == null) return;

        // Supports child colliders on enemies
        IDamageable damageable = hit.GetComponentInParent<IDamageable>();
        if (damageable != null)
            damageable.TakeDamage(damage);
    }
}
