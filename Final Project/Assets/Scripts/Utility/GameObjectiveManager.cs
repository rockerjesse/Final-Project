using UnityEngine;
using UnityEngine.Events;

public class GameObjectiveManager : MonoBehaviour
{
    public static GameObjectiveManager Instance { get; private set; }

    [Header("Objectives")]
    public int totalVialsToWin = 10;

    [Header("Auto Find (optional)")]
    public bool autoFindZombiesOnStart = true;

    [Header("Events")]
    public UnityEvent onWin;

    public int VialsCollected => vialsCollected;
    public int TotalVialsToWin => totalVialsToWin;

    public int ZombiesAlive => zombiesAlive;
    public int ZombiesKilled => zombiesKilled;

    public bool HasWon => hasWon;
    public string WinReason => winReason;

    int vialsCollected;
    int zombiesAlive;
    int zombiesKilled;

    bool hasWon;
    string winReason = "";

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    void Start()
    {
        if (autoFindZombiesOnStart)
        {
            // Includes inactive objects too
            var zombies = FindObjectsOfType<ZombieObjectiveTarget>(true);
            for (int i = 0; i < zombies.Length; i++)
            {
                RegisterZombie(zombies[i]);
            }
        }
    }

    // Called by ZombieObjectiveTarget on enable/start (or auto-find).
    public void RegisterZombie(ZombieObjectiveTarget zombie)
    {
        if (hasWon) return;
        if (zombie == null) return;
        if (zombie.IsRegistered) return;

        zombie.MarkRegistered();
        zombiesAlive++;
    }

    // Called by ZombieObjectiveTarget when a zombie dies.
    public void ReportZombieKilled()
    {
        if (hasWon) return;

        zombiesAlive = Mathf.Max(0, zombiesAlive - 1);
        zombiesKilled++;

        CheckWinConditions();
    }

    // Called by AntidoteVialPickup when collected.
    public void ReportVialCollected(int amount)
    {
        if (hasWon) return;

        if (amount < 1) amount = 1;
        vialsCollected += amount;

        CheckWinConditions();
    }

    void CheckWinConditions()
    {
        if (hasWon) return;

        if (vialsCollected >= totalVialsToWin)
        {
            Win("Collected all antidote vials.");
            return;
        }

        if (zombiesAlive <= 0)
        {
            Win("Killed all zombies.");
            return;
        }
    }

    void Win(string reason)
    {
        hasWon = true;
        winReason = reason;

        onWin?.Invoke();
        Debug.Log("[GameObjectiveManager] WIN: " + winReason);
    }
}
