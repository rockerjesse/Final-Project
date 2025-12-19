using System.Collections.Generic;
using UnityEngine;

public class MeleeHitbox : MonoBehaviour
{
    public float damageAmount = 1f;

    public LayerMask hitLayers = ~0;
    public Collider hitboxCollider;

    private HashSet<IDamageable> alreadyHitThisSwing = new HashSet<IDamageable>();

    void Awake()
    {
        if (hitboxCollider == null)
        {
            Debug.LogWarning("MeleeHitbox needs a Collider.");
        }
        else
        {
            hitboxCollider.isTrigger = true;
            hitboxCollider.enabled = false;
        }
    }

    public void ActivateHitbox()
    {
        alreadyHitThisSwing.Clear();

        if (hitboxCollider != null)
            hitboxCollider.enabled = true;
    }

    public void DeactivateHitbox()
    {
        if (hitboxCollider != null)
            hitboxCollider.enabled = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (hitboxCollider == null || !hitboxCollider.enabled)
            return;

        // Layer filter
        if ((hitLayers.value & (1 << other.gameObject.layer)) == 0)
            return;

        // Find health on parent if needed
        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable == null)
            return;

        // Prevent double-hits from multi-collider enemies
        if (alreadyHitThisSwing.Contains(damageable))
            return;

        alreadyHitThisSwing.Add(damageable);
        damageable.TakeDamage(damageAmount);
    }
}
