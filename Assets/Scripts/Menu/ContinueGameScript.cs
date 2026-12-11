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
        // Only the save of the picked board game is offered.
        if (GameMode.Current == GameType.Checkers)
        {
            RefreshCheckers();
            return;
        }

        GameSave.Data save = GameSave.Load();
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

    void RefreshCheckers()
    {
        CheckersSave.Data save = CheckersSave.Load();
        if (continueRoot != null) continueRoot.SetActive(save != null);
        if (save == null) return;

        CheckersSave.SavedPlayer me = save.players[0];
        CheckersSave.SavedPlayer other = save.players[1];
        int mine = 0, theirs = 0;
        foreach (CheckersSave.SavedPiece p in save.pieces)
        {
            if (p.side == Side.White) mine++;
            else theirs++;
        }

        if (infoText != null)
        {
            infoText.text = me.name + " vs " + other.name + (other.isHuman ? "" : " (bot)") + "\n"
                + "Pieces " + mine + ":" + theirs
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
