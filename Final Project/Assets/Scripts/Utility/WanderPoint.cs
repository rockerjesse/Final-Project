using UnityEngine;

public class WanderPoint : MonoBehaviour
{
    public int floorIndex = 0;

    [Header("Gizmo")]
    public float gizmoRadius = 0.35f;

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, gizmoRadius);        
    }
}
