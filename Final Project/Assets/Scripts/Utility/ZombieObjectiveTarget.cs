using UnityEngine;

public class ZombieObjectiveTarget : MonoBehaviour
{
    public bool IsRegistered { get; private set; }

    bool reportedDead;

    void OnEnable()
    {
        // If the manager exists, register.
        if (GameObjectiveManager.Instance != null)
            GameObjectiveManager.Instance.RegisterZombie(this);
    }

    // Called by GameObjectiveManager.RegisterZombie
    public void MarkRegistered()
    {
        IsRegistered = true;
    }

    // Call this ONCE when the zombie actually dies.
    public void ReportKilled()
    {
        if (reportedDead) return;
        reportedDead = true;

        if (GameObjectiveManager.Instance != null)
            GameObjectiveManager.Instance.ReportZombieKilled();
    }
}
