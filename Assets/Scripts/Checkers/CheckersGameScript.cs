using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// Checkers game: two sides take turns (White = the player from the character select, always first),
// against the computer or two people on one computer. The rules are in CheckersBoard, the special
// squares in CheckersSpecials and the piece animations in CheckersPieceView.
public class CheckersGameScript : MonoBehaviour
{
    [Header("References (found automatically if empty)")]
    public CheckersBoardView boardView;
    public CheckersSpecials specials;
    public CursorScript cursor;

    [Header("Pieces")]
    [Tooltip("Character prefabs in the same order as the character select.")]
    public GameObject[] characterPrefabs;
    public GameObject discPrefab;
    public Material whiteDiscMaterial;
    public Material blackDiscMaterial;
    public Material kingMaterial;
    public float discScale = 1.7f;
    public float characterScale = 1.1f;
    [Tooltip("Tick if the character sprites face right by default.")]
    public bool spritesFaceRight = true;

    [Header("UI")]
    public TMP_Text turnText;
    public TMP_Text messageText;
    public TMP_Text whiteInfoText;
    public TMP_Text blackInfoText;

    [Header("Game Over screen")]
    public GameObject gameOverScreen;
    public TMP_Text gameOverWinnerText;
    public TMP_Text gameOverScoreText;
    public float gameOverDelay = 2.5f;

    [Header("Sounds")]
    public AudioSource effectsSource;
    public AudioClip selectClip;
    public AudioClip moveClip;
    public AudioClip captureClip;
    public AudioClip promoteClip;
    public AudioClip boostClip;
    public AudioClip trapClip;
    public AudioClip freezeClip;
    public AudioClip errorClip;
    public AudioClip victoryClip;

    [Header("Timing")]
    public float secondsPerSquare = 0.4f;
    public float jumpDuration = 0.5f;
    public float jumpHeight = 1.1f;
    public float botThinkTime = 0.8f;
    [Tooltip("King moves in a row without a capture before the game ends (more pieces wins).")]
    public int maxQuietMoves = 30;

    class Player
    {
        public string name;
        public int characterIndex;
        public bool isHuman;
        public Side side;
        public int skipTurns;
        public int piecesLost;
        public int badSquares;
    }

    CheckersBoard board;
    readonly Player[] players = new Player[2];
    readonly Dictionary<int, CheckersPieceView> views = new Dictionary<int, CheckersPieceView>();
    Side current = Side.White;
    bool extraTurn;          // this turn was given by a Boost square (boosts don't chain)
    int quietMoves;
    bool started;
    bool gameOver;
    bool waitingForInput;    // the current player hasn't started moving yet (a clean save point)
    float gameStartTime;
    CheckersSave.Data turnSnapshot;
    Coroutine messageRoutine;
    bool cursorChanged;
    Vector2Int? pendingClick;   // a click on the board waiting to be handled by the human turn

    Player Current => players[(int)current];
    Player Opponent => players[(int)CheckersBoard.Other(current)];
    public bool IsGameOver => gameOver;

    void Awake()
    {
        if (boardView == null) boardView = FindFirstObjectByType<CheckersBoardView>();
        if (specials == null) specials = FindFirstObjectByType<CheckersSpecials>();
        if (cursor == null) cursor = FindFirstObjectByType<CursorScript>();
    }

    IEnumerator Start()
    {
        SetMessage("");
        if (gameOverScreen != null) gameOverScreen.SetActive(false);

        CheckersSave.Data save = null;
        if (CheckersSave.ResumeRequested)
        {
            CheckersSave.ResumeRequested = false;
            save = CheckersSave.Load();
        }

        if (save != null) LoadGame(save);
        else NewGame();

        specials.Build(boardView);
        SpawnViews();
        UpdateInfo();
        yield return null;

        started = true;
        if (save != null) ShowMessage("Game continued!", 2f);
        StartCoroutine(GameLoop());
    }

    // ---------- Setup ----------

    void NewGame()
    {
        CheckersSave.Delete();   // a new game replaces the old saved game
        board = CheckersBoard.CreateStandard();
        specials.Generate();

        int character = Mathf.Clamp(PlayerPrefs.GetInt("SelectedCharacter", 0), 0, characterPrefabs.Length - 1);
        string playerName = PlayerPrefs.GetString("PlayerName", "Player");
        bool vsBot = GameMode.CheckersVsBot;

        // The second side gets a different character, so the two armies are easy to tell apart.
        int other = UnityEngine.Random.Range(0, characterPrefabs.Length - 1);
        if (other >= character) other++;
        string otherName = vsBot ? RandomName(playerName) : PlayerPrefs.GetString("Player2Name", "Player 2");
        if (!vsBot && otherName == playerName) otherName += " 2";   // keep the two names apart

        players[0] = new Player { name = playerName, characterIndex = character, isHuman = true, side = Side.White };
        players[1] = new Player { name = otherName, characterIndex = other, isHuman = !vsBot, side = Side.Black };
        current = Side.White;
        gameStartTime = Time.time;   // scaled time: time spent paused doesn't count
    }

    void LoadGame(CheckersSave.Data save)
    {
        board = new CheckersBoard();
        foreach (CheckersSave.SavedPiece sp in save.pieces)
            board.Add(new CheckersPieceData { id = sp.id, side = sp.side, king = sp.king, col = sp.col, row = sp.row });
        specials.Load(save.specials);

        for (int i = 0; i < 2; i++)
        {
            CheckersSave.SavedPlayer p = save.players[i];
            players[i] = new Player
            {
                name = p.name,
                characterIndex = Mathf.Clamp(p.characterIndex, 0, characterPrefabs.Length - 1),
                isHuman = p.isHuman,
                side = (Side)i,
                skipTurns = p.skipTurns,
                piecesLost = p.piecesLost,
                badSquares = p.badSquares,
            };
        }
        current = save.currentSide;
        quietMoves = save.quietMoves;
        extraTurn = save.extraTurn;
        gameStartTime = Time.time - save.elapsedSeconds;
    }

    void SpawnViews()
    {
        Camera cam = Camera.main;
        foreach (CheckersPieceData p in board.pieces)
        {
            Player owner = players[(int)p.side];
            var go = new GameObject();
            go.transform.SetParent(transform, false);
            go.transform.position = boardView.SquareCenter(p.Square);
            var view = go.AddComponent<CheckersPieceView>();
            view.Init(p.id, p.side, discPrefab, p.side == Side.White ? whiteDiscMaterial : blackDiscMaterial, kingMaterial,
                      characterPrefabs[owner.characterIndex], discScale, characterScale, spritesFaceRight, cam);
            if (p.king) view.SetKingInstant();
            if (owner.skipTurns > 0) view.SetFrozen(true);
            views[p.id] = view;
        }
    }

    string RandomName(string exclude)
    {
        TextAsset names = Resources.Load<TextAsset>("playernames");
        if (names == null) return "Bot";
        var list = new List<string>(names.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
        list.Remove(exclude);
        return list.Count > 0 ? list[UnityEngine.Random.Range(0, list.Count)] : "Bot";
    }

    // ---------- Turns ----------

    IEnumerator GameLoop()
    {
        while (!gameOver)
        {
            Player p = Current;
            List<CheckersMove> moves = board.GetLegalMoves(current);
            if (moves.Count == 0)
            {
                // No pieces or no moves left: the other side wins.
                Win(Opponent, board.Count(current) == 0 ? "" : p.name + " can't move!");
                yield break;
            }

            if (quietMoves >= maxQuietMoves)
            {
                EndByMoveLimit();
                yield break;
            }

            // Autosave at the start of every turn.
            turnSnapshot = CreateSnapshot();
            CheckersSave.Save(turnSnapshot);

            if (p.skipTurns > 0)
            {
                p.skipTurns--;
                SetFrozen(p.side, false);
                UpdateInfo();
                SetTurn(p.name + " is frozen!");
                ShowMessage(p.name + " skips this turn!", 1.6f);
                PlaySound(freezeClip);
                yield return new WaitForSeconds(1.6f);
                NextTurn();
                continue;
            }

            bool capture = moves[0].IsCapture;
            if (p.isHuman)
                SetTurn((players[1].isHuman ? p.name + "'s turn" : "Your turn, " + p.name + "!") + (capture ? " - you must capture!" : ""));
            else
                SetTurn(p.name + " is thinking...");

            CheckersMove chosen = null;
            waitingForInput = true;
            if (p.isHuman)
            {
                yield return HumanTurn(moves, m => chosen = m);
            }
            else
            {
                yield return new WaitForSeconds(botThinkTime);
                chosen = ChooseBotMove(moves);
                waitingForInput = false;
                CheckersPieceView v = ViewAt(chosen.From);
                boardView.Highlight(chosen.From, boardView.selectedMaterial);
                if (v != null) v.SetSelected(true);
                yield return new WaitForSeconds(0.45f);
                if (v != null) v.SetSelected(false);
                boardView.ClearHighlights();
                for (int i = 0; i < chosen.path.Count - 1; i++)
                    yield return AnimateStep(chosen, i);
            }

            yield return FinishMove(chosen);
            if (gameOver) yield break;
        }
    }

    // The human picks a piece, then where it goes. Captures with several jumps are played
    // one jump at a time; the piece can be changed until the first step is made.
    IEnumerator HumanTurn(List<CheckersMove> moves, Action<CheckersMove> done)
    {
        Camera cam = Camera.main;
        var movable = new HashSet<Vector2Int>();
        foreach (CheckersMove m in moves) movable.Add(m.From);

        List<CheckersMove> candidates = null;
        CheckersPieceView selectedView = null;
        int step = 0;
        ShowChoices(movable, null, 0);

        while (true)
        {
            if (PauseGameScript.IsPaused || gameOver) { yield return null; continue; }

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            Vector2Int sq = new Vector2Int(-1, -1);
            bool onBoard = !overUi && boardView.ScreenToSquare(cam, MousePosition, out sq);
            if (!onBoard) sq = new Vector2Int(-1, -1);

            bool isTarget = candidates != null && IsNextSquare(candidates, step, sq);
            bool isMovable = step == 0 && movable.Contains(sq);
            UpdateCursor(onBoard, isTarget, isMovable);
            boardView.SetHover(onBoard && (isTarget || isMovable) ? sq : (Vector2Int?)null);

            if (MouseClicked && onBoard) pendingClick = sq;
            if (pendingClick.HasValue)
            {
                sq = pendingClick.Value;
                pendingClick = null;
                isTarget = candidates != null && IsNextSquare(candidates, step, sq);
                isMovable = step == 0 && movable.Contains(sq);
                if (cursor != null) cursor.ClickedButtonCursor();
                if (isMovable)
                {
                    // Select (or change) the piece.
                    if (selectedView != null) selectedView.SetSelected(false);
                    candidates = moves.FindAll(m => m.From == sq);
                    selectedView = ViewAt(sq);
                    if (selectedView != null) selectedView.SetSelected(true);
                    PlaySound(selectClip);
                    ShowChoices(movable, candidates, 0);
                }
                else if (isTarget)
                {
                    waitingForInput = false;
                    if (selectedView != null) selectedView.SetSelected(false);
                    candidates = candidates.FindAll(m => m.path[step + 1] == sq);
                    boardView.ClearHighlights();
                    boardView.SetHover(null);
                    yield return AnimateStep(candidates[0], step);
                    step++;

                    if (candidates[0].path.Count == step + 1)
                    {
                        RestoreCursor();
                        done(candidates[0]);
                        yield break;
                    }
                    ShowChoices(null, candidates, step);   // more jumps to make with the same piece
                }
                else
                {
                    PlaySound(errorClip);
                    CheckersPieceData clicked = board.At(sq);
                    if (step > 0) ShowMessage("Keep jumping with the same piece!", 1.5f);
                    else if (clicked != null && clicked.side == current && moves[0].IsCapture) ShowMessage("You must capture!", 1.5f);
                    else if (clicked != null && clicked.side != current) ShowMessage("That's not your piece!", 1.2f);
                }
            }
            yield return null;
        }
    }

    static bool IsNextSquare(List<CheckersMove> candidates, int step, Vector2Int sq)
    {
        foreach (CheckersMove m in candidates)
            if (m.path.Count > step + 1 && m.path[step + 1] == sq) return true;
        return false;
    }

    void ShowChoices(HashSet<Vector2Int> movable, List<CheckersMove> candidates, int step)
    {
        boardView.ClearHighlights();
        if (movable != null && step == 0)
            foreach (Vector2Int s in movable) boardView.Highlight(s, boardView.movableMaterial);
        if (candidates == null || candidates.Count == 0) return;
        boardView.Highlight(candidates[0].path[step], boardView.selectedMaterial);
        var shown = new HashSet<Vector2Int>();
        foreach (CheckersMove m in candidates)
            if (m.path.Count > step + 1 && shown.Add(m.path[step + 1])) boardView.Highlight(m.path[step + 1], boardView.targetMaterial);
    }

    // Animates one step of a move: a walk for a normal move, a jump for a capture.
    IEnumerator AnimateStep(CheckersMove m, int step)
    {
        CheckersPieceView v = ViewAt(m.path[step]);
        if (v == null) yield break;
        Vector3 target = boardView.SquareCenter(m.path[step + 1]);

        if (m.IsCapture)
        {
            CheckersPieceView victim = ViewAt(m.captured[step]);
            PlaySound(moveClip);
            StartCoroutine(KillAfter(victim, jumpDuration * 0.55f));
            yield return v.JumpTo(target, jumpDuration * Mathf.Lerp(1f, 1.6f, Mathf.InverseLerp(2f, 7f, Vector2Int.Distance(m.path[step], m.path[step + 1]))), jumpHeight);
        }
        else
        {
            PlaySound(moveClip);
            yield return v.WalkTo(target, secondsPerSquare, boardView.squareSize);
        }

        // The view is found by square, so it has to follow the piece square by square.
        moving[m.path[step + 1]] = v;
        moving.Remove(m.path[step]);

        if (m.promoteAt == step + 1)
        {
            PlaySound(promoteClip);
            ShowMessage("King!", 1.2f);
            yield return v.Promote();
        }
    }

    // Views that are in the middle of a move (their square in the board model is not updated yet).
    readonly Dictionary<Vector2Int, CheckersPieceView> moving = new Dictionary<Vector2Int, CheckersPieceView>();
    readonly HashSet<int> dying = new HashSet<int>();

    IEnumerator KillAfter(CheckersPieceView victim, float delay)
    {
        if (victim == null) yield break;
        dying.Add(victim.Id);
        yield return new WaitForSeconds(delay);
        PlaySound(captureClip);
        yield return victim.Die();
    }

    CheckersPieceView ViewAt(Vector2Int sq)
    {
        if (moving.TryGetValue(sq, out CheckersPieceView mv)) return mv;
        CheckersPieceData p = board.At(sq);
        if (p == null || dying.Contains(p.id)) return null;
        return views.TryGetValue(p.id, out CheckersPieceView v) ? v : null;
    }

    // After the animation: update the rules model, apply the special square and pass the turn.
    IEnumerator FinishMove(CheckersMove m)
    {
        moving.Clear();
        foreach (Vector2Int c in m.captured)
        {
            CheckersPieceData q = board.At(c);
            if (q != null) views.Remove(q.id);
        }
        CheckersPieceData piece = board.Apply(m);
        dying.Clear();
        boardView.ShowLastMove(m);

        Player p = Current;
        Opponent.piecesLost += m.captured.Count;
        if (m.captured.Count > 1) ShowMessage(p.name + " captured " + m.captured.Count + " pieces!", 1.5f);
        // Like in real checkers only king moves without a capture count towards a draw
        // (men can only go forward, so they can't shuffle forever).
        bool kingMove = piece != null && piece.king && !m.Promotes;
        quietMoves = kingMove && !m.IsCapture ? quietMoves + 1 : 0;
        UpdateInfo();

        bool again = false;
        SpecialSquare special = specials.At(m.To);
        if (special != null && piece != null)
        {
            yield return new WaitForSeconds(0.25f);
            yield return ApplySpecial(piece, special, result => again = result);
            UpdateInfo();
        }

        yield return new WaitForSeconds(0.35f);
        if (again)
        {
            extraTurn = true;
        }
        else
        {
            extraTurn = false;
            NextTurn();
        }
    }

    // Special square effects. They don't chain: a piece pushed by a trap onto another special
    // square doesn't trigger it, and a Boost doesn't work during a turn that came from a Boost.
    IEnumerator ApplySpecial(CheckersPieceData piece, SpecialSquare sq, Action<bool> moveAgain)
    {
        Player p = Current;
        CheckersPieceView v = views.TryGetValue(piece.id, out CheckersPieceView found) ? found : null;
        specials.Flash(sq.Square);
        moveAgain(false);

        switch (sq.effect)
        {
            case SquareEffect.Boost:
                if (extraTurn)
                {
                    ShowMessage("Boost! But " + p.name + " already has an extra move.", 1.6f);
                    break;
                }
                PlaySound(boostClip);
                ShowMessage("BOOST! " + p.name + " moves again!", 1.8f);
                if (v != null) yield return v.Hop(0.3f, 0.5f);
                moveAgain(true);
                break;

            case SquareEffect.Crown:
                if (piece.king)
                {
                    ShowMessage("Already a king - the crown stays for someone else.", 1.6f);
                    break;
                }
                board.Promote(piece);
                specials.Use(sq);
                quietMoves = 0;
                PlaySound(promoteClip);
                ShowMessage("CROWN! " + p.name + " gets a free king!", 1.8f);
                if (v != null) yield return v.Promote();
                break;

            case SquareEffect.Trap:
                p.badSquares++;
                specials.Use(sq);
                PlaySound(trapClip);
                List<Vector2Int> back = BackSquares(piece);
                if (back.Count == 0)
                {
                    ShowMessage("TRAP! But there is no room to fall back.", 1.6f);
                    if (v != null) yield return v.Hop(0.2f, 0.15f);
                    break;
                }
                ShowMessage("TRAP! " + p.name + "'s piece is pushed back!", 1.8f);
                Vector2Int to = back[UnityEngine.Random.Range(0, back.Count)];
                if (v != null) yield return v.PushBack(boardView.SquareCenter(to), secondsPerSquare * 1.8f);
                board.Relocate(piece, to);
                boardView.ShowLastMove(null);
                break;

            case SquareEffect.Freeze:
                p.badSquares++;
                p.skipTurns = 1;
                specials.Use(sq);
                PlaySound(freezeClip);
                ShowMessage("ICE! " + p.name + " will skip the next turn!", 1.8f);
                SetFrozen(p.side, true);
                break;
        }
    }

    // Free dark squares one step back towards the piece's own side.
    List<Vector2Int> BackSquares(CheckersPieceData piece)
    {
        var result = new List<Vector2Int>();
        int back = -CheckersBoard.Forward(piece.side);
        foreach (int dx in new[] { -1, 1 })
        {
            Vector2Int s = new Vector2Int(piece.col + dx, piece.row + back);
            if (CheckersBoard.Inside(s) && board.At(s) == null) result.Add(s);
        }
        return result;
    }

    void NextTurn()
    {
        current = CheckersBoard.Other(current);
    }

    void SetFrozen(Side side, bool frozen)
    {
        foreach (CheckersPieceData p in board.pieces)
            if (p.side == side && views.TryGetValue(p.id, out CheckersPieceView v)) v.SetFrozen(frozen);
    }

    // ---------- Computer player ----------

    // Looks three half-moves ahead (my move, the best answer, my best reply) and counts the pieces
    // (a king is worth three men). The special square under the first move adds or costs a bit,
    // and a little randomness keeps the games different.
    CheckersMove ChooseBotMove(List<CheckersMove> moves)
    {
        CheckersMove best = moves[0];
        float bestScore = float.MinValue;
        Side me = current;

        foreach (CheckersMove m in moves)
        {
            CheckersBoard after = board.Clone();
            CheckersPieceData moved = after.Apply(m);
            float score = Search(after, CheckersBoard.Other(me), me, botDepth - 1, float.MinValue, float.MaxValue);

            SpecialSquare sq = specials.At(m.To);
            if (sq != null)
            {
                switch (sq.effect)
                {
                    case SquareEffect.Boost: score += extraTurn ? 0f : 0.8f; break;
                    case SquareEffect.Crown: score += moved != null && !moved.king ? 1.8f : 0f; break;
                    case SquareEffect.Trap: score -= 0.7f; break;     // a wasted move
                    case SquareEffect.Freeze: score -= 1.2f; break;   // a whole lost turn
                }
            }

            score += UnityEngine.Random.Range(0f, botRandomness);
            if (score > bestScore)
            {
                bestScore = score;
                best = m;
            }
        }
        return best;
    }

    [Header("Computer player")]
    [Tooltip("Half-moves the computer looks ahead (more = stronger and slower).")]
    public int botDepth = 3;
    public float botRandomness = 0.25f;

    // Minimax with alpha-beta pruning.
    static float Search(CheckersBoard b, Side toMove, Side me, int depth, float alpha, float beta)
    {
        List<CheckersMove> moves = b.GetLegalMoves(toMove);
        if (moves.Count == 0) return toMove == me ? -100f - depth : 100f + depth;   // the side to move has lost
        if (depth <= 0) return Evaluate(b, me);

        bool maximizing = toMove == me;
        float best = maximizing ? float.MinValue : float.MaxValue;
        foreach (CheckersMove m in moves)
        {
            CheckersBoard next = b.Clone();
            next.Apply(m);
            float v = Search(next, CheckersBoard.Other(toMove), me, depth - 1, alpha, beta);
            if (maximizing)
            {
                best = Mathf.Max(best, v);
                alpha = Mathf.Max(alpha, v);
            }
            else
            {
                best = Mathf.Min(best, v);
                beta = Mathf.Min(beta, v);
            }
            if (beta <= alpha) break;
        }
        return best;
    }

    // Material (men 1, kings 3), plus small bonuses for advanced men and a guarded back row.
    static float Evaluate(CheckersBoard b, Side me)
    {
        float score = 0f;
        foreach (CheckersPieceData p in b.pieces)
        {
            float v;
            if (p.king) v = 3f;
            else
            {
                int progress = p.side == Side.White ? p.row : CheckersBoard.Size - 1 - p.row;
                v = 1f + progress * 0.05f + (progress == 0 ? 0.1f : 0f);
            }
            score += p.side == me ? v : -v;
        }
        return score;
    }

    // ---------- End of the game ----------

    void EndByMoveLimit()
    {
        int white = board.Count(Side.White) + board.CountKings(Side.White);
        int black = board.Count(Side.Black) + board.CountKings(Side.Black);
        if (white == black)
        {
            Draw();
            return;
        }
        Win(players[white > black ? 0 : 1], "Move limit reached - more pieces wins!");
    }

    void Win(Player winner, string reason)
    {
        gameOver = true;
        CheckersSave.Delete();   // finished games can't be continued
        boardView.ClearHighlights();
        boardView.SetHover(null);
        RestoreCursor();

        float seconds = Time.time - gameStartTime;
        int score = LeaderboardData.CalculateCheckersScore(seconds, winner.piecesLost, winner.badSquares);
        int rank = LeaderboardData.AddCheckers(winner.name, winner.characterIndex, seconds, winner.piecesLost, winner.badSquares);

        bool humanWon = winner.isHuman && !players[1].isHuman;
        string winnerLine = humanWon ? "You win, " + winner.name + "!" : winner.name + " wins!";
        SetTurn(winnerLine);
        ShowMessage(reason, 0f);
        PlayerPrefs.SetString("LastWinner", winner.name);

        PauseGameScript pause = FindFirstObjectByType<PauseGameScript>();
        if (pause != null) pause.enabled = false;

        string result = "Score: " + score + " P\nTime: " + LeaderboardData.FormatTime(seconds)
                        + "   Lost pieces: " + winner.piecesLost + "   Bad squares: " + winner.badSquares;
        if (rank > 0) result += "\n#" + rank + " on the checkers leaderboard!";

        PlayVictory();
        foreach (CheckersPieceData p in board.pieces)
        {
            if (!views.TryGetValue(p.id, out CheckersPieceView v)) continue;
            if (p.side == winner.side) StartCoroutine(v.Celebrate());
            else StartCoroutine(DefeatLater(v));
        }
        StartCoroutine(ShowGameOver(winnerLine, result));
    }

    void Draw()
    {
        gameOver = true;
        CheckersSave.Delete();
        boardView.ClearHighlights();
        RestoreCursor();
        SetTurn("Draw!");
        PauseGameScript pause = FindFirstObjectByType<PauseGameScript>();
        if (pause != null) pause.enabled = false;
        StartCoroutine(ShowGameOver("Draw!", "Nobody could win in " + maxQuietMoves + " king moves.\nTime: " + LeaderboardData.FormatTime(Time.time - gameStartTime)));
    }

    IEnumerator DefeatLater(CheckersPieceView v)
    {
        yield return new WaitForSeconds(UnityEngine.Random.Range(0.1f, 0.6f));
        if (v != null) v.PlayDefeat();
    }

    void PlayVictory()
    {
        if (MusicPlaylist.Instance != null) MusicPlaylist.Instance.Stop();   // starts again in the next scene
        PlaySound(victoryClip);
    }

    IEnumerator ShowGameOver(string winnerLine, string result)
    {
        yield return new WaitForSeconds(gameOverDelay);
        if (gameOverWinnerText != null) gameOverWinnerText.text = winnerLine;
        if (gameOverScoreText != null) gameOverScoreText.text = result;
        if (gameOverScreen != null) gameOverScreen.SetActive(true);
    }

    // ---------- Saving ----------

    CheckersSave.Data CreateSnapshot()
    {
        var data = new CheckersSave.Data
        {
            currentSide = current,
            elapsedSeconds = Time.time - gameStartTime,
            quietMoves = quietMoves,
            extraTurn = extraTurn,
        };
        foreach (CheckersPieceData p in board.pieces)
            data.pieces.Add(new CheckersSave.SavedPiece { id = p.id, side = p.side, king = p.king, col = p.col, row = p.row });
        foreach (SpecialSquare s in specials.squares)
            data.specials.Add(new SpecialSquare { col = s.col, row = s.row, effect = s.effect, used = s.used });
        foreach (Player p in players)
        {
            data.players.Add(new CheckersSave.SavedPlayer
            {
                name = p.name,
                characterIndex = p.characterIndex,
                isHuman = p.isHuman,
                skipTurns = p.skipTurns,
                piecesLost = p.piecesLost,
                badSquares = p.badSquares,
            });
        }
        return data;
    }

    // Saves the game in progress. Returns false if there is nothing to save (not started / already over).
    // While the player is still choosing, the exact current state is saved; in the middle of a move
    // the state from the start of this turn is used (with the up-to-date play time).
    public bool SaveProgress()
    {
        if (!started || gameOver || board == null) return false;
        CheckersSave.Data data = waitingForInput || turnSnapshot == null ? CreateSnapshot() : turnSnapshot;
        data.elapsedSeconds = Time.time - gameStartTime;
        CheckersSave.Save(data);
        return true;
    }

    void OnApplicationQuit()
    {
        SaveProgress();
    }

    // ---------- UI, sound, cursor ----------

    // Mouse through the Input System (the project uses it for the UI), with the old Input as a fallback.
    static Vector3 MousePosition
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Mouse.current != null) return UnityEngine.InputSystem.Mouse.current.position.ReadValue();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePosition;
#else
            return Vector3.zero;
#endif
        }
    }

    static bool MouseClicked
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Mouse.current != null) return UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }
    }

    static bool MouseHeld
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Mouse.current != null) return UnityEngine.InputSystem.Mouse.current.leftButton.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButton(0);
#else
            return false;
#endif
        }
    }

    void UpdateInfo()
    {
        SetInfo(whiteInfoText, players[0]);
        SetInfo(blackInfoText, players[1]);
    }

    void SetInfo(TMP_Text text, Player p)
    {
        if (text == null || p == null) return;
        int pieces = board.Count(p.side);
        int kings = board.CountKings(p.side);
        text.text = p.name + (p.isHuman ? "" : " (bot)") + "\n" + pieces + (pieces == 1 ? " piece" : " pieces")
                    + (kings > 0 ? "  -  " + kings + (kings == 1 ? " king" : " kings") : "")
                    + (p.skipTurns > 0 ? "\nFROZEN" : "");
    }

    void UpdateCursor(bool onBoard, bool isTarget, bool isMovable)
    {
        if (cursor == null) return;
        if (MouseHeld) return;   // keep the "clicked" cursor while the button is held
        if (isTarget) { cursor.OnButtonCursor(); cursorChanged = true; }
        else if (isMovable) { cursor.OnPropCursor(); cursorChanged = true; }
        else if (cursorChanged) RestoreCursor();
    }

    void RestoreCursor()
    {
        if (cursor != null && cursorChanged) cursor.DefaultCursor();
        cursorChanged = false;
    }

    void PlaySound(AudioClip clip)
    {
        if (clip == null) return;
        if (effectsSource == null) effectsSource = gameObject.AddComponent<AudioSource>();
        effectsSource.volume = GameSettings.SfxVolume;
        effectsSource.PlayOneShot(clip);
    }

    void SetTurn(string msg)
    {
        if (turnText != null) turnText.text = msg;
    }

    void SetMessage(string msg)
    {
        if (messageText != null) messageText.text = msg;
    }

    void ShowMessage(string msg, float duration)
    {
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        SetMessage(msg);
        if (duration > 0f) messageRoutine = StartCoroutine(ClearMessage(duration));
    }

    IEnumerator ClearMessage(float duration)
    {
        yield return new WaitForSeconds(duration);
        SetMessage("");
    }
}
