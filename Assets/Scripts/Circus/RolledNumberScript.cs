using TMPro;
using UnityEngine;

public class RolledNumberScript : MonoBehaviour
{

    DiceRollScript diceRollScript;
    [SerializeField]
    TMP_Text rolledNumberText;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        diceRollScript = FindFirstObjectByType<DiceRollScript>();
    }

    // Update is called once per frame
    void Update()
    {
        if (diceRollScript != null && rolledNumberText != null)
        {
            if(diceRollScript.isLanded )
            {
                rolledNumberText.text = diceRollScript.diceFaceNumb;
            }else
            {
                rolledNumberText.text = "?";
            }
        }
        else
            Debug.LogError("DiceRollScript or RolledNumberText not found in the scene.");
    }
}
