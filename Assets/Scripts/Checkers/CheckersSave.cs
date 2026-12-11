using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Saves the checkers game in progress (pieces, special squares, players, whose turn, time played)
// as JSON in Application.persistentDataPath, so it can be continued later.
public static class CheckersSave
{
    const string FileName = "savegame_checkers.json";

    [Serializable]
    public class SavedPiece
    {
        public int id;
        public Side side;
        public bool king;
        public int col;
        public int row;
    }

    [Serializable]
    public class SavedPlayer
    {
        public string name;
        public int characterIndex;
        public bool isHuman;
        public int skipTurns;
        public int piecesLost;
        public int badSquares;
    }

    [Serializable]
    public class Data
    {
        public List<SavedPiece> pieces = new List<SavedPiece>();
        public List<SpecialSquare> specials = new List<SpecialSquare>();
        public List<SavedPlayer> players = new List<SavedPlayer>();   // [0] = White, [1] = Black
        public Side currentSide;
        public float elapsedSeconds;
        public int quietMoves;
        public bool extraTurn;
        public string savedAt;
    }

    // Set before loading the Checkers scene to continue the saved game instead of starting a new one.
    public static bool ResumeRequested;

    static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    public static bool HasSave => File.Exists(FilePath);

    public static void Save(Data data)
    {
        data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
    }

    public static Data Load()
    {
        try
        {
            if (HasSave)
            {
                Data data = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath));
                if (data != null && data.players != null && data.players.Count == 2 && data.pieces != null) return data;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not read the saved checkers game: " + e.Message);
        }
        return null;
    }

    public static void Delete()
    {
        if (HasSave) File.Delete(FilePath);
    }
}
