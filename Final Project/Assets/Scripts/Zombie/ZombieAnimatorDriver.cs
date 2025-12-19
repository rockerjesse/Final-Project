using UnityEngine;
using UnityEngine.AI;

public class ZombieAnimatorDriver : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private NavMeshAgent agent;

    // Optional: smooths speed changes so it doesn't flicker between states.
    [SerializeField] private float speedDamp = 0.15f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (agent == null) agent = GetComponent<NavMeshAgent>();
    }

    private void Update()
    {
        if (animator == null || agent == null) return;

        float speed = agent.velocity.magnitude;

        // If using transitions, damping helps stop “Idle/Walk/Idle/Walk” flicker.
        animator.SetFloat(SpeedHash, speed, speedDamp, Time.deltaTime);
    }

    // For later (death, shove, etc.)
    public void TriggerDieForward() { if (animator) animator.SetTrigger("DieForward"); }
    public void TriggerDieBackward() { if (animator) animator.SetTrigger("DieBackward"); }
    public void TriggerShoved() { if (animator) animator.SetTrigger("Shoved"); }
}
