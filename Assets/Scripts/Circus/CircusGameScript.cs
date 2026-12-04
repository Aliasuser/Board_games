using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Circus board game logic: turns in order (human player always first), dice rolls,
// characters hopping tile by tile, and good / bad tiles.
public class CircusGameScript : MonoBehaviour
{
    [Header("References (found automatically if empty)")]
    public BoardScript board;
    public PlayerScript playerScript;
    public DiceRollScript dice;

    [Header("UI")]
    public TMP_Text turnText;
    public TMP_Text messageText;

    [Header("Game Over screen")]
    public GameObject gameOverScreen;
    public TMP_Text gameOverWinnerText;
    public TMP_Text gameOverScoreText;
    [Tooltip("Seconds of victory dance before the Game Over screen appears.")]
    public float gameOverDelay = 2f;

    [Header("Victory sound")]
    [Tooltip("Played once when somebody wins. The background music stops.")]
    public AudioClip victoryClip;
    public AudioSource victorySource;

    [Header("Turns")]
    [Tooltip("Bots roll the dice on their own.")]
    public bool autoRollBots = true;
    public float botRollDelay = 1.2f;

    [Header("Movement")]
    [Tooltip("Seconds to walk from one tile to the next.")]
    public float walkDurationPerTile = 0.45f;
    [Tooltip("Winner's celebration jump.")]
    public float jumpDuration = 0.35f;
    public float jumpHeight = 0.8f;
    [Tooltip("Extra gap between the character's feet and the tile surface.")]
    public float standOffsetY = 0.02f;

    [Header("Characters")]
    [Tooltip("Characters are scaled by this on the board so they read well from the camera.")]
    public float characterScale = 2f;
    [Tooltip("Tilt the flat sprites back so they face the camera.")]
    public bool faceCamera = true;
    [Tooltip("Tick if the character sprites face right by default.")]
    public bool spritesFaceRight = true;

    class Player
    {
        public GameObject go;
        public string name;
        public bool isHuman;
        public int tile;
        public int slot;
        public int skipTurns;
        public float feet;   // distance from the root down to the bottom of the sprite
        public int characterIndex;
        public int badTiles; // how many times this player landed on a bad tile
        public Animator animator;
        public SpriteRenderer sprite;
    }

    readonly List<Player> players = new List<Player>();
    int current;
    int rolledNumber;
    bool gameOver;
    float gameStartTime;
    bool started;
    bool waitingForRoll;          // true while the current player still has to roll (a clean save point)
    GameSave.Data turnSnapshot;   // state at the start of the current turn
    Coroutine messageRoutine;

    void Awake()
    {
        if (board == null) board = FindFirstObjectByType<BoardScript>();
        if (playerScript == null) playerScript = FindFirstObjectByType<PlayerScript>();
        if (dice == null) dice = FindFirstObjectByType<DiceRollScript>();
    }

    void OnEnable()
    {
        if (dice != null) dice.OnDiceLanded += HandleDiceLanded;
    }

    void OnDisable()
    {
        if (dice != null) dice.OnDiceLanded -= HandleDiceLanded;
    }

    IEnumerator Start()
    {
        if (board == null || playerScript == null || dice == null)
        {
            Debug.LogError("CircusGameScript: BoardScript, PlayerScript or DiceRollScript is missing in the scene.");
            yield break;
        }

        dice.canRoll = false;
        SetMessage("");

        // Wait for PlayerScript to spawn the characters.
        yield return null;
        while (playerScript.SpawnedPlayers.Count == 0) yield return null;

        GameSave.Data save = playerScript.LoadedSave;
        if (save != null && save.tileCount != board.TileCount) save = null;   // board changed, can't continue

        for (int i = 0; i < playerScript.SpawnedPlayers.Count; i++)
        {
            GameObject go = playerScript.SpawnedPlayers[i];
            NameScript ns = go.GetComponent<NameScript>();
            GameSave.SavedPlayer saved = save != null && i < save.players.Count ? save.players[i] : null;
            var p = new Player
            {
                go = go,
                name = ns != null ? ns.PlayerName : go.name,
                isHuman = i == 0,
                tile = saved != null ? Mathf.Clamp(saved.tile, 0, board.LastIndex) : 0,
                skipTurns = saved != null ? saved.skipTurns : 0,
                badTiles = saved != null ? saved.badTiles : 0,
                slot = i,
                characterIndex = i < playerScript.SpawnedCharacterIndices.Count ? playerScript.SpawnedCharacterIndices[i] : 0,
                animator = go.GetComponentInChildren<Animator>(),
                sprite = go.GetComponentInChildren<SpriteRenderer>(),
            };
            go.transform.localScale *= characterScale;
            if (faceCamera && Camera.main != null)
                go.transform.rotation = Quaternion.Euler(Camera.main.transform.eulerAngles.x, 0f, 0f);
            if (p.sprite != null) p.feet = go.transform.position.y - p.sprite.bounds.min.y;
            go.transform.position = StandPosition(p, p.tile);
            SetWalking(p, false);
            players.Add(p);
        }

        if (save != null)
        {
            current = Mathf.Clamp(save.currentPlayer, 0, players.Count - 1);
            gameStartTime = Time.time - save.elapsedSeconds;
            ShowMessage("Game continued!", 2f);
        }
        else
        {
            current = 0;                 // the human player always goes first
            gameStartTime = Time.time;   // scaled time, so time spent paused doesn't count
        }
        started = true;
        StartCoroutine(GameLoop());
    }

    void HandleDiceLanded(int number)
    {
        rolledNumber = number;
    }

    IEnumerator GameLoop()
    {
        while (!gameOver)
        {
            Player p = players[current];

            // Autosave at the start of every turn.
            turnSnapshot = CreateSnapshot();
            GameSave.Save(turnSnapshot);
            waitingForRoll = true;

            if (p.skipTurns > 0)
            {
                p.skipTurns--;
                ShowMessage(p.name + " skips this turn!", 1.5f);
                yield return new WaitForSeconds(1.5f);
                NextPlayer();
                continue;
            }

            bool botTurn = !p.isHuman && autoRollBots;
            SetTurn(botTurn ? p.name + "'s turn - rolling..." : "Your turn, " + p.name + "! Click the dice");

            // Wait for the dice roll.
            rolledNumber = 0;
            dice.canRoll = !botTurn;
            float botTimer = 0f;
            while (rolledNumber == 0)
            {
                if (botTurn && !dice.IsRolling)
                {
                    botTimer += Time.deltaTime;
                    if (botTimer >= botRollDelay)
                    {
                        botTimer = 0f;
                        dice.RollDice();
                    }
                }
                yield return null;
            }
            dice.canRoll = false;
            waitingForRoll = false;
            int roll = rolledNumber;

            ShowMessage(p.name + " rolled " + roll + "!", 1.2f);
            yield return new WaitForSeconds(0.5f);

            yield return Move(p, roll);

            bool extraRoll = false;
            if (p.tile == board.LastIndex)
            {
                Win(p);
                break;
            }

            yield return new WaitForSeconds(0.25f);
            yield return ApplyTile(p, result => extraRoll = result);

            if (p.tile == board.LastIndex)
            {
                Win(p);
                break;
            }

            yield return new WaitForSeconds(0.6f);
            if (!extraRoll) NextPlayer();
        }
    }

    // ---------- Saving ----------

    GameSave.Data CreateSnapshot()
    {
        var data = new GameSave.Data
        {
            currentPlayer = current,
            elapsedSeconds = Time.time - gameStartTime,
            tileCount = board.TileCount,
        };
        foreach (Player p in players)
        {
            data.players.Add(new GameSave.SavedPlayer
            {
                name = p.name,
                characterIndex = p.characterIndex,
                isHuman = p.isHuman,
                tile = p.tile,
                skipTurns = p.skipTurns,
                badTiles = p.badTiles,
            });
        }
        return data;
    }

    // Saves the game in progress. Returns false if there is nothing to save (not started / already won).
    // While waiting for a roll the exact current state is saved; in the middle of a move
    // the state from the start of this turn is used (with the up-to-date play time).
    public bool SaveProgress()
    {
        if (!started || gameOver || players.Count == 0) return false;
        GameSave.Data data = waitingForRoll || turnSnapshot == null ? CreateSnapshot() : turnSnapshot;
        data.elapsedSeconds = Time.time - gameStartTime;
        GameSave.Save(data);
        return true;
    }

    void OnApplicationQuit()
    {
        SaveProgress();
    }

    void NextPlayer()
    {
        current = (current + 1) % players.Count;
    }

    // Tile effect. After a +N / -N jump, the tile you land on also counts if it is Roll Again or Skip
    // (allowJump = false there, so a second jump can't happen and +2 / -2 tiles can't loop forever).
    IEnumerator ApplyTile(Player p, System.Action<bool> extraRoll, bool allowJump = true)
    {
        TileScript tile = board.GetTile(p.tile);
        extraRoll(false);
        bool jumps = tile.type == TileType.Forward || tile.type == TileType.Back;
        if (jumps && !allowJump) yield break;
        if (tile.IsBad) p.badTiles++;

        switch (tile.type)
        {
            case TileType.Forward:
                ShowMessage("Lucky! " + p.name + " jumps forward " + tile.amount, 1.8f);
                yield return new WaitForSeconds(0.6f);
                yield return Move(p, tile.amount);
                yield return LandingAfterJump(p, extraRoll);
                break;

            case TileType.Back:
                ShowMessage("Oh no! " + p.name + " falls back " + tile.amount, 1.8f);
                yield return new WaitForSeconds(0.6f);
                yield return Move(p, -tile.amount);
                yield return LandingAfterJump(p, extraRoll);
                break;

            case TileType.ExtraRoll:
                ShowMessage(p.name + " rolls again!", 1.8f);
                extraRoll(true);
                break;

            case TileType.SkipTurn:
                ShowMessage(p.name + " will skip the next turn!", 1.8f);
                p.skipTurns = 1;
                break;
        }
    }

    // The tile reached by a jump: Roll Again / Skip still work (the finish is checked by the game loop).
    IEnumerator LandingAfterJump(Player p, System.Action<bool> extraRoll)
    {
        TileType landed = board.GetTile(p.tile).type;
        if (landed != TileType.ExtraRoll && landed != TileType.SkipTurn) yield break;
        yield return new WaitForSeconds(0.6f);
        yield return ApplyTile(p, extraRoll, false);
    }

    // Moves a character by "steps" tiles (negative = backwards), walking tile by tile.
    // Moving forward past the finish bounces back: the leftover steps are walked backwards,
    // so the finish has to be reached with the exact number.
    IEnumerator Move(Player p, int steps)
    {
        int dir = steps > 0 ? 1 : -1;
        bool bounced = false;
        SetWalking(p, true);
        for (int i = 0; i < Mathf.Abs(steps); i++)
        {
            int next = p.tile + dir;
            if (next > board.LastIndex)
            {
                dir = -1;   // reached the finish with steps left: turn around
                next = p.tile + dir;
                if (!bounced) ShowMessage("Too far! " + p.name + " walks back " + (Mathf.Abs(steps) - i), 1.8f);
                bounced = true;
            }
            if (next < 0) break;   // can't go behind the start
            yield return WalkTo(p, next);
        }
        SetWalking(p, false);
    }

    // Walks (with the walking animation) to the next tile, facing the direction of travel.
    IEnumerator WalkTo(Player p, int targetTile)
    {
        Vector3 from = p.go.transform.position;
        Vector3 to = StandPosition(p, targetTile);
        Face(p, from, to);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / walkDurationPerTile;
            p.go.transform.position = Vector3.Lerp(from, to, Mathf.Clamp01(t));
            yield return null;
        }
        p.go.transform.position = to;
        p.tile = targetTile;
    }

    // A jump on the spot (winner's celebration).
    IEnumerator JumpInPlace(Player p)
    {
        Vector3 basePos = p.go.transform.position;
        Vector3 baseScale = p.go.transform.localScale;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / jumpDuration;
            float k = Mathf.Clamp01(t);
            p.go.transform.position = basePos + Vector3.up * Mathf.Sin(k * Mathf.PI) * jumpHeight;
            yield return null;
        }
        p.go.transform.position = basePos;

        // Small squash on landing.
        float squash = 0f;
        while (squash < 1f)
        {
            squash += Time.deltaTime / 0.12f;
            float s = Mathf.Sin(Mathf.Clamp01(squash) * Mathf.PI) * 0.15f;
            p.go.transform.localScale = new Vector3(baseScale.x * (1f + s), baseScale.y * (1f - s), baseScale.z);
            yield return null;
        }
        p.go.transform.localScale = baseScale;
    }

    void Win(Player p)
    {
        gameOver = true;
        GameSave.Delete();   // finished games can't be continued
        dice.canRoll = false;
        float seconds = Time.time - gameStartTime;
        int score = LeaderboardData.CalculateScore(seconds, p.badTiles);
        int rank = LeaderboardData.Add(p.name, p.characterIndex, seconds, p.badTiles);

        string winnerLine = p.isHuman ? "You win, " + p.name + "!" : p.name + " wins!";
        SetTurn(winnerLine);
        ShowMessage("", 0f);
        PlayerPrefs.SetString("LastWinner", p.name);

        // No pause menu once the game is over - the Game Over screen has its own buttons.
        PauseGameScript pause = FindFirstObjectByType<PauseGameScript>();
        if (pause != null) pause.enabled = false;

        string result = "Score: " + score + " P\nTime: " + LeaderboardData.FormatTime(seconds) + "   Bad tiles: " + p.badTiles;
        if (rank > 0) result += "\n#" + rank + " on the leaderboard!";

        PlayVictorySound();
        StartCoroutine(VictoryDance(p));
        StartCoroutine(LosersDie(p));
        StartCoroutine(ShowGameOver(winnerLine, result));
    }

    void PlayVictorySound()
    {
        if (MusicPlaylist.Instance != null) MusicPlaylist.Instance.Stop();   // starts again in the next scene
        if (victoryClip == null) return;
        if (victorySource == null) victorySource = gameObject.AddComponent<AudioSource>();
        victorySource.loop = false;
        victorySource.playOnAwake = false;
        victorySource.volume = GameSettings.SfxVolume;
        victorySource.PlayOneShot(victoryClip);
    }

    IEnumerator ShowGameOver(string winnerLine, string result)
    {
        yield return new WaitForSeconds(gameOverDelay);   // let the winner celebrate first
        if (gameOverWinnerText != null) gameOverWinnerText.text = winnerLine;
        if (gameOverScoreText != null) gameOverScoreText.text = result;
        if (gameOverScreen != null) gameOverScreen.SetActive(true);
    }

    IEnumerator VictoryDance(Player p)
    {
        while (true)
        {
            yield return JumpInPlace(p);
            yield return new WaitForSeconds(0.3f);
        }
    }

    // Everybody who lost plays their dying animation in the background.
    IEnumerator LosersDie(Player winner)
    {
        foreach (Player p in players)
        {
            if (p == winner || p.animator == null) continue;
            yield return new WaitForSeconds(Random.Range(0.1f, 0.4f));   // not all at the same moment
            SetWalking(p, false);
            if (HasParameter(p.animator, "die", AnimatorControllerParameterType.Trigger))
                p.animator.SetTrigger("die");
        }
    }

    Vector3 StandPosition(Player p, int tile)
    {
        return board.GetStandPosition(tile, p.slot) + Vector3.up * (p.feet + standOffsetY);
    }

    // Faces the character left / right according to how the movement looks on screen,
    // so walking up the side columns and walking backwards also turn the character.
    void Face(Player p, Vector3 from, Vector3 to)
    {
        if (p.sprite == null) return;
        float dx = to.x - from.x;
        Camera cam = Camera.main;
        if (cam != null) dx = cam.WorldToScreenPoint(to).x - cam.WorldToScreenPoint(from).x;
        if (Mathf.Abs(dx) < 1f) return;   // straight towards / away from the camera: keep the current facing
        bool movingRight = dx > 0f;
        p.sprite.flipX = spritesFaceRight ? !movingRight : movingRight;
    }

    static bool HasParameter(Animator a, string name, AnimatorControllerParameterType type)
    {
        foreach (AnimatorControllerParameter cp in a.parameters)
            if (cp.name == name && cp.type == type) return true;
        return false;
    }

    void SetWalking(Player p, bool walking)
    {
        if (p.animator == null) return;
        SetBoolIfExists(p.animator, "walk", walking);
        SetBoolIfExists(p.animator, "idle", !walking);
    }

    static void SetBoolIfExists(Animator a, string param, bool value)
    {
        foreach (AnimatorControllerParameter cp in a.parameters)
        {
            if (cp.name == param && cp.type == AnimatorControllerParameterType.Bool)
            {
                a.SetBool(param, value);
                return;
            }
        }
    }

    // ---------- UI ----------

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
