using UnityEngine;
using TMPro;

public class AmmoUI : MonoBehaviour
{
    [Header("Refs")]
    public StarterAssets.ThirdPersonController player;
    public Animator playerAnimator;
    public TMP_Text ammoText;

    [Header("Animator Param")]
    public string weaponTypeParam = "WeaponType"; // 0=None, 1=Pistol, 2=Melee

    [Header("Behavior")]
    public bool hideWhenNotPistol = true;
    public string reloadSuffix = " (RELOAD)";

    int weaponTypeHash;

    void Awake()
    {
        weaponTypeHash = Animator.StringToHash(weaponTypeParam);
    }

    void Update()
    {
        if (!player || !playerAnimator || !ammoText) return;

        int weaponType = playerAnimator.GetInteger(weaponTypeHash);
        bool isPistol = (weaponType == 1);

        if (hideWhenNotPistol)
        {
            ammoText.enabled = isPistol;
            if (!isPistol) return;
        }

        string reserveStr = player.infiniteReserve ? "INF" : player.PistolAmmoInReserve.ToString();
        string reloadStr = player.IsReloading ? reloadSuffix : "";

        ammoText.text = player.PistolAmmoInMag + " / " + reserveStr + reloadStr;
    }
}
