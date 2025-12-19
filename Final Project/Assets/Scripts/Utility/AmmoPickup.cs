using UnityEngine;

public class AmmoPickup : MonoBehaviour
{
    [Header("Ammo")]
    public int reserveAmmoAmount = 12;
    public string playerTag = "Player";

    [Header("Feedback (optional)")]
    public AudioClip pickupSound;
    [Range(0f, 1f)] public float volume = 0.9f;

    bool collected;

    void OnTriggerEnter(Collider other)
    {
        if (collected) return;
        if (!other.CompareTag(playerTag)) return;

        var controller = other.GetComponentInParent<StarterAssets.ThirdPersonController>();
        if (controller == null) return;

        collected = true;

        controller.AddPistolReserve(reserveAmmoAmount);

        if (pickupSound != null)
            AudioSource.PlayClipAtPoint(pickupSound, transform.position, volume);

        Destroy(gameObject);
    }
}
