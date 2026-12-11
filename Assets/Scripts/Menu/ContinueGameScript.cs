using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Continue" option in the character select: shows the saved character and game progress,
// and continues that game when clicked. Hidden when there is no saved game.
public class ContinueGameScript : MonoBehaviour
{
    public SceneChangerScript sceneChanger;
    [Tooltip("Root object of the continue option (hidden when there is no save).")]
    public GameObject continueRoot;
    public TMP_Text infoText;
    public Image characterImage;
    [Tooltip("Character portraits in the same order as the character select.")]
    public Sprite[] characterSprites;
    public string[] characterNames = { "Evil Man", "Fallen Angel", "Fallen Angel II", "Golem", "Orc", "Warrior", "Warrior II" };

    void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        // The circus save is only offered while the circus game is picked.
        GameSave.Data save = GameMode.Current == GameType.Circus ? GameSave.Load() : null;
        if (continueRoot != null) continueRoot.SetActive(save != null);
        if (save == null) return;

        GameSave.SavedPlayer me = save.players[0];
        int bots = save.players.Count - 1;
        string character = me.characterIndex >= 0 && me.characterIndex < characterNames.Length ? characterNames[me.characterIndex] : "";

        if (infoText != null)
        {
            infoText.text = me.name + " - " + character + "\n"
                + "Tile " + me.tile + "/" + (save.tileCount - 1)
                + "  -  " + bots + (bots == 1 ? " bot" : " bots")
                + "  -  " + LeaderboardData.FormatTime(save.elapsedSeconds);
        }

        if (characterImage != null && characterSprites != null && me.characterIndex >= 0 && me.characterIndex < characterSprites.Length)
            characterImage.sprite = characterSprites[me.characterIndex];
    }

    // Hooked up to the Continue button.
    public void Continue()
    {
        if (sceneChanger != null) sceneChanger.ContinueGame();
    }
}
