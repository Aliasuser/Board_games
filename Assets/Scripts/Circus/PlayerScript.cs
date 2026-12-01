using UnityEngine;
using System;
using System.Collections.Generic;

// Spawns the human player (character + name chosen in the main menu) and the bots.
public class PlayerScript : MonoBehaviour
{
    public GameObject[] playerPrefabs;
    public GameObject spawnPoint;
    private const string playerNameTxt = "playernames";

    // All spawned characters. [0] is always the human player, the rest are bots.
    public List<GameObject> SpawnedPlayers { get; } = new List<GameObject>();
    // Character (prefab) index of each spawned player, same order as SpawnedPlayers.
    public List<int> SpawnedCharacterIndices { get; } = new List<int>();

    // The saved game being continued, or null for a new game. Read by CircusGameScript.
    public GameSave.Data LoadedSave { get; private set; }

    void Start()
    {
        if (GameSave.ResumeRequested)
        {
            GameSave.ResumeRequested = false;
            LoadedSave = GameSave.Load();
        }

        if (LoadedSave != null) SpawnFromSave(LoadedSave);
        else SpawnNewGame();
    }

    // Continue: spawn exactly the same players (character, name) as in the saved game.
    void SpawnFromSave(GameSave.Data save)
    {
        Vector3 pos = spawnPoint.transform.position;
        foreach (GameSave.SavedPlayer sp in save.players)
        {
            int index = Mathf.Clamp(sp.characterIndex, 0, playerPrefabs.Length - 1);
            GameObject go = Instantiate(playerPrefabs[index], pos, Quaternion.identity);
            go.GetComponent<NameScript>().SetPlayerName(sp.name);
            SpawnedPlayers.Add(go);
            SpawnedCharacterIndices.Add(index);
            pos += new Vector3(0.2f, 0, 0.8f);
        }
    }

    void SpawnNewGame()
    {
        // A new game replaces the old saved game.
        GameSave.Delete();

        int characterIndex = Mathf.Clamp(PlayerPrefs.GetInt("SelectedCharacter", 0), 0, playerPrefabs.Length - 1);
        string playerName = PlayerPrefs.GetString("PlayerName", "Player");
        // The dropdown in the character select is the number of bots.
        int botCount = Mathf.Max(0, PlayerPrefs.GetInt("PlayerCount", 1));

        Vector3 pos = spawnPoint.transform.position;
        GameObject mainCharacter = Instantiate(playerPrefabs[characterIndex], pos, Quaternion.identity);
        mainCharacter.GetComponent<NameScript>().SetPlayerName(playerName);
        SpawnedPlayers.Add(mainCharacter);
        SpawnedCharacterIndices.Add(characterIndex);

        // Shuffle names so bots don't share a name.
        List<string> names = new List<string>(ReadLinesFromFile(playerNameTxt));
        names.Remove(playerName);
        for (int i = names.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (names[i], names[j]) = (names[j], names[i]);
        }

        for (int i = 0; i < botCount; i++)
        {
            pos += new Vector3(0.2f, 0, 0.8f);
            int prefabIndex = UnityEngine.Random.Range(0, playerPrefabs.Length);
            GameObject bot = Instantiate(playerPrefabs[prefabIndex], pos, Quaternion.identity);
            bot.GetComponent<NameScript>().SetPlayerName(i < names.Count ? names[i] : "Bot " + (i + 1));
            SpawnedPlayers.Add(bot);
            SpawnedCharacterIndices.Add(prefabIndex);
        }
    }

    string[] ReadLinesFromFile(string fileName)
    {
        TextAsset textAsset = Resources.Load<TextAsset>(fileName);
        if (textAsset != null)
            return textAsset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        Debug.LogError("File not found: " + fileName);
        return new string[0];
    }
}
