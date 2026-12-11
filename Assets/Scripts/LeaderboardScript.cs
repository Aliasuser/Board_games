using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Fills the leaderboard rows (Row1..Row10) with saved results. Two tabs switch between the
// circus and the checkers results, and the Reset button (clicked twice to confirm) clears
// the results of the game that is shown.
public class LeaderboardScript : MonoBehaviour
{
    [Tooltip("Parent of the rows (each row has Icon, Name, Time, Bad and Score children).")]
    public Transform rowsParent;
    [Tooltip("Character icons in the same order as the character select / player prefabs.")]
    public Sprite[] characterIcons;
    [Tooltip("Shown when no games have been played yet.")]
    public GameObject emptyMessage;

    [Header("Board game tabs")]
    public Button circusTab;
    public Button checkersTab;
    public Color selectedColor = Color.white;
    public Color unselectedColor = new Color(0.62f, 0.62f, 0.62f, 1f);
    [Tooltip("Column header above the 'Bad' column (bad tiles / lost pieces).")]
    public TMP_Text badHeader;
    [Tooltip("The line under the table that explains the score.")]
    public TMP_Text scoreRule;

    [Header("Reset")]
    public Button resetButton;
    public TMP_Text resetLabel;
    [Tooltip("Seconds the 'Sure?' question waits for the second click.")]
    public float confirmTime = 3f;

    GameType shown;
    bool confirming;
    Coroutine confirmRoutine;

    void Awake()
    {
        if (circusTab != null) circusTab.onClick.AddListener(() => Show(GameType.Circus));
        if (checkersTab != null) checkersTab.onClick.AddListener(() => Show(GameType.Checkers));
        if (resetButton != null) resetButton.onClick.AddListener(ResetClicked);
    }

    void Start()
    {
        // Open the tab of the game that was played last.
        Show(GameMode.Current);
    }

    public void Show(GameType game)
    {
        shown = game;
        CancelConfirm();
        StyleTab(circusTab, game == GameType.Circus);
        StyleTab(checkersTab, game == GameType.Checkers);

        if (badHeader != null) badHeader.text = game == GameType.Checkers ? "LOST / BAD" : "BAD TILES";
        if (scoreRule != null)
        {
            scoreRule.text = game == GameType.Checkers
                ? "Score = " + LeaderboardData.BaseScore + "  -  " + LeaderboardData.CheckersPointsPerSecond + " per second  -  "
                  + LeaderboardData.CheckersPointsPerLostPiece + " per lost piece  -  " + LeaderboardData.CheckersPointsPerBadSquare + " per trap or ice"
                : "Score = " + LeaderboardData.BaseScore + "  -  " + LeaderboardData.PointsPerSecond + " per second  -  "
                  + LeaderboardData.PointsPerBadTile + " per bad tile";
        }
        Refresh();
    }

    public void Refresh()
    {
        List<LeaderboardData.Entry> entries = LeaderboardData.Load(shown);
        int row = 0;
        foreach (Transform r in rowsParent)
        {
            if (!r.name.StartsWith("Row")) continue;
            Fill(r, row < entries.Count ? entries[row] : null);
            row++;
        }
        if (emptyMessage != null) emptyMessage.SetActive(entries.Count == 0);
        if (resetButton != null) resetButton.interactable = entries.Count > 0;
    }

    // First click asks "Sure?", the second click (within confirmTime) clears the shown results.
    void ResetClicked()
    {
        if (!confirming)
        {
            confirming = true;
            if (resetLabel != null) resetLabel.text = "Sure?";
            confirmRoutine = StartCoroutine(ConfirmTimeout());
            return;
        }
        ClearLeaderboard();
    }

    IEnumerator ConfirmTimeout()
    {
        yield return new WaitForSecondsRealtime(confirmTime);
        CancelConfirm();
    }

    void CancelConfirm()
    {
        confirming = false;
        if (confirmRoutine != null) StopCoroutine(confirmRoutine);
        confirmRoutine = null;
        if (resetLabel != null) resetLabel.text = "Reset";
    }

    // Clears the results of the game that is shown.
    public void ClearLeaderboard()
    {
        LeaderboardData.Clear(shown);
        CancelConfirm();
        Refresh();
    }

    void StyleTab(Button b, bool selected)
    {
        if (b == null) return;
        b.image.color = selected ? selectedColor : unselectedColor;
        b.transform.localScale = Vector3.one * (selected ? 1.08f : 1f);
    }

    void Fill(Transform row, LeaderboardData.Entry e)
    {
        SetText(row, "Name", e != null ? e.playerName : "");
        SetText(row, "Time", e != null ? LeaderboardData.FormatTime(e.seconds) : "");
        string bad = "";
        if (e != null) bad = shown == GameType.Checkers ? e.piecesLost + " / " + e.badTiles : e.badTiles.ToString();
        SetText(row, "Bad", bad);
        SetText(row, "Score", e != null ? e.score + " P" : "");

        Transform icon = row.Find("Icon");
        if (icon != null)
        {
            Image img = icon.GetComponentInChildren<Image>(true);
            bool hasIcon = e != null && characterIcons != null && e.characterIndex >= 0 && e.characterIndex < characterIcons.Length;
            img.enabled = hasIcon;
            if (hasIcon) img.sprite = characterIcons[e.characterIndex];
        }
    }

    static void SetText(Transform row, string child, string value)
    {
        Transform t = row.Find(child);
        if (t != null) t.GetComponent<TMP_Text>().text = value;
    }
}
