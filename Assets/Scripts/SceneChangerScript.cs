using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;

public class SceneChangerScript : MonoBehaviour
{
    [Tooltip("Small delay so the click sound can be heard before the scene changes.")]
    public float loadDelay = 0.2f;


    public SaveLoadScript saveLoadScript;
    public FadeScript fadeScript;


    void Awake()
    {
        if (fadeScript == null) fadeScript = FindFirstObjectByType<FadeScript>();
        if (saveLoadScript == null) saveLoadScript = FindFirstObjectByType<SaveLoadScript>();
    }

    bool changingScene;

    public void CloseGame()
    {
        SaveGameIfInProgress();
        StartCoroutine(Delay("quit", -1, "", -1));
    }

    // Saves the circus or checkers game if we are leaving it in the middle of a game.
    // Returns true if it saved. Also remembers which game it was, so "Back" / "Continue" return to it.
    static bool SaveGameIfInProgress()
    {
        CircusGameScript circus = FindFirstObjectByType<CircusGameScript>();
        if (circus != null && circus.SaveProgress())
        {
            GameMode.Current = GameType.Circus;
            return true;
        }
        CheckersGameScript checkers = FindFirstObjectByType<CheckersGameScript>();
        if (checkers != null && checkers.SaveProgress())
        {
            GameMode.Current = GameType.Checkers;
            return true;
        }
        return false;
    }

    // Is there a saved game of the currently picked board game?
    static bool HasSaveForCurrentGame => GameMode.Current == GameType.Checkers ? CheckersSave.HasSave : GameSave.HasSave;

    public IEnumerator Delay(string action, int charIndex, string playerName, int playerCount)
    {
        // Ignore a second request while already changing scene (e.g. click + pointer down on the same button).
        if (changingScene) yield break;
        changingScene = true;

        if(string.Equals(action, "quit", StringComparison.OrdinalIgnoreCase))
        {
            yield return new WaitForSecondsRealtime(0.5f);
            //PlayerPrefs.DeleteAll();
            yield return fadeScript.FadeOut(0.5f);
            Application.Quit();

            /* if (UnityEditor.EditorApplication.isPlaying) 
                 UnityEditor.EditorApplication.isPlaying = false;
             else
             {
                 yield return fadeScript.FadeOut(0.5f);
                 Application.Quit();
             }*/



        }
        else if(string.Equals(action, "play", StringComparison.OrdinalIgnoreCase))
        {
            yield return fadeScript.FadeOut(0.5f);
            saveLoadScript.SavePlayerData(charIndex, playerName, playerCount);
            GameSave.ResumeRequested = false;   // new game
            Time.timeScale = 1f;
            SceneManager.LoadScene(2, LoadSceneMode.Single);
        }
        else if (string.Equals(action, "checkers", StringComparison.OrdinalIgnoreCase))
        {
            yield return fadeScript.FadeOut(0.5f);
            saveLoadScript.SavePlayerData(charIndex, playerName, playerCount);
            CheckersSave.ResumeRequested = false;   // new game
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameMode.CheckersScene, LoadSceneMode.Single);
        }
        else if(string.Equals(action, "menu", StringComparison.OrdinalIgnoreCase))
        {
            yield return fadeScript.FadeOut(0.5f);
            Time.timeScale = 1f;
            SceneManager.LoadScene(0, LoadSceneMode.Single);
        }
        else if (string.Equals(action, "settings", StringComparison.OrdinalIgnoreCase))
        {
            yield return fadeScript.FadeOut(0.5f);
            Time.timeScale = 1f;
            SceneManager.LoadScene(1, LoadSceneMode.Single);
        }
        else if (string.Equals(action, "leaderboard", StringComparison.OrdinalIgnoreCase))
        {
            yield return fadeScript.FadeOut(0.5f);
            Time.timeScale = 1f;
            SceneManager.LoadScene(3, LoadSceneMode.Single);
        }
        else if (string.Equals(action, "continue", StringComparison.OrdinalIgnoreCase))
        {
            yield return fadeScript.FadeOut(0.5f);
            Time.timeScale = 1f;
            if (GameMode.Current == GameType.Checkers)
            {
                CheckersSave.ResumeRequested = true;
                SceneManager.LoadScene(GameMode.CheckersScene, LoadSceneMode.Single);
            }
            else
            {
                GameSave.ResumeRequested = true;
                SceneManager.LoadScene(2, LoadSceneMode.Single);
            }
        }
    }

    public void LoadScene(string sceneName)
    {
        StartCoroutine(LoadAfterDelay(sceneName));
    }

    public void ToMainMenu()
    {
        SaveGameIfInProgress();          // keep the game so it can be continued from the character select
        GameSave.ReturnToGame = false;
        StartCoroutine(Delay("menu", -1, "", -1));
    }

    public void ToSettings()
    {
        // Opened from the pause menu: save the game and come back to it afterwards.
        GameSave.ReturnToGame = SaveGameIfInProgress();
        StartCoroutine(Delay("settings", -1, "", -1));
    }

    public void ToLeaderboard()
    {
        GameSave.ReturnToGame = SaveGameIfInProgress();
        StartCoroutine(Delay("leaderboard", -1, "", -1));
    }

    // Continue the saved game of the picked board game (character select).
    public void ContinueGame()
    {
        if (!HasSaveForCurrentGame) return;
        StartCoroutine(Delay("continue", -1, "", -1));
    }

    // "Back" in Settings / Leaderboard: back to the game if we came from it, otherwise to the main menu.
    public void Back()
    {
        if (GameSave.ReturnToGame && HasSaveForCurrentGame)
        {
            GameSave.ReturnToGame = false;
            StartCoroutine(Delay("continue", -1, "", -1));
        }
        else
        {
            GameSave.ReturnToGame = false;
            StartCoroutine(Delay("menu", -1, "", -1));
        }
    }



    IEnumerator LoadAfterDelay(string sceneName)
    {
        yield return new WaitForSecondsRealtime(loadDelay);
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    IEnumerator Exit()
    {
        yield return new WaitForSeconds(0.8f);

        /*#if UNITY_EDITOR
                // UnityEditor only exists inside the editor, so it must be wrapped,
                // otherwise building the game fails.
                UnityEditor.EditorApplication.isPlaying = false;
        #else
                Application.Quit();
        #endif*/

        /*if (UnityEditor.EditorApplication.isPlaying)
        {
            UnityEditor.EditorApplication.isPlaying = false;
        }
        else
        {
            Application.Quit();
        }*/

        Application.Quit();
    }
}
