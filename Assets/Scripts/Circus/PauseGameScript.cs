using UnityEngine;

public class PauseGameScript : MonoBehaviour
{
    [Tooltip("PauseScreen object inside the Canvas (Continue, Settings, Leaderboard, Menu buttons).")]
    public GameObject pauseScreen;

    [Tooltip("Dice script - disabled while paused so the dice cannot be rolled.")]
    public DiceRollScript diceRollScript;

    public static bool IsPaused { get; private set; }

    void Awake()
    {
        if (diceRollScript == null) diceRollScript = FindFirstObjectByType<DiceRollScript>();
    }

    void Start()
    {
        // The game starts unpaused with the pause screen hidden.
        Resume();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsPaused) Resume();
            else Pause();
        }
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;                 // stops physics, animations, WaitForSeconds
        if (pauseScreen != null) pauseScreen.SetActive(true);
        if (diceRollScript != null) diceRollScript.enabled = false;
    }

    // Hook this up to the Continue button OnClick.
    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        if (pauseScreen != null) pauseScreen.SetActive(false);
        if (diceRollScript != null) diceRollScript.enabled = true;
    }

    void OnDestroy()
    {
        // If the scene changes while paused, the next scene must not stay frozen.
        Time.timeScale = 1f;
        IsPaused = false;
    }
}
