
using UnityEngine;

public class ChooseCharacterScript : MonoBehaviour
{

    public GameObject[] characters;
    int characterIndex;

    public GameObject inputField;
    public GameObject countField;
    string characterName;
    public int playerCount;
    public SceneChangerScript sceneChangerScript;
    [Tooltip("Circus / Checkers tabs. Without it the Play button always starts the circus game.")]
    public GameModeSelector gameModeSelector;
    [Tooltip("Name of the second player (checkers, 2 PLAYERS). Shown by GameModeSelector only in that mode.")]
    public TMPro.TMP_InputField secondNameField;

   
    void Awake()
    {
        characterIndex = 0;
        foreach (GameObject character in characters)
        {
            character.SetActive(false);
        }
        characters[characterIndex].SetActive(true);
    }
    
    public void NextCharacter()
    {
        characters[characterIndex].SetActive(false);
        characterIndex++;
        if(characterIndex == characters.Length)
        {
            characterIndex = 0;
        }
        characters[characterIndex].SetActive(true);
    }

    public void PreviousCharacter()
    {
        characters[characterIndex].SetActive(false);
        characterIndex--;
        if (characterIndex == -1)
        {
            characterIndex = characters.Length-1;
        }
        characters[characterIndex].SetActive(true);
    }

    public void Play()
    {
        characterName = inputField.GetComponent<TMPro.TMP_InputField>().text;
        int option = countField.GetComponent<TMPro.TMP_Dropdown>().value;
        bool checkers = gameModeSelector != null && gameModeSelector.Mode == GameType.Checkers;
        if (characterName.Length > 2)
        {
            PlayerPrefs.SetInt("SelectedCharacter", characterIndex);
            PlayerPrefs.SetString("PlayerName", characterName);
            if (checkers)
            {
                bool vsBot = option == 0;
                if (!vsBot && secondNameField != null)
                {
                    // Two people: the second player needs a name too.
                    string secondName = secondNameField.text.Trim();
                    if (secondName.Length < 3)
                    {
                        secondNameField.Select();
                        return;
                    }
                    PlayerPrefs.SetString("Player2Name", secondName);
                }
                GameMode.CheckersVsBot = vsBot;
                StartCoroutine(sceneChangerScript.Delay("checkers", characterIndex, characterName, 2));
            }
            else
            {
                playerCount = option + 1;
                PlayerPrefs.SetInt("PlayerCount", playerCount);
                StartCoroutine(sceneChangerScript.Delay("play", characterIndex, characterName, playerCount));
            }
        }
        else
        {
           inputField.GetComponent<TMPro.TMP_InputField>().Select();
        }
    }
}
