using UnityEngine;

public class MeleeAttackController : MonoBehaviour
{
    public MeleeHitbox meleeHitbox;

    public void EnableMeleeHitbox()
    {
        if (meleeHitbox != null)
        {
            meleeHitbox.ActivateHitbox();
        }
    }

    public void DisableMeleeHitbox()
    {
        if (meleeHitbox != null)
        {
            meleeHitbox.DeactivateHitbox();
        }
    }
}
