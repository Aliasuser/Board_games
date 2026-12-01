using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Lauciņu veidi: "labie" palīdz, "kaitējošie" traucē.
public enum TileType
{
    Normal,
    Start,
    Finish,
    Forward,    // labais: lec uz priekšu par "amount" lauciņiem
    ExtraRoll,  // labais: met kauliņu vēlreiz
    Back,       // kaitējošais: atpakaļ par "amount" lauciņiem
    SkipTurn    // kaitējošais: izlaiž nākamo gājienu
}

[System.Serializable]
public class TileDef
{
    public TileType type = TileType.Normal;
    public int amount = 0;

    public TileDef() { }

    public TileDef(TileType type, int amount = 0)
    {
        this.type = type;
        this.amount = amount;
    }
}

public enum BoardLayout
{
    UShape,  // lauciņi U formā apkārt kauliņa galdam
    Line     // visi lauciņi vienā rindā
}

// Spēles sākumā uzģenerē 15 lauciņu laukumu.
public class BoardScript : MonoBehaviour
{
    [Header("Izkārtojums")]
    public BoardLayout layout = BoardLayout.UShape;
    [Tooltip("Attālums starp lauciņu centriem.")]
    public float spacing = 2.2f;
    [Tooltip("U formai: cik tālu no centra ir sānu kolonnas.")]
    public float sideOffset = 6.6f;
    [Tooltip("Line formai: rindas Z pozīcija.")]
    public float lineZ = -7f;
    [Tooltip("Lauciņa augšējās virsmas augstums.")]
    public float tileTopY = 0.65f;

    [Header("Lauciņa izskats")]
    [Tooltip("Ja tukšs, lauciņš būs vienkāršs kubs.")]
    public GameObject tilePrefab;
    public Vector3 tileSize = new Vector3(1.6f, 0.4f, 1.6f);
    public TMP_FontAsset labelFont;

    [Header("Lauciņi (15 gab.)")]
    public List<TileDef> tiles = new List<TileDef>
    {
        new TileDef(TileType.Start),         // 0
        new TileDef(TileType.Normal),        // 1
        new TileDef(TileType.Normal),        // 2
        new TileDef(TileType.Forward, 2),    // 3  labais
        new TileDef(TileType.Normal),        // 4
        new TileDef(TileType.Back, 2),       // 5  kaitējošais
        new TileDef(TileType.ExtraRoll),     // 6  labais
        new TileDef(TileType.Normal),        // 7
        new TileDef(TileType.SkipTurn),      // 8  kaitējošais
        new TileDef(TileType.Forward, 3),    // 9  labais
        new TileDef(TileType.Normal),        // 10
        new TileDef(TileType.Back, 3),       // 11 kaitējošais
        new TileDef(TileType.Normal),        // 12
        new TileDef(TileType.Back, 4),       // 13 kaitējošais
        new TileDef(TileType.Finish),        // 14
    };

    // Kur uz lauciņa stāv katrs spēlētājs, lai tie nesaliptu kopā.
    static readonly Vector2[] slotOffsets =
    {
        new Vector2(0f, 0f),
        new Vector2(-0.45f, 0.35f),
        new Vector2(0.45f, 0.35f),
        new Vector2(-0.45f, -0.35f),
        new Vector2(0.45f, -0.35f),
        new Vector2(0f, 0.55f),
        new Vector2(0f, -0.55f),
        new Vector2(-0.55f, 0f),
    };

    readonly List<Transform> tileRoots = new List<Transform>();

    public int TileCount => tiles.Count;
    public int LastIndex => tiles.Count - 1;
    public bool IsBuilt => tileRoots.Count > 0;

    void Awake()
    {
        if (labelFont == null) labelFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Bangers SDF");
        Build();
    }

    public TileDef GetTile(int index) => tiles[Mathf.Clamp(index, 0, LastIndex)];

    // Pozīcija, kur stāv spēlētājs ar numuru "slot" uz lauciņa "index".
    public Vector3 GetStandPosition(int index, int slot)
    {
        Vector3 center = tileRoots[Mathf.Clamp(index, 0, LastIndex)].position;
        Vector2 o = slotOffsets[slot % slotOffsets.Length];
        return new Vector3(center.x + o.x, tileTopY, center.z + o.y);
    }

    public void Build()
    {
        foreach (Transform t in tileRoots) if (t != null) Destroy(t.gameObject);
        tileRoots.Clear();

        List<Vector3> positions = layout == BoardLayout.UShape ? UShapePositions(tiles.Count) : LinePositions(tiles.Count);

        for (int i = 0; i < tiles.Count; i++)
        {
            tileRoots.Add(CreateTile(i, tiles[i], positions[i]));
        }
    }

    List<Vector3> LinePositions(int count)
    {
        var list = new List<Vector3>();
        float startX = -(count - 1) * spacing * 0.5f;
        for (int i = 0; i < count; i++)
            list.Add(new Vector3(startX + i * spacing, 0f, lineZ));
        return list;
    }

    // Kreisā kolonna (uz priekšu -> atpakaļ), aizmugurējā rinda (pa labi), labā kolonna (atpakaļ -> uz priekšu).
    List<Vector3> UShapePositions(int count)
    {
        var list = new List<Vector3>();
        int side = count / 3;
        int back = count - side * 2;
        float colStartZ = -(side - 1) * spacing * 0.5f;
        float backZ = colStartZ + (side - 1) * spacing + spacing;
        float backStartX = -(back - 1) * spacing * 0.5f;

        for (int i = 0; i < side; i++) list.Add(new Vector3(-sideOffset, 0f, colStartZ + i * spacing));
        for (int i = 0; i < back; i++) list.Add(new Vector3(backStartX + i * spacing, 0f, backZ));
        for (int i = side - 1; i >= 0; i--) list.Add(new Vector3(sideOffset, 0f, colStartZ + i * spacing));
        return list;
    }

    Transform CreateTile(int index, TileDef def, Vector3 pos)
    {
        var root = new GameObject("Tile_" + index).transform;
        root.SetParent(transform, false);
        root.position = new Vector3(pos.x, tileTopY, pos.z);

        GameObject block;
        if (tilePrefab != null)
        {
            block = Instantiate(tilePrefab, root);
        }
        else
        {
            block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.SetParent(root, false);
            block.transform.localScale = tileSize;
        }
        block.name = "Block";
        block.transform.localPosition = new Vector3(0f, -tileSize.y * 0.5f, 0f);

        Color color = ColorFor(def.type);
        foreach (Renderer r in block.GetComponentsInChildren<Renderer>())
            r.material.color = color;

        // Uzraksts, kas guļ uz lauciņa virsmas.
        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(root, false);
        labelGo.transform.localPosition = new Vector3(0f, 0.01f, 0f);
        labelGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var label = labelGo.AddComponent<TextMeshPro>();
        if (labelFont != null) label.font = labelFont;
        label.rectTransform.sizeDelta = new Vector2(tileSize.x * 0.9f, tileSize.z * 0.6f);
        label.enableAutoSizing = true;
        label.fontSizeMin = 0.5f;
        label.fontSizeMax = 8f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.outlineWidth = 0.2f;
        label.outlineColor = new Color32(0, 0, 0, 255);
        label.text = LabelFor(index, def);

        return root;
    }

    public static Color ColorFor(TileType type)
    {
        switch (type)
        {
            case TileType.Start: return new Color(0.35f, 0.6f, 0.95f);
            case TileType.Finish: return new Color(1f, 0.8f, 0.15f);
            case TileType.Forward: return new Color(0.25f, 0.8f, 0.3f);
            case TileType.ExtraRoll: return new Color(0.2f, 0.85f, 0.85f);
            case TileType.Back: return new Color(0.9f, 0.2f, 0.2f);
            case TileType.SkipTurn: return new Color(0.6f, 0.25f, 0.75f);
            default: return new Color(0.55f, 0.45f, 0.35f);
        }
    }

    static string LabelFor(int index, TileDef def)
    {
        switch (def.type)
        {
            case TileType.Start: return "START";
            case TileType.Finish: return "FINIŠS";
            case TileType.Forward: return "+" + def.amount;
            case TileType.Back: return "-" + def.amount;
            case TileType.ExtraRoll: return "x2";
            case TileType.SkipTurn: return "STOP";
            default: return index.ToString();
        }
    }
}
