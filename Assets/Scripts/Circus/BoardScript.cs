using System.Collections.Generic;
using UnityEngine;

// The board is built in the scene: every child with a TileScript is one tile.
// Tiles are ordered by TileScript.index.
public class BoardScript : MonoBehaviour
{
    // Where each player stands on a tile, so they don't overlap.
    static readonly Vector2[] slotOffsets =
    {
        new Vector2(0f, -0.1f),
        new Vector2(-0.6f, 0.5f),
        new Vector2(0.6f, 0.5f),
        new Vector2(-0.6f, -0.55f),
        new Vector2(0.6f, -0.55f),
        new Vector2(0f, 0.65f),
        new Vector2(-0.7f, 0f),
        new Vector2(0.7f, 0f),
    };

    readonly List<TileScript> tiles = new List<TileScript>();

    public int TileCount => tiles.Count;
    public int LastIndex => tiles.Count - 1;

    void Awake()
    {
        tiles.AddRange(GetComponentsInChildren<TileScript>());
        tiles.Sort((a, b) => a.index.CompareTo(b.index));
        if (tiles.Count == 0) Debug.LogError("BoardScript: no TileScript children found.");
    }

    public TileScript GetTile(int index) => tiles[Mathf.Clamp(index, 0, LastIndex)];

    // Position where player "slot" stands on tile "index".
    public Vector3 GetStandPosition(int index, int slot)
    {
        Vector3 top = GetTile(index).transform.position;
        Vector2 o = slotOffsets[slot % slotOffsets.Length];
        return new Vector3(top.x + o.x, top.y, top.z + o.y);
    }
}
