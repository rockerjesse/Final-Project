using UnityEngine;

public class MuzzleFlash : MonoBehaviour
{
    public float lifetime = 0.02f;

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }
}
