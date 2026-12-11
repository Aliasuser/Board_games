using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Special squares that speed up or slow down the game. They are placed on dark squares of the
// middle rows, always as a mirrored pair (one on each half of the board) so the game stays fair.
public enum SquareEffect
{
    None = 0,
    Boost = 1,    // good: the same player moves again
    Crown = 2,    // good: the piece becomes a king at once (used up)
    Trap = 3,     // bad: the piece is pushed one square back towards its own side (used up)
    Freeze = 4,   // bad: the player skips the next turn (used up)
}

[Serializable]
public class SpecialSquare
{
    public int col;
    public int row;
    public SquareEffect effect;
    public bool used;

    public Vector2Int Square => new Vector2Int(col, row);
    public bool IsGood => effect == SquareEffect.Boost || effect == SquareEffect.Crown;
}

public class CheckersSpecials : MonoBehaviour
{
    [Header("Layout")]
    [Tooltip("Pairs of each effect placed at the start of a new game.")]
    public int boostPairs = 1;
    public int crownPairs = 1;
    public int trapPairs = 1;
    public int freezePairs = 1;

    [Header("Looks")]
    public Material boostMaterial;
    public Material crownMaterial;
    public Material trapMaterial;
    public Material freezeMaterial;
    public TMP_FontAsset labelFont;
    [Tooltip("The square marks gently pulse so they catch the eye.")]
    public float pulseSpeed = 2.2f;

    public readonly List<SpecialSquare> squares = new List<SpecialSquare>();
    readonly Dictionary<Vector2Int, Transform> marks = new Dictionary<Vector2Int, Transform>();
    CheckersBoardView view;

    public static string Label(SquareEffect e)
    {
        switch (e)
        {
            case SquareEffect.Boost: return "BOOST";
            case SquareEffect.Crown: return "CROWN";
            case SquareEffect.Trap: return "TRAP";
            case SquareEffect.Freeze: return "ICE";
            default: return "";
        }
    }

    // Random mirrored layout. Boost / Trap / Ice go on the empty middle rows (3 and 4), the Crown
    // on rows 2 and 5: those start under pieces and show up once the pieces move away.
    public void Generate()
    {
        squares.Clear();
        List<Vector2Int> middle = DarkSquaresInRow(3);
        List<Vector2Int> front = DarkSquaresInRow(2);

        int m = 0;
        for (int i = 0; i < boostPairs; i++) AddPair(middle, ref m, SquareEffect.Boost);
        for (int i = 0; i < trapPairs; i++) AddPair(middle, ref m, SquareEffect.Trap);
        for (int i = 0; i < freezePairs; i++) AddPair(middle, ref m, SquareEffect.Freeze);
        int f = 0;
        for (int i = 0; i < crownPairs; i++) AddPair(front, ref f, SquareEffect.Crown);
    }

    static List<Vector2Int> DarkSquaresInRow(int row)
    {
        var list = new List<Vector2Int>();
        for (int col = 0; col < CheckersBoard.Size; col++)
            if (CheckersBoard.IsDark(col, row)) list.Add(new Vector2Int(col, row));
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    // The square and its mirror image on the other half of the board.
    void AddPair(List<Vector2Int> from, ref int index, SquareEffect effect)
    {
        if (index >= from.Count) return;
        Vector2Int s = from[index++];
        Vector2Int mirror = new Vector2Int(CheckersBoard.Size - 1 - s.x, CheckersBoard.Size - 1 - s.y);
        squares.Add(new SpecialSquare { col = s.x, row = s.y, effect = effect });
        squares.Add(new SpecialSquare { col = mirror.x, row = mirror.y, effect = effect });
    }

    public void Load(List<SpecialSquare> saved)
    {
        squares.Clear();
        foreach (SpecialSquare s in saved)
            squares.Add(new SpecialSquare { col = s.col, row = s.row, effect = s.effect, used = s.used });
    }

    public SpecialSquare At(Vector2Int s)
    {
        foreach (SpecialSquare sq in squares)
            if (!sq.used && sq.col == s.x && sq.row == s.y) return sq;
        return null;
    }

    // Crown, Trap and Ice squares disappear after one use (a crown would draw every piece there, and
    // a trap that stays could be used again and again to waste a move). Boost squares stay.
    public void Use(SpecialSquare sq)
    {
        if (sq.effect == SquareEffect.Boost) return;
        sq.used = true;
        if (marks.TryGetValue(sq.Square, out Transform mark) && mark != null)
            StartCoroutine(ShrinkAway(mark));
        marks.Remove(sq.Square);
    }

    // ---------- Visuals ----------

    public void Build(CheckersBoardView boardView)
    {
        view = boardView;
        foreach (Transform t in marks.Values)
            if (t != null) Destroy(t.gameObject);
        marks.Clear();

        foreach (SpecialSquare sq in squares)
        {
            if (sq.used) continue;
            marks[sq.Square] = CreateMark(sq);
        }
    }

    Transform CreateMark(SpecialSquare sq)
    {
        var root = new GameObject("Special_" + sq.effect + "_" + CheckersBoard.SquareName(sq.Square)).transform;
        root.SetParent(transform, false);
        root.position = view.SquareCenter(sq.Square) + Vector3.up * 0.004f;

        GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Quad);
        tile.name = "Tile";
        Destroy(tile.GetComponent<Collider>());
        tile.transform.SetParent(root, false);
        tile.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        tile.transform.localScale = Vector3.one * view.squareSize * 0.9f;
        tile.GetComponent<Renderer>().sharedMaterial = MaterialFor(sq.effect);

        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(root, false);
        labelGo.transform.localPosition = new Vector3(0f, 0.01f, -view.squareSize * 0.3f);
        labelGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var label = labelGo.AddComponent<TextMeshPro>();
        if (labelFont != null) label.font = labelFont;
        label.text = Label(sq.effect);
        label.fontSize = 2.2f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.outlineWidth = 0.25f;
        label.outlineColor = new Color32(0, 0, 0, 200);
        label.rectTransform.sizeDelta = new Vector2(view.squareSize, 0.5f);
        return root;
    }

    Material MaterialFor(SquareEffect e)
    {
        switch (e)
        {
            case SquareEffect.Boost: return boostMaterial;
            case SquareEffect.Crown: return crownMaterial;
            case SquareEffect.Trap: return trapMaterial;
            default: return freezeMaterial;
        }
    }

    void Update()
    {
        // Gentle pulse of the special squares.
        float s = 1f + Mathf.Sin(Time.time * pulseSpeed) * 0.04f;
        foreach (Transform t in marks.Values)
            if (t != null) t.localScale = new Vector3(s, 1f, s);
    }

    // Small "pop" on the square when it triggers.
    public void Flash(Vector2Int square)
    {
        if (marks.TryGetValue(square, out Transform mark) && mark != null)
            StartCoroutine(Pop(mark));
    }

    System.Collections.IEnumerator Pop(Transform t)
    {
        Transform tile = t.Find("Tile");
        if (tile == null) yield break;
        Vector3 baseScale = tile.localScale;
        float time = 0f;
        while (time < 0.35f)
        {
            time += Time.deltaTime;
            tile.localScale = baseScale * (1f + Mathf.Sin(time / 0.35f * Mathf.PI) * 0.25f);
            yield return null;
        }
        tile.localScale = baseScale;
    }

    System.Collections.IEnumerator ShrinkAway(Transform t)
    {
        float time = 0f;
        Vector3 start = t.localScale;
        while (time < 0.5f)
        {
            time += Time.deltaTime;
            t.localScale = Vector3.Lerp(start, Vector3.zero, time / 0.5f);
            yield return null;
        }
        Destroy(t.gameObject);
    }
}
