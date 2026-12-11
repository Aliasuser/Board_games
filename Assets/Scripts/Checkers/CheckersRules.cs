using System.Collections.Generic;
using UnityEngine;

// Checkers rules (the Russian / Latvian "dambrete" variant), without any visuals:
//  - 8x8 board, pieces only on the dark squares, 12 pieces per side;
//  - men move one square diagonally forward, but capture forwards AND backwards;
//  - capturing is mandatory and continues while more captures are possible (multi-jump);
//  - captured pieces stay on the board until the move is finished and can't be jumped twice;
//  - a man that reaches the far row becomes a king (also in the middle of a capture, and then
//    continues capturing as a king);
//  - kings "fly": they move and capture any distance along a diagonal;
//  - a side with no pieces or no legal moves loses.
// Coordinates: row 0 is the White (player 1) back row, row 7 the Black back row.
public enum Side
{
    White = 0,
    Black = 1,
}

public class CheckersPieceData
{
    public int id;
    public Side side;
    public bool king;
    public int row;
    public int col;

    public Vector2Int Square => new Vector2Int(col, row);

    public CheckersPieceData Clone()
    {
        return new CheckersPieceData { id = id, side = side, king = king, row = row, col = col };
    }
}

public class CheckersMove
{
    // Every square the piece stands on, starting with its own square (x = column, y = row).
    public readonly List<Vector2Int> path = new List<Vector2Int>();
    // Squares of the captured pieces, in the order they are jumped.
    public readonly List<Vector2Int> captured = new List<Vector2Int>();
    // Path index where the man becomes a king (-1 = no promotion in this move).
    public int promoteAt = -1;

    public Vector2Int From => path[0];
    public Vector2Int To => path[path.Count - 1];
    public bool IsCapture => captured.Count > 0;
    public bool Promotes => promoteAt >= 0;

    public override string ToString()
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < path.Count; i++)
        {
            if (i > 0) sb.Append(IsCapture ? "x" : "-");
            sb.Append(CheckersBoard.SquareName(path[i]));
        }
        return sb.ToString();
    }
}

public class CheckersBoard
{
    public const int Size = 8;

    static readonly Vector2Int[] Directions =
    {
        new Vector2Int(1, 1), new Vector2Int(-1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1),
    };

    readonly CheckersPieceData[,] grid = new CheckersPieceData[Size, Size];   // [col, row]
    public readonly List<CheckersPieceData> pieces = new List<CheckersPieceData>();

    public static bool IsDark(int col, int row) => (col + row) % 2 == 0;
    public static bool Inside(Vector2Int s) => s.x >= 0 && s.x < Size && s.y >= 0 && s.y < Size;
    public static int PromotionRow(Side side) => side == Side.White ? Size - 1 : 0;
    public static int Forward(Side side) => side == Side.White ? 1 : -1;
    public static Side Other(Side side) => side == Side.White ? Side.Black : Side.White;
    public static string SquareName(Vector2Int s) => ((char)('a' + s.x)).ToString() + (s.y + 1);

    // The starting position: three rows of men for each side.
    public static CheckersBoard CreateStandard()
    {
        var b = new CheckersBoard();
        int id = 0;
        for (int row = 0; row < Size; row++)
        {
            if (row > 2 && row < Size - 3) continue;
            for (int col = 0; col < Size; col++)
            {
                if (!IsDark(col, row)) continue;
                b.Add(new CheckersPieceData { id = id++, side = row <= 2 ? Side.White : Side.Black, row = row, col = col });
            }
        }
        return b;
    }

    public void Add(CheckersPieceData p)
    {
        pieces.Add(p);
        grid[p.col, p.row] = p;
    }

    public CheckersPieceData At(Vector2Int s) => Inside(s) ? grid[s.x, s.y] : null;

    public CheckersPieceData Find(int id)
    {
        foreach (CheckersPieceData p in pieces)
            if (p.id == id) return p;
        return null;
    }

    public int Count(Side side)
    {
        int n = 0;
        foreach (CheckersPieceData p in pieces)
            if (p.side == side) n++;
        return n;
    }

    public int CountKings(Side side)
    {
        int n = 0;
        foreach (CheckersPieceData p in pieces)
            if (p.side == side && p.king) n++;
        return n;
    }

    public CheckersBoard Clone()
    {
        var b = new CheckersBoard();
        foreach (CheckersPieceData p in pieces) b.Add(p.Clone());
        return b;
    }

    // ---------- Move generation ----------

    // All legal moves of a side. If any capture exists, only captures are legal.
    public List<CheckersMove> GetLegalMoves(Side side)
    {
        var captures = new List<CheckersMove>();
        foreach (CheckersPieceData p in pieces)
            if (p.side == side) AddCaptures(p, captures);
        if (captures.Count > 0) return captures;

        var moves = new List<CheckersMove>();
        foreach (CheckersPieceData p in pieces)
            if (p.side == side) AddSimpleMoves(p, moves);
        return moves;
    }

    public List<CheckersMove> GetLegalMoves(Side side, Vector2Int from)
    {
        List<CheckersMove> all = GetLegalMoves(side);
        all.RemoveAll(m => m.From != from);
        return all;
    }

    public bool HasAnyMove(Side side) => GetLegalMoves(side).Count > 0;

    void AddSimpleMoves(CheckersPieceData p, List<CheckersMove> result)
    {
        foreach (Vector2Int d in Directions)
        {
            if (!p.king && d.y != Forward(p.side)) continue;   // men only step forward
            Vector2Int s = p.Square + d;
            while (Inside(s) && At(s) == null)
            {
                var m = new CheckersMove();
                m.path.Add(p.Square);
                m.path.Add(s);
                if (!p.king && s.y == PromotionRow(p.side)) m.promoteAt = 1;
                result.Add(m);
                if (!p.king) break;   // kings keep flying along the diagonal
                s += d;
            }
        }
    }

    void AddCaptures(CheckersPieceData p, List<CheckersMove> result)
    {
        var path = new List<Vector2Int> { p.Square };
        var captured = new List<Vector2Int>();
        CaptureSearch(p, p.Square, p.king, -1, path, captured, result);
    }

    // Depth-first search over every capture sequence. A sequence is only finished when no
    // further capture is possible (you are not allowed to stop in the middle).
    void CaptureSearch(CheckersPieceData p, Vector2Int at, bool king, int promoteAt,
                       List<Vector2Int> path, List<Vector2Int> captured, List<CheckersMove> result)
    {
        bool continued = false;
        foreach (Vector2Int d in Directions)
        {
            if (king)
            {
                // Fly over empty squares to the first piece on the diagonal.
                Vector2Int s = at + d;
                while (Inside(s) && IsEmptyFor(p, s)) s += d;
                if (!Inside(s) || !IsCapturable(p, s, captured)) continue;

                Vector2Int land = s + d;
                while (Inside(land) && IsEmptyFor(p, land))
                {
                    continued = true;
                    path.Add(land);
                    captured.Add(s);
                    CaptureSearch(p, land, true, promoteAt, path, captured, result);
                    path.RemoveAt(path.Count - 1);
                    captured.RemoveAt(captured.Count - 1);
                    land += d;
                }
            }
            else
            {
                Vector2Int over = at + d;
                Vector2Int land = at + d * 2;
                if (!Inside(land) || !IsCapturable(p, over, captured) || !IsEmptyFor(p, land)) continue;

                continued = true;
                bool promotes = land.y == PromotionRow(p.side);
                path.Add(land);
                captured.Add(over);
                CaptureSearch(p, land, promotes, promotes ? path.Count - 1 : -1, path, captured, result);
                path.RemoveAt(path.Count - 1);
                captured.RemoveAt(captured.Count - 1);
            }
        }

        if (!continued && captured.Count > 0)
        {
            var m = new CheckersMove { promoteAt = p.king ? -1 : promoteAt };
            m.path.AddRange(path);
            m.captured.AddRange(captured);
            result.Add(m);
        }
    }

    // The moving piece has left its starting square, so that square counts as empty.
    bool IsEmptyFor(CheckersPieceData mover, Vector2Int s)
    {
        CheckersPieceData q = At(s);
        return q == null || q == mover;
    }

    bool IsCapturable(CheckersPieceData mover, Vector2Int s, List<Vector2Int> alreadyCaptured)
    {
        CheckersPieceData q = At(s);
        return q != null && q.side != mover.side && !alreadyCaptured.Contains(s);
    }

    // ---------- Applying moves ----------

    // Moves the piece, removes the captured pieces and promotes. Returns the moved piece.
    public CheckersPieceData Apply(CheckersMove m)
    {
        CheckersPieceData p = At(m.From);
        if (p == null) return null;

        foreach (Vector2Int c in m.captured)
        {
            CheckersPieceData q = At(c);
            if (q == null) continue;
            grid[c.x, c.y] = null;
            pieces.Remove(q);
        }

        grid[p.col, p.row] = null;
        p.col = m.To.x;
        p.row = m.To.y;
        grid[p.col, p.row] = p;
        if (m.Promotes) p.king = true;
        return p;
    }

    // Moves a piece one square without any rules (used by the trap squares).
    public void Relocate(CheckersPieceData p, Vector2Int to)
    {
        grid[p.col, p.row] = null;
        p.col = to.x;
        p.row = to.y;
        grid[p.col, p.row] = p;
    }

    public void Promote(CheckersPieceData p)
    {
        p.king = true;
    }
}
