using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Saves the circus game in progress (players, tiles, whose turn, time played) as JSON
// in Application.persistentDataPath, so it survives scene changes and closing the game.
public static class GameSave
{
    const string FileName = "savegame.json";

    [Serializable]
    public class SavedPlayer
    {
        public string name;
        public int characterIndex;
        public bool isHuman;
        public int tile;
        public int skipTurns;
        public int badTiles;
    }

    [Serializable]
    public class Data
    {
        public List<SavedPlayer> players = new List<SavedPlayer>();
        public int currentPlayer;
        public float elapsedSeconds;
        public int tileCount;
        public string savedAt;
    }

    // Set before loading the Circus scene to continue the saved game instead of starting a new one.
    public static bool ResumeRequested;

    // True while the player is in Settings / Leaderboard opened from the pause menu,
    // so "Back" returns to the game instead of the main menu.
    public static bool ReturnToGame;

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
                if (data != null && data.players != null && data.players.Count > 0) return data;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not read the saved game: " + e.Message);
        }
        return null;
    }

    public static void Delete()
    {
        if (HasSave) File.Delete(FilePath);
    }
}
