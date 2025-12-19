using System.Collections.Generic;
using UnityEngine;

public class NoisePing : MonoBehaviour
{
    [SerializeField] private float radius = 50f;
    [SerializeField] private float lifeSeconds = 0.10f;
    [SerializeField] private bool showDebugSphere = false;

    private readonly HashSet<ZombieBrain> pinged = new HashSet<ZombieBrain>();

    public static void Spawn(Vector3 origin, float radius, float lifeSeconds, bool showDebugSphere)
    {
        // Sphere primitive gives you the “debug sphere exists” behavior without extra setup.
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "NoisePing";
        go.transform.position = origin;

        // Keep it from physically blocking anything.
        var col = go.GetComponent<SphereCollider>();
        if (col != null)
        {
            col.isTrigger = true;
            col.radius = radius;
        }

        // Trigger events need at least one Rigidbody involved.
        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // Hide mesh unless debugging
        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.enabled = showDebugSphere;

        var ping = go.AddComponent<NoisePing>();
        ping.radius = radius;
        ping.lifeSeconds = Mathf.Max(0.02f, lifeSeconds);
        ping.showDebugSphere = showDebugSphere;
    }

    private void Start()
    {
        // Do one immediate overlap ping (reliable), and then self-destruct quickly to avoid repinging.
        PingOnce();
        Destroy(gameObject, lifeSeconds);
    }

    private void PingOnce()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, radius);

        for (int i = 0; i < hits.Length; i++)
        {
            ZombieBrain brain = hits[i].GetComponentInParent<ZombieBrain>();
            if (brain == null) continue;

            if (pinged.Contains(brain)) continue;
            pinged.Add(brain);

            brain.HearNoise(transform.position);
        }
    }
}
