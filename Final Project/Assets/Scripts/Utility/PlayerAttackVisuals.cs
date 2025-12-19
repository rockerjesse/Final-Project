using UnityEngine;

public class PlayerAttackVisuals : MonoBehaviour
{
    [Header("Weapon Visuals (children of HandSocket)")]
    public GameObject shootWeapon;
    public GameObject meleeWeapon;

    [Header("Auto Drive (recommended)")]
    [Tooltip("If set, the script will show/hide weapons automatically based on Animator params.")]
    public bool autoDriveFromAnimator = true;

    [Tooltip("Animator that controls WeaponType and Aim. If null, will try GetComponent<Animator>().")]
    public Animator animator;

    [Tooltip("Animator int param name (0=None, 1=Pistol, 2=Melee).")]
    public string weaponTypeParam = "WeaponType";

    [Tooltip("Animator bool param name (true when in ready/aim state).")]
    public string aimParam = "Aim";

    [Tooltip("If true, weapon stays visible whenever selected, even if Aim is false.")]
    public bool showWhenNotAiming = false;

    [Header("Debug")]
    public bool logChanges = false;

    int weaponTypeHash;
    int aimHash;

    int lastWeaponType = -999;
    bool lastAim = false;

    void Awake()
    {
        if (!animator) animator = GetComponent<Animator>();

        weaponTypeHash = Animator.StringToHash(weaponTypeParam);
        aimHash = Animator.StringToHash(aimParam);

        // Start hidden
        if (shootWeapon) shootWeapon.SetActive(false);
        if (meleeWeapon) meleeWeapon.SetActive(false);
    }

    void Update()
    {
        if (!autoDriveFromAnimator) return;
        if (!animator) return;

        int weaponType = animator.GetInteger(weaponTypeHash); // 0,1,2
        bool aim = animator.GetBool(aimHash);

        if (weaponType == lastWeaponType && aim == lastAim)
            return;

        lastWeaponType = weaponType;
        lastAim = aim;

        bool shouldShow = showWhenNotAiming ? (weaponType != 0) : aim;

        bool showPistol = shouldShow && weaponType == 1;
        bool showMelee = shouldShow && weaponType == 2;

        if (shootWeapon) shootWeapon.SetActive(showPistol);
        if (meleeWeapon) meleeWeapon.SetActive(showMelee);

        if (logChanges)
            Debug.Log($"[PlayerAttackVisuals] weaponType={weaponType} aim={aim} -> pistol={showPistol} melee={showMelee}", this);
    }

    // --- Animation Event Support (optional) ---
    public void ShowShootWeapon()
    {
        if (shootWeapon) shootWeapon.SetActive(true);
    }

    public void HideShootWeapon()
    {
        if (shootWeapon) shootWeapon.SetActive(false);
    }

    public void ShowMeleeWeapon()
    {
        if (meleeWeapon) meleeWeapon.SetActive(true);
    }

    public void HideMeleeWeapon()
    {
        if (meleeWeapon) meleeWeapon.SetActive(false);
    }

    public void HideAllWeapons()
    {
        HideShootWeapon();
        HideMeleeWeapon();
    }
}
