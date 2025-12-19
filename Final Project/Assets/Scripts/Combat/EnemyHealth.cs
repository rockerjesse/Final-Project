using UnityEngine;
using UnityEngine.AI;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    public float maxHealth = 1f;

    [Header("Death - disable these")]
    [Tooltip("Drag ZombieBrain, NavMeshAgent, perception scripts, etc. here.")]
    public Behaviour[] behavioursToDisable;

    [Header("Death - colliders")]
    [Tooltip("Optional: keep one collider enabled (corpse blocks player / can be shot). Leave null to disable all.")]
    public Collider colliderToKeep;

    [Header("LOD (corpse pose fix)")]
    [Tooltip("Optional. If null, auto-finds the first LODGroup in children.")]
    public LODGroup lodGroup;
    [Tooltip("If true, forces LOD 0 when dead so the corpse pose stays correct at distance.")]
    public bool forceLod0OnDeath = true;

    [Header("Optional cleanup")]
    [Tooltip("Set to > 0 if you want the corpse to be destroyed later. Leave <= 0 to keep forever.")]
    public float destroyAfterSeconds = 60f;

    private float currentHealth;
    private bool isDead;

    private Animator animator;
    private Collider[] colliders;
    private Rigidbody rb;
    private NavMeshAgent agent;

    private void Awake()
    {
        currentHealth = maxHealth;

        animator = GetComponentInChildren<Animator>(true);
        colliders = GetComponentsInChildren<Collider>(true);
        rb = GetComponent<Rigidbody>();
        agent = GetComponent<NavMeshAgent>();

        if (lodGroup == null)
            lodGroup = GetComponentInChildren<LODGroup>(true);
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;
        if (amount <= 0f) return;

        currentHealth -= amount;

        if (currentHealth <= 0f)
            Die();
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        GetComponent<ZombieObjectiveTarget>()?.ReportKilled();

        // Force LOD0 so the corpse keeps the correct "fallen" look at distance.
        if (forceLod0OnDeath && lodGroup != null)
            lodGroup.ForceLOD(0);

        // Stop nav immediately so it cannot keep moving.
        if (agent != null)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.enabled = false;
        }

        // Play a random death animation.
        if (animator != null)
        {
            if (Random.value < 0.5f) animator.SetTrigger("DieBackward");
            else animator.SetTrigger("DieForward");
        }

        // Disable AI / gameplay behaviours (ZombieBrain, etc.)
        if (behavioursToDisable != null)
        {
            for (int i = 0; i < behavioursToDisable.Length; i++)
            {
                var b = behavioursToDisable[i];
                if (b == null) continue;
                if (b == this) continue; // just in case someone drags EnemyHealth in here
                b.enabled = false;
            }
        }

        // Disable colliders to stop physics work (optionally keep one).
        if (colliders != null)
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                var c = colliders[i];
                if (c == null) continue;
                if (colliderToKeep != null && c == colliderToKeep) continue;
                c.enabled = false;
            }
        }

        // Make rigidbody passive if present.
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            rb.isKinematic = true;
        }

        if (destroyAfterSeconds > 0f)
            Destroy(gameObject, destroyAfterSeconds);
    }
}
