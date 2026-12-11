using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Two tabs in the character select ("CIRCUS" / "CHECKERS") that pick which board game the
// Play button starts. The dropdown under the name field changes with the game:
// circus = number of bots, checkers = play against the computer or against a friend.
public class GameModeSelector : MonoBehaviour
{
    [Header("Tabs")]
    public Button circusButton;
    public Button checkersButton;
    public Color selectedColor = Color.white;
    public Color unselectedColor = new Color(0.62f, 0.62f, 0.62f, 1f);
    [Tooltip("The selected tab is a bit bigger.")]
    public float selectedScale = 1.12f;

    [Header("Options")]
    public TMP_Dropdown optionsDropdown;
    public ContinueGameScript continueGame;
    [Tooltip("Small board icon / title above the stage that shows the picked game.")]
    public TMP_Text modeTitle;
    [Tooltip("Name field of the second player, only shown for checkers with 2 PLAYERS.")]
    public GameObject secondNameField;

    static readonly List<string> CircusOptions = new List<string> { "1 BOT", "2 BOTS", "3 BOTS", "4 BOTS", "5 BOTS", "6 BOTS", "7 BOTS" };
    static readonly List<string> CheckersOptions = new List<string> { "VS BOT", "2 PLAYERS" };

    int circusChoice;
    int checkersChoice;
    Coroutine popRoutine;
    bool initialized;

    public GameType Mode { get; private set; }

    void Awake()
    {
        if (circusButton != null) circusButton.onClick.AddListener(SelectCircus);
        if (checkersButton != null) checkersButton.onClick.AddListener(SelectCheckers);
        circusChoice = Mathf.Max(0, PlayerPrefs.GetInt("PlayerCount", 1) - 1);
        checkersChoice = GameMode.CheckersVsBot ? 0 : 1;
        if (optionsDropdown != null) optionsDropdown.onValueChanged.AddListener(_ => UpdateSecondName());
        if (secondNameField != null)
        {
            var input = secondNameField.GetComponent<TMP_InputField>();
            if (input != null && string.IsNullOrEmpty(input.text)) input.text = PlayerPrefs.GetString("Player2Name", "");
        }
    }

    // The second name field appears only when two people play checkers.
    void UpdateSecondName()
    {
        if (secondNameField == null) return;
        bool show = Mode == GameType.Checkers && optionsDropdown != null && optionsDropdown.value == 1;
        if (secondNameField.activeSelf == show) return;
        secondNameField.SetActive(show);
        if (show && isActiveAndEnabled) StartCoroutine(Pop(secondNameField.transform, 1f));
    }

    void OnEnable()
    {
        Apply(GameMode.Current, false);
    }

    public void SelectCircus()
    {
        Apply(GameType.Circus, true);
    }

    public void SelectCheckers()
    {
        Apply(GameType.Checkers, true);
    }

    void Apply(GameType mode, bool animate)
    {
        // Remember what was chosen in the dropdown for the game we are leaving.
        if (initialized && optionsDropdown != null && optionsDropdown.options.Count > 0)
        {
            if (Mode == GameType.Circus && optionsDropdown.options.Count == CircusOptions.Count) circusChoice = optionsDropdown.value;
            if (Mode == GameType.Checkers && optionsDropdown.options.Count == CheckersOptions.Count) checkersChoice = optionsDropdown.value;
        }

        initialized = true;
        Mode = mode;
        GameMode.Current = mode;

        if (optionsDropdown != null)
        {
            bool circus = mode == GameType.Circus;
            optionsDropdown.ClearOptions();
            optionsDropdown.AddOptions(circus ? CircusOptions : CheckersOptions);
            optionsDropdown.SetValueWithoutNotify(Mathf.Clamp(circus ? circusChoice : checkersChoice, 0, optionsDropdown.options.Count - 1));
            optionsDropdown.RefreshShownValue();
        }

        if (modeTitle != null) modeTitle.text = mode == GameType.Circus ? "CIRCUS RACE" : "CHECKERS";

        Style(circusButton, mode == GameType.Circus);
        Style(checkersButton, mode == GameType.Checkers);

        if (continueGame != null) continueGame.Refresh();
        UpdateSecondName();

        if (animate)
        {
            Button picked = mode == GameType.Circus ? circusButton : checkersButton;
            if (popRoutine != null) StopCoroutine(popRoutine);
            if (picked != null) popRoutine = StartCoroutine(Pop(picked.transform, selectedScale));
        }
    }

    void Style(Button b, bool selected)
    {
        if (b == null) return;
        b.image.color = selected ? selectedColor : unselectedColor;
        b.transform.localScale = Vector3.one * (selected ? selectedScale : 1f);
        TMP_Text label = b.GetComponentInChildren<TMP_Text>();
        if (label != null) label.alpha = selected ? 1f : 0.7f;
    }

    // Little bounce when a tab is picked.
    IEnumerator Pop(Transform t, float baseScale)
    {
        float time = 0f;
        const float duration = 0.25f;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / duration);
            t.localScale = Vector3.one * (baseScale + Mathf.Sin(k * Mathf.PI) * 0.12f);
            yield return null;
        }
        t.localScale = Vector3.one * baseScale;
    }

    // Dropdown value for the picked game (circus: bots - 1, checkers: 0 = vs bot, 1 = two players).
    public int Option => optionsDropdown != null ? optionsDropdown.value : 0;
}
