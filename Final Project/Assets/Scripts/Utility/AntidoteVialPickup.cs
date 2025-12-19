using UnityEngine;

public class AntidoteVialPickup : MonoBehaviour
{
    [Header("Pickup")]
    public int vialAmount = 1;
    public string playerTag = "Player";

    [Header("Feedback (optional)")]
    public AudioClip pickupSound;
    [Range(0f, 1f)] public float volume = 0.9f;

    bool collected;

    void OnTriggerEnter(Collider other)
    {
        if (collected) return;
        if (!other.CompareTag(playerTag)) return;

        collected = true;

        if (pickupSound != null)
            AudioSource.PlayClipAtPoint(pickupSound, transform.position, volume);

        if (GameObjectiveManager.Instance != null)
            GameObjectiveManager.Instance.ReportVialCollected(vialAmount);

        Destroy(gameObject);
    }
}
