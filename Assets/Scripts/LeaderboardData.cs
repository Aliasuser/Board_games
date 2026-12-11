using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Saves and loads finished games (the leaderboards) as JSON in Application.persistentDataPath.
// Every board game has its own list: leaderboard.json (circus) and leaderboard_checkers.json.
public static class LeaderboardData
{
    public const int MaxEntries = 10;
    public const int BaseScore = 1000;
    public const int PointsPerSecond = 2;
    public const int PointsPerBadTile = 50;

    // Checkers: a game takes longer, so time counts less; every lost piece and bad square costs points.
    public const int CheckersPointsPerSecond = 1;
    public const int CheckersPointsPerLostPiece = 40;
    public const int CheckersPointsPerBadSquare = 30;

    [Serializable]
    public class Entry
    {
        public string playerName;
        public int characterIndex;
        public float seconds;
        public int badTiles;     // circus: bad tiles, checkers: trap / ice squares
        public int piecesLost;   // checkers only
        public int score;
        public string date;
    }

    [Serializable]
    class EntryList
    {
        public List<Entry> entries = new List<Entry>();
    }

    static string FilePath(GameType game) =>
        Path.Combine(Application.persistentDataPath, game == GameType.Checkers ? "leaderboard_checkers.json" : "leaderboard.json");

    // Circus score: the faster the win and the fewer bad tiles visited, the higher the score.
    public static int CalculateScore(float seconds, int badTiles)
    {
        int score = BaseScore - Mathf.RoundToInt(seconds) * PointsPerSecond - badTiles * PointsPerBadTile;
        return Mathf.Max(0, score);
    }

    public static int CalculateCheckersScore(float seconds, int piecesLost, int badSquares)
    {
        int score = BaseScore - Mathf.RoundToInt(seconds) * CheckersPointsPerSecond
                    - piecesLost * CheckersPointsPerLostPiece - badSquares * CheckersPointsPerBadSquare;
        return Mathf.Max(0, score);
    }

    public static List<Entry> Load() => Load(GameType.Circus);

    public static List<Entry> Load(GameType game)
    {
        try
        {
            if (File.Exists(FilePath(game)))
            {
                EntryList list = JsonUtility.FromJson<EntryList>(File.ReadAllText(FilePath(game)));
                if (list != null && list.entries != null) return list.entries;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not read leaderboard: " + e.Message);
        }
        return new List<Entry>();
    }

    // Circus result. Returns the rank (1-based), or -1 if it didn't make the list.
    public static int Add(string playerName, int characterIndex, float seconds, int badTiles)
    {
        return Add(GameType.Circus, new Entry
        {
            playerName = playerName,
            characterIndex = characterIndex,
            seconds = seconds,
            badTiles = badTiles,
            score = CalculateScore(seconds, badTiles),
        });
    }

    // Checkers result. Returns the rank (1-based), or -1 if it didn't make the list.
    public static int AddCheckers(string playerName, int characterIndex, float seconds, int piecesLost, int badSquares)
    {
        return Add(GameType.Checkers, new Entry
        {
            playerName = playerName,
            characterIndex = characterIndex,
            seconds = seconds,
            badTiles = badSquares,
            piecesLost = piecesLost,
            score = CalculateCheckersScore(seconds, piecesLost, badSquares),
        });
    }

    static int Add(GameType game, Entry entry)
    {
        entry.date = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        List<Entry> entries = Load(game);
        entries.Add(entry);
        // Highest score first; on a tie the faster game wins.
        entries.Sort((a, b) => a.score != b.score ? b.score.CompareTo(a.score) : a.seconds.CompareTo(b.seconds));
        if (entries.Count > MaxEntries) entries.RemoveRange(MaxEntries, entries.Count - MaxEntries);

        File.WriteAllText(FilePath(game), JsonUtility.ToJson(new EntryList { entries = entries }, true));
        int rank = entries.IndexOf(entry);
        return rank >= 0 ? rank + 1 : -1;
    }

    public static void Clear() => Clear(GameType.Circus);

    public static void Clear(GameType game)
    {
        if (File.Exists(FilePath(game))) File.Delete(FilePath(game));
    }

    public static string FormatTime(float seconds)
    {
        int s = Mathf.Max(0, Mathf.RoundToInt(seconds));
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }
}
