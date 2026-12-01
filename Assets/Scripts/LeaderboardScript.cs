using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Fills the leaderboard rows (Row1..Row10) with saved results.
public class LeaderboardScript : MonoBehaviour
{
    [Tooltip("Parent of the rows (each row has Icon, Name, Time, Bad and Score children).")]
    public Transform rowsParent;
    [Tooltip("Character icons in the same order as the character select / player prefabs.")]
    public Sprite[] characterIcons;
    [Tooltip("Shown when no games have been played yet.")]
    public GameObject emptyMessage;

    void Start()
    {
        Refresh();
    }

    public void Refresh()
    {
        List<LeaderboardData.Entry> entries = LeaderboardData.Load();
        int row = 0;
        foreach (Transform r in rowsParent)
        {
            if (!r.name.StartsWith("Row")) continue;
            Fill(r, row < entries.Count ? entries[row] : null);
            row++;
        }
        if (emptyMessage != null) emptyMessage.SetActive(entries.Count == 0);
    }

    // Hook this up to a "Clear" button if you want one.
    public void ClearLeaderboard()
    {
        LeaderboardData.Clear();
        Refresh();
    }

    void Fill(Transform row, LeaderboardData.Entry e)
    {
        SetText(row, "Name", e != null ? e.playerName : "");
        SetText(row, "Time", e != null ? LeaderboardData.FormatTime(e.seconds) : "");
        SetText(row, "Bad", e != null ? e.badTiles.ToString() : "");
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
