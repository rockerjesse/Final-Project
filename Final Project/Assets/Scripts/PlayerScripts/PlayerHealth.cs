using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    public int maxHp = 5;
    public int currentHp = 5;

    [Header("Regen")]
    public float regenDelayAfterHit = 10f;   // must be safe this long before regen starts
    public float regenInterval = 5f;         // +1 hp every X seconds once regen starts

    [Header("Invulnerability")]
    public float invulnSeconds = 0.25f;

    [Header("Death")]
    [Tooltip("Disable these when dead (player movement, shooting, camera controller, etc).")]
    public Behaviour[] behavioursToDisableOnDeath;

    [Header("Vignette")]
    public PlayerDamageVignette damageVignette;

    [Header("Debug")]
    public bool enableDebugDamage = true;
    public KeyCode debugDamageKey = KeyCode.K;
    public int debugDamageAmount = 1;

    private bool isDead;
    public bool IsDead => isDead;


    private float lastDamageTime = -999f;
    private float invulnUntilTime = -999f;
    private float nextRegenTime = 0f;

    private void Awake()
    {
        currentHp = Mathf.Clamp(currentHp, 0, maxHp);

        if (damageVignette == null)
            damageVignette = FindFirstObjectByType<PlayerDamageVignette>();

        // Initialize vignette based on starting HP
        if (damageVignette != null)
            damageVignette.SetHealth(currentHp, maxHp);
    }

    private void Update()
    {
        if (isDead) return;

        // Debug key to damage player for now
        if (enableDebugDamage && Input.GetKeyDown(debugDamageKey))
        {
            ApplyDamage(debugDamageAmount);
        }

        HandleRegen();
    }

    // IDamageable entry point (bullets, melee, zombies later)
    public void TakeDamage(float amount)
    {
        // Convert float -> int hits. Any positive damage becomes at least 1.
        int dmg = Mathf.CeilToInt(amount);
        if (dmg <= 0) return;

        ApplyDamage(dmg);
    }

    public void ApplyDamage(int amount)
    {
        if (isDead) return;
        if (amount <= 0) return;

        // Invulnerability window
        if (Time.time < invulnUntilTime)
            return;

        currentHp -= amount;
        currentHp = Mathf.Clamp(currentHp, 0, maxHp);

        lastDamageTime = Time.time;
        invulnUntilTime = Time.time + invulnSeconds;

        // Reset regen timer so it doesn't tick immediately after delay ends
        nextRegenTime = Time.time + regenDelayAfterHit + regenInterval;

        if (damageVignette != null)
        {
            damageVignette.OnDamage();
            damageVignette.SetHealth(currentHp, maxHp);
        }

        if (currentHp <= 0)
            Die();
    }

    private void HandleRegen()
    {
        if (currentHp >= maxHp) return;

        // Only regen if we have been safe long enough
        if (Time.time - lastDamageTime < regenDelayAfterHit)
            return;

        if (Time.time < nextRegenTime)
            return;

        currentHp += 1;
        currentHp = Mathf.Clamp(currentHp, 0, maxHp);

        nextRegenTime = Time.time + regenInterval;

        if (damageVignette != null)
            damageVignette.SetHealth(currentHp, maxHp);
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        // Hard-set vignette to "dead" look
        if (damageVignette != null)
        {
            damageVignette.SetHealth(0, maxHp);
            damageVignette.OnDeath();
        }

        // Disable player gameplay scripts
        if (behavioursToDisableOnDeath != null)
        {
            for (int i = 0; i < behavioursToDisableOnDeath.Length; i++)
            {
                var b = behavioursToDisableOnDeath[i];
                if (b == null) continue;
                if (b == this) continue;
                b.enabled = false;
            }
        }

        // Optional: unlock cursor, show death UI, reload scene, etc. later
        // Debug.Log("Player died.");
    }

    // Hook this to a Unity UI Button onClick()
    public void DebugDamageButton()
    {
        ApplyDamage(debugDamageAmount);
    }
}
