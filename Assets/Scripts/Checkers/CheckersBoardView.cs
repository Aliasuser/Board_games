using System.Collections.Generic;
using UnityEngine;

// Maps board squares to world positions (and the mouse back to squares) and draws the
// highlight markers: pieces that can move, the selected piece, where it can go and the last move.
public class CheckersBoardView : MonoBehaviour
{
    [Tooltip("The Checkerboard model. Its centre is the centre of the board.")]
    public Transform boardModel;
    [Tooltip("Size of one square in world units (the Board Game Essentials board is 10 x 10 with 8 x 8 squares).")]
    public float squareSize = 1.25f;
    [Tooltip("Height of the playing surface above the board model's pivot.")]
    public float surfaceOffset = 0.07f;

    [Header("Highlight materials (transparent)")]
    public Material movableMaterial;
    public Material selectedMaterial;
    public Material targetMaterial;
    public Material lastMoveMaterial;
    public Material hoverMaterial;

    readonly List<GameObject> active = new List<GameObject>();
    readonly List<GameObject> pool = new List<GameObject>();
    readonly List<GameObject> lastMove = new List<GameObject>();
    GameObject hoverMark;

    Vector3 Center => boardModel != null ? boardModel.position : transform.position;
    public float SurfaceY => Center.y + surfaceOffset;

    public Vector3 SquareCenter(Vector2Int s)
    {
        float half = (CheckersBoard.Size - 1) * 0.5f;
        return new Vector3(Center.x + (s.x - half) * squareSize, SurfaceY, Center.z + (s.y - half) * squareSize);
    }

    // Square under the mouse (or any screen point); false when outside the board.
    public bool ScreenToSquare(Camera cam, Vector3 screenPos, out Vector2Int square)
    {
        square = default;
        if (cam == null) return false;
        Ray ray = cam.ScreenPointToRay(screenPos);
        Plane plane = new Plane(Vector3.up, new Vector3(0f, SurfaceY, 0f));
        if (!plane.Raycast(ray, out float dist)) return false;
        Vector3 p = ray.GetPoint(dist);
        float half = CheckersBoard.Size * 0.5f;
        int col = Mathf.FloorToInt((p.x - Center.x) / squareSize + half);
        int row = Mathf.FloorToInt((p.z - Center.z) / squareSize + half);
        square = new Vector2Int(col, row);
        return CheckersBoard.Inside(square);
    }

    // ---------- Highlights ----------

    public void ClearHighlights()
    {
        foreach (GameObject g in active)
        {
            g.SetActive(false);
            pool.Add(g);
        }
        active.Clear();
    }

    public void Highlight(Vector2Int s, Material m, float scale = 0.92f, float lift = 0.006f)
    {
        GameObject g = Take();
        g.transform.position = SquareCenter(s) + Vector3.up * lift;
        g.transform.localScale = Vector3.one * squareSize * scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        g.SetActive(true);
        active.Add(g);
    }

    public void ShowLastMove(CheckersMove m)
    {
        foreach (GameObject g in lastMove) Destroy(g);
        lastMove.Clear();
        if (m == null || lastMoveMaterial == null) return;
        foreach (Vector2Int s in new[] { m.From, m.To })
        {
            GameObject g = CreateQuad("LastMove");
            g.transform.position = SquareCenter(s) + Vector3.up * 0.003f;
            g.transform.localScale = Vector3.one * squareSize * 0.98f;
            g.GetComponent<Renderer>().sharedMaterial = lastMoveMaterial;
            lastMove.Add(g);
        }
    }

    public void SetHover(Vector2Int? s)
    {
        if (hoverMaterial == null) return;
        if (hoverMark == null)
        {
            hoverMark = CreateQuad("Hover");
            hoverMark.GetComponent<Renderer>().sharedMaterial = hoverMaterial;
        }
        hoverMark.SetActive(s.HasValue);
        if (!s.HasValue) return;
        hoverMark.transform.position = SquareCenter(s.Value) + Vector3.up * 0.008f;
        hoverMark.transform.localScale = Vector3.one * squareSize;
    }

    void Update()
    {
        // Selected / target markers breathe a little.
        float k = 1f + Mathf.Sin(Time.time * 5f) * 0.05f;
        foreach (GameObject g in active)
        {
            Renderer r = g.GetComponent<Renderer>();
            if (r.sharedMaterial == targetMaterial || r.sharedMaterial == selectedMaterial)
                g.transform.localScale = Vector3.one * squareSize * 0.85f * k;
        }
    }

    GameObject Take()
    {
        if (pool.Count > 0)
        {
            GameObject g = pool[pool.Count - 1];
            pool.RemoveAt(pool.Count - 1);
            return g;
        }
        return CreateQuad("Highlight");
    }

    GameObject CreateQuad(string name)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Quad);
        g.name = name;
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(transform, false);
        g.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        return g;
    }
}
