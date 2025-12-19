using UnityEngine;
using UnityEngine.AI;

public class ZombieLocomotionContext
{
    public Transform zombieTransform;
    public NavMeshAgent agent;
    public Animator animator;

    public float idleSeconds = 2f;
    public float wanderRadius = 5f;
    public float walkSpeed = 1.5f;

    // NEW: building/floor + wander points
    public ZombieLocationTracker locationTracker;

    [Header("Building Wander")]
    [Range(0f, 1f)] public float chancePickOtherFloor = 0.20f;
    public float wanderPointSnapRadius = 1.25f;

    [Header("Path Budget")]
    public float minSecondsBetweenPathRequests = 5.5f;
    public int maxPathRequestsPerMinute = 6;

    // Internal budget state (tiny fixed storage per zombie)
    private float[] pathRequestTimes;
    private int pathRequestIndex;
    private float lastPathRequestTime = -999f;

    public void InitializePathBudget()
    {
        int size = Mathf.Max(1, maxPathRequestsPerMinute);

        if (pathRequestTimes == null || pathRequestTimes.Length != size)
            pathRequestTimes = new float[size];

        for (int i = 0; i < pathRequestTimes.Length; i++)
            pathRequestTimes[i] = -999f;

        pathRequestIndex = 0;
        lastPathRequestTime = -999f;
    }

    public bool CanRequestPathNow()
    {
        float now = Time.time;

        if (now - lastPathRequestTime < minSecondsBetweenPathRequests)
            return false;

        if (pathRequestTimes == null || pathRequestTimes.Length == 0)
            return true;

        float cutoff = now - 60f;
        int recent = 0;

        for (int i = 0; i < pathRequestTimes.Length; i++)
        {
            if (pathRequestTimes[i] > cutoff)
                recent++;
        }

        return recent < maxPathRequestsPerMinute;
    }

    // Call this right before doing expensive path work.
    public bool TryConsumePathRequest()
    {
        if (!CanRequestPathNow())
            return false;

        float now = Time.time;

        lastPathRequestTime = now;

        if (pathRequestTimes != null && pathRequestTimes.Length > 0)
        {
            pathRequestTimes[pathRequestIndex] = now;
            pathRequestIndex = (pathRequestIndex + 1) % pathRequestTimes.Length;
        }

        return true;
    }
}
