using UnityEngine;
using UnityEngine.UI;

public class WeaponSelectionUI : MonoBehaviour
{
    [Header("References")]
    public Animator playerAnimator; // the Animator that has WeaponType int param
    public Image pistolIcon;
    public Image swordIcon;

    [Header("Animator Params")]
    public string weaponTypeParam = "WeaponType"; // 0=None, 1=Pistol, 2=Melee

    [Header("Look")]
    [Range(0f, 1f)] public float selectedAlpha = 1f;
    [Range(0f, 1f)] public float unselectedAlpha = 0.25f;
    public float selectedScale = 1.0f;
    public float unselectedScale = 0.92f;
    public bool showWhenNoneSelected = true; // if false, hides both when WeaponType==0

    int weaponTypeHash;

    void Awake()
    {
        weaponTypeHash = Animator.StringToHash(weaponTypeParam);
    }

    void Update()
    {
        if (!playerAnimator) return;

        int wt = playerAnimator.GetInteger(weaponTypeHash); // 0,1,2

        if (!showWhenNoneSelected && wt == 0)
        {
            SetIcon(pistolIcon, 0f, unselectedScale);
            SetIcon(swordIcon, 0f, unselectedScale);
            return;
        }

        SetIcon(pistolIcon, wt == 1 ? selectedAlpha : unselectedAlpha, wt == 1 ? selectedScale : unselectedScale);
        SetIcon(swordIcon, wt == 2 ? selectedAlpha : unselectedAlpha, wt == 2 ? selectedScale : unselectedScale);
    }

    void SetIcon(Image img, float alpha, float scale)
    {
        if (!img) return;

        Color c = img.color;
        c.a = alpha;
        img.color = c;

        img.rectTransform.localScale = Vector3.one * scale;
    }
}
