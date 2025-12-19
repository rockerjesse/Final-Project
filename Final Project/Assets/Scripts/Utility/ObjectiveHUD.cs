using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class ObjectiveHUD : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text objectivesText;
    public TMP_Text winText;

    [Header("References")]
    public GameObjectiveManager objectiveManager;
    public PlayerHealth playerHealth;

    [Header("Restart")]
    public KeyCode restartKey = KeyCode.R;
    public bool alsoAllowEnter = true;

    [Header("End Behavior")]
    public bool freezeTimeOnEnd = true;
    public bool unlockCursorOnEnd = true;

    bool endShown;

    void Start()
    {
        if (!objectiveManager) objectiveManager = FindFirstObjectByType<GameObjectiveManager>();
        if (!playerHealth) playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (winText != null)
            winText.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!objectiveManager) objectiveManager = FindFirstObjectByType<GameObjectiveManager>();
        if (!playerHealth) playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (!endShown)
        {
            UpdateObjectivesText();

            // Death takes priority over win.
            if (playerHealth != null && playerHealth.IsDead)
            {
                ShowEndScreen("YOU DIED 07\nPress F to Pay Respects");
                return;
            }

            if (objectiveManager != null && objectiveManager.HasWon)
            {
                string reason = objectiveManager.WinReason;
                ShowEndScreen("YOU WIN\n" + reason + "\nPress F to Restart");
                return;
            }
        }
        else
        {
            if (Input.GetKeyDown(restartKey) || (alsoAllowEnter && Input.GetKeyDown(KeyCode.Return)))
            {
                RestartScene();
            }
        }
    }

    void UpdateObjectivesText()
    {
        if (objectivesText == null || objectiveManager == null) return;

        objectivesText.text =
            "Vials: " + objectiveManager.VialsCollected + " / " + objectiveManager.TotalVialsToWin + "\n" +
            "Zombies Remaining: " + objectiveManager.ZombiesAlive;
    }

    void ShowEndScreen(string message)
    {
        endShown = true;

        if (winText != null)
        {
            winText.gameObject.SetActive(true);
            winText.text = message;
        }

        if (freezeTimeOnEnd)
            Time.timeScale = 0f;

        if (unlockCursorOnEnd)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    // You can also hook this to a UI Button OnClick if you ever add one.
    public void RestartScene()
    {
        Time.timeScale = 1f;

        // Reload current scene
        Scene scene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(scene.buildIndex);
    }
}
