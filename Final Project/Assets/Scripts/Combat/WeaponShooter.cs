using UnityEngine;

public class WeaponShooter : MonoBehaviour
{
    [Header("References")]
    public Transform muzzle;
    public GameObject bulletPrefab;
    public GameObject muzzleFlashPrefab;

    [Header("UI")]
    public CrosshairRecoil crosshairRecoil;

    [Header("Bullet Settings")]
    public float bulletSpeed = 60f;
    public float maxShootDistance = 100f;
    public LayerMask hitMask = ~0;

    private Camera mainCam;

    private void Awake()
    {
        mainCam = Camera.main;
    }

    // Called by animation event
    public void Shoot()
    {
        if (!muzzle || !bulletPrefab)
        {
            Debug.LogWarning("[WeaponShooter] Missing muzzle or bullet prefab.");
            return;
        }

        if (mainCam == null)
            mainCam = Camera.main;

        Vector3 camOrigin = mainCam.transform.position;
        Vector3 camDir = mainCam.transform.forward;

        Vector3 targetPoint = camOrigin + camDir * maxShootDistance;

        if (Physics.Raycast(camOrigin, camDir, out RaycastHit hit, maxShootDistance, hitMask, QueryTriggerInteraction.Ignore))
            targetPoint = hit.point;

        Vector3 shotDir = (targetPoint - muzzle.position).normalized;

        GameObject bulletObj = Instantiate(
            bulletPrefab,
            muzzle.position,
            Quaternion.LookRotation(shotDir)
        );

        Rigidbody rb = bulletObj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            // IMPORTANT: if the prefab was kinematic, velocity does nothing (and throws your warning)
            rb.isKinematic = false;

            // Helps prevent tunneling at high speed
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            rb.linearVelocity = shotDir * bulletSpeed;
        }

        Destroy(bulletObj, 5f);

        if (muzzleFlashPrefab != null)
        {
            GameObject flash = Instantiate(muzzleFlashPrefab, muzzle.position, muzzle.rotation, muzzle);
            Destroy(flash, 0.1f);
        }

        if (crosshairRecoil != null)
            crosshairRecoil.DoRecoil();
    }
}
