using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Saves and loads finished games (the leaderboard) as JSON in Application.persistentDataPath.
public static class LeaderboardData
{
    public const int MaxEntries = 10;
    public const int BaseScore = 1000;
    public const int PointsPerSecond = 2;
    public const int PointsPerBadTile = 50;

    const string FileName = "leaderboard.json";

    [Serializable]
    public class Entry
    {
        public string playerName;
        public int characterIndex;
        public float seconds;
        public int badTiles;
        public int score;
        public string date;
    }

    [Serializable]
    class EntryList
    {
        public List<Entry> entries = new List<Entry>();
    }

    static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    // Score: the faster the win and the fewer bad tiles visited, the higher the score.
    public static int CalculateScore(float seconds, int badTiles)
    {
        int score = BaseScore - Mathf.RoundToInt(seconds) * PointsPerSecond - badTiles * PointsPerBadTile;
        return Mathf.Max(0, score);
    }

    public static List<Entry> Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                EntryList list = JsonUtility.FromJson<EntryList>(File.ReadAllText(FilePath));
                if (list != null && list.entries != null) return list.entries;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not read leaderboard: " + e.Message);
        }
        return new List<Entry>();
    }

    // Adds a result, keeps the best MaxEntries and returns the rank (1-based), or -1 if it didn't make the list.
    public static int Add(string playerName, int characterIndex, float seconds, int badTiles)
    {
        var entry = new Entry
        {
            playerName = playerName,
            characterIndex = characterIndex,
            seconds = seconds,
            badTiles = badTiles,
            score = CalculateScore(seconds, badTiles),
            date = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
        };

        List<Entry> entries = Load();
        entries.Add(entry);
        // Highest score first; on a tie the faster game wins.
        entries.Sort((a, b) => a.score != b.score ? b.score.CompareTo(a.score) : a.seconds.CompareTo(b.seconds));
        if (entries.Count > MaxEntries) entries.RemoveRange(MaxEntries, entries.Count - MaxEntries);

        File.WriteAllText(FilePath, JsonUtility.ToJson(new EntryList { entries = entries }, true));
        int rank = entries.IndexOf(entry);
        return rank >= 0 ? rank + 1 : -1;
    }

    public static void Clear()
    {
        if (File.Exists(FilePath)) File.Delete(FilePath);
    }

    public static string FormatTime(float seconds)
    {
        int s = Mathf.Max(0, Mathf.RoundToInt(seconds));
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }
}
