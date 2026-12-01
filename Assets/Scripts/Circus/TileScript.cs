using UnityEngine;

// Tile types: "good" tiles help the player, "bad" tiles hold them back.
public enum TileType
{
    Normal,
    Start,
    Finish,
    Forward,    // good: jump forward by "amount" tiles
    ExtraRoll,  // good: roll the dice again
    Back,       // bad: fall back by "amount" tiles
    SkipTurn    // bad: skip the next turn
}

// One board tile. The object's position is the tile's top surface (where characters stand).
public class TileScript : MonoBehaviour
{
    [Tooltip("Order on the board, 0 = start.")]
    public int index;
    public TileType type = TileType.Normal;
    [Tooltip("How many tiles to move for Forward / Back tiles.")]
    public int amount;

    public bool IsGood => type == TileType.Forward || type == TileType.ExtraRoll;
    public bool IsBad => type == TileType.Back || type == TileType.SkipTurn;

    public string Label
    {
        get
        {
            switch (type)
            {
                case TileType.Start: return "START";
                case TileType.Finish: return "FINISH";
                case TileType.Forward: return "+" + amount;
                case TileType.Back: return "-" + amount;
                case TileType.ExtraRoll: return "ROLL\nAGAIN";
                case TileType.SkipTurn: return "SKIP";
                default: return (index).ToString();
            }
        }
    }
}
