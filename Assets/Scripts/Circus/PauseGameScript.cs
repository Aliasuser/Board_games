using UnityEngine;

public class PauseGameScript : MonoBehaviour
{
    [Tooltip("PauseScreen objekts Canvas iekšā (ar Continue, Settings, Leaderboard, Menu pogām).")]
    public GameObject pauseScreen;

    [Tooltip("Kauliņa skripts - pauzes laikā to atslēdz, lai kauliņu nevar uzmest.")]
    public DiceRollScript diceRollScript;

    public static bool IsPaused { get; private set; }

    void Awake()
    {
        if (diceRollScript == null) diceRollScript = FindFirstObjectByType<DiceRollScript>();
    }

    void Start()
    {
        // Spēle sākas nenopauzēta un pauzes ekrāns paslēpts.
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
        Time.timeScale = 0f;                 // aptur fiziku, animācijas, WaitForSeconds
        if (pauseScreen != null) pauseScreen.SetActive(true);
        if (diceRollScript != null) diceRollScript.enabled = false;
    }

    // Piesaisti šo Continue pogas OnClick.
    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        if (pauseScreen != null) pauseScreen.SetActive(false);
        if (diceRollScript != null) diceRollScript.enabled = true;
    }

    void OnDestroy()
    {
        // Ja scēnu nomaina pauzes laikā, nākamā scēna nedrīkst palikt "sasalusi".
        Time.timeScale = 1f;
        IsPaused = false;
    }
}
