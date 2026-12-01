using UnityEngine;
using System;
using System.Collections.Generic;

public class PlayerScript : MonoBehaviour
{

    public GameObject[] playerPrefabs;
    int characterIndex;
    public GameObject spawnPoint;
    int[] otherPlayers;
    int otherPlayersIndex;
    private const string playerNameTxt = "playernames";

    // Visi uzspawnotie spēlētāji. [0] ir galvenais (cilvēks), pārējie - pretinieki.
    public List<GameObject> SpawnedPlayers { get; } = new List<GameObject>();


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        characterIndex = PlayerPrefs.GetInt("SelectedCharacter", 0);
        GameObject mainCharacter = Instantiate(playerPrefabs[characterIndex], spawnPoint.transform.position, Quaternion.identity);
        mainCharacter.GetComponent<NameScript>().SetPlayerName(PlayerPrefs.GetString("PlayerName", "PlayerName"));
        SpawnedPlayers.Add(mainCharacter);

        otherPlayers = new int[PlayerPrefs.GetInt("PlayerCount", 1)];
        string[] nameArray = ReadLinesFromFile(playerNameTxt);

        for(int i= 0; i<otherPlayers.Length-1; i++)
        {
            spawnPoint.transform.position += new Vector3(0.2f, 0, 0.8f);
            otherPlayersIndex = UnityEngine.Random.Range(0, playerPrefabs.Length);
            GameObject character = Instantiate(playerPrefabs[otherPlayersIndex], spawnPoint.transform.position, Quaternion.identity);
            character.GetComponent<NameScript>().SetPlayerName(nameArray.Length > 0 ? nameArray[UnityEngine.Random.Range(0, nameArray.Length)] : "Bots " + (i + 1));
            SpawnedPlayers.Add(character);
        }
    }

    string[] ReadLinesFromFile(string playerNameTxt)
    {
        TextAsset textAsset = Resources.Load<TextAsset>(playerNameTxt);
        if(textAsset != null)
        {
            return textAsset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
           
        }
        else
        {
            Debug.LogError("File not found: " + playerNameTxt);
            return new string[0];
        }
    }


    // Update is called once per frame
    void Update()
    {
        
    }
}
