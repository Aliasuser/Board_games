using UnityEngine;

public enum GameType
{
    Circus = 0,
    Checkers = 1,
}

// Which board game was picked in the character select. Kept in PlayerPrefs so it is remembered
// between scenes and after the game is closed.
public static class GameMode
{
    const string ModeKey = "GameMode";
    const string OpponentKey = "CheckersOpponent";

    public const string CircusScene = "Circus";
    public const string CheckersScene = "Checkers";

    public static GameType Current
    {
        get => (GameType)Mathf.Clamp(PlayerPrefs.GetInt(ModeKey, 0), 0, 1);
        set => PlayerPrefs.SetInt(ModeKey, (int)value);
    }

    // Checkers: true = the second side is played by the computer, false = two people on one computer.
    public static bool CheckersVsBot
    {
        get => PlayerPrefs.GetInt(OpponentKey, 0) == 0;
        set => PlayerPrefs.SetInt(OpponentKey, value ? 0 : 1);
    }
}
