using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Cirka galda spēles loģika: gājieni pēc kārtas, kauliņa metiens,
// tēli lec pa lauciņiem, "labie" un "kaitējošie" lauciņi.
public class CircusGameScript : MonoBehaviour
{
    [Header("Atsauces (ja tukšas, atrod pašas)")]
    public BoardScript board;
    public PlayerScript playerScript;
    public DiceRollScript dice;
    public Canvas canvas;

    [Header("Gājieni")]
    [Tooltip("Pretinieki (visi, izņemot pirmo spēlētāju) met kauliņu paši.")]
    public bool autoRollBots = true;
    public float botRollDelay = 1.2f;

    [Header("Lēkšana")]
    public float hopDuration = 0.35f;
    public float hopHeight = 0.8f;
    public float pauseBetweenHops = 0.08f;
    [Tooltip("Cik augstu virs lauciņa virsmas atrodas tēla saknes objekts.")]
    public float standOffsetY = 0.1f;
    [Tooltip("Ieliec ķeksi, ja tēlu spraiti sākotnēji skatās pa labi.")]
    public bool spritesFaceRight = true;

    [Header("Kamera")]
    public bool positionCamera = true;
    public Vector3 cameraPosition = new Vector3(0f, 14f, -14f);
    public Vector3 cameraLookAt = new Vector3(0f, 0f, 0.8f);

    class Player
    {
        public GameObject go;
        public string name;
        public bool isHuman;
        public int tile;
        public int slot;
        public int skipTurns;
        public Animator animator;
        public SpriteRenderer sprite;
    }

    readonly List<Player> players = new List<Player>();
    int current;
    int rolledNumber;
    bool gameOver;
    TextMeshProUGUI turnText;
    TextMeshProUGUI messageText;
    Coroutine messageRoutine;

    void Awake()
    {
        if (board == null) board = FindFirstObjectByType<BoardScript>();
        if (playerScript == null) playerScript = FindFirstObjectByType<PlayerScript>();
        if (dice == null) dice = FindFirstObjectByType<DiceRollScript>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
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
            Debug.LogError("CircusGameScript: scēnā trūkst BoardScript, PlayerScript vai DiceRollScript.");
            yield break;
        }

        if (positionCamera && Camera.main != null)
        {
            Camera.main.transform.position = cameraPosition;
            Camera.main.transform.LookAt(cameraLookAt);
        }

        CreateUI();
        dice.canRoll = false;

        // Pagaidām, kamēr PlayerScript uzspawno tēlus.
        yield return null;
        while (playerScript.SpawnedPlayers.Count == 0) yield return null;

        for (int i = 0; i < playerScript.SpawnedPlayers.Count; i++)
        {
            GameObject go = playerScript.SpawnedPlayers[i];
            NameScript ns = go.GetComponent<NameScript>();
            var p = new Player
            {
                go = go,
                name = ns != null ? ns.PlayerName : go.name,
                isHuman = i == 0,
                tile = 0,
                slot = i,
                animator = go.GetComponentInChildren<Animator>(),
                sprite = go.GetComponentInChildren<SpriteRenderer>(),
            };
            go.transform.position = StandPosition(p, 0);
            SetWalking(p, false);
            players.Add(p);
        }

        StartCoroutine(GameLoop());
    }

    void HandleDiceLanded(int number)
    {
        rolledNumber = number;
    }

    IEnumerator GameLoop()
    {
        current = 0;
        while (!gameOver)
        {
            Player p = players[current];

            if (p.skipTurns > 0)
            {
                p.skipTurns--;
                ShowMessage(p.name + " izlaiž gājienu!", 1.5f);
                yield return new WaitForSeconds(1.5f);
                NextPlayer();
                continue;
            }

            bool botTurn = !p.isHuman && autoRollBots;
            SetTurnText("Gājiens: " + p.name + (botTurn ? "" : "  -  uzspied uz kauliņa!"));

            // Gaida kauliņa metienu.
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
            int roll = rolledNumber;

            ShowMessage(p.name + " uzmeta " + roll + "!", 1.2f);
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

    void NextPlayer()
    {
        current = (current + 1) % players.Count;
    }

    // Lauciņa efekts. Efekti neķēdējas: ja pēc +2 nonāk uz cita īpaša lauciņa, tas nostrādā tikai nākamreiz.
    IEnumerator ApplyTile(Player p, System.Action<bool> extraRoll)
    {
        TileDef tile = board.GetTile(p.tile);
        extraRoll(false);

        switch (tile.type)
        {
            case TileType.Forward:
                ShowMessage("Labais lauciņš! " + p.name + " lec +" + tile.amount, 1.8f);
                yield return new WaitForSeconds(0.6f);
                yield return Move(p, tile.amount);
                break;

            case TileType.Back:
                ShowMessage("Ak nē! " + p.name + " krīt atpakaļ -" + tile.amount, 1.8f);
                yield return new WaitForSeconds(0.6f);
                yield return Move(p, -tile.amount);
                break;

            case TileType.ExtraRoll:
                ShowMessage(p.name + " met vēlreiz!", 1.8f);
                extraRoll(true);
                break;

            case TileType.SkipTurn:
                ShowMessage(p.name + " izlaidīs nākamo gājienu!", 1.8f);
                p.skipTurns = 1;
                break;
        }
    }

    // Pārvieto tēlu par "steps" lauciņiem (negatīvs - atpakaļ), lecot pa vienam.
    IEnumerator Move(Player p, int steps)
    {
        int dir = steps > 0 ? 1 : -1;
        SetWalking(p, true);
        for (int i = 0; i < Mathf.Abs(steps); i++)
        {
            int next = p.tile + dir;
            if (next < 0 || next > board.LastIndex) break;   // finišā apstājas
            yield return Hop(p, next);
            if (pauseBetweenHops > 0f) yield return new WaitForSeconds(pauseBetweenHops);
        }
        SetWalking(p, false);
    }

    IEnumerator Hop(Player p, int targetTile)
    {
        Vector3 from = p.go.transform.position;
        Vector3 to = StandPosition(p, targetTile);
        Face(p, to.x - from.x);

        Vector3 baseScale = p.go.transform.localScale;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / hopDuration;
            float k = Mathf.Clamp01(t);
            Vector3 pos = Vector3.Lerp(from, to, k);
            pos.y += Mathf.Sin(k * Mathf.PI) * hopHeight;
            p.go.transform.position = pos;
            yield return null;
        }
        p.go.transform.position = to;
        p.tile = targetTile;

        // Neliels "saplakums" piezemējoties.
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
        dice.canRoll = false;
        SetTurnText(p.name + " uzvarēja!");
        ShowMessage("Spied Esc, lai izietu uz izvēlni", 0f);
        PlayerPrefs.SetString("LastWinner", p.name);
        StartCoroutine(VictoryDance(p));
    }

    IEnumerator VictoryDance(Player p)
    {
        while (true)
        {
            SetWalking(p, true);
            yield return Hop(p, p.tile);
            SetWalking(p, false);
            yield return new WaitForSeconds(0.3f);
        }
    }

    Vector3 StandPosition(Player p, int tile)
    {
        return board.GetStandPosition(tile, p.slot) + Vector3.up * standOffsetY;
    }

    void Face(Player p, float dx)
    {
        if (p.sprite == null || Mathf.Abs(dx) < 0.05f) return;
        bool movingRight = dx > 0f;
        p.sprite.flipX = spritesFaceRight ? !movingRight : movingRight;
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

    void CreateUI()
    {
        if (canvas == null) return;
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Bangers SDF");
        turnText = CreateText("TurnText", font, 52, new Vector2(0f, -20f));
        messageText = CreateText("MessageText", font, 40, new Vector2(0f, -85f));
        messageText.color = new Color(1f, 0.9f, 0.3f);
        messageText.text = "";
    }

    TextMeshProUGUI CreateText(string objName, TMP_FontAsset font, float size, Vector2 anchoredPos)
    {
        var go = new GameObject(objName, typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        go.transform.SetSiblingIndex(0);   // zem pauzes ekrāna un fade pārklājuma
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(1100f, 70f);

        var text = go.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.outlineWidth = 0.25f;
        text.outlineColor = new Color32(0, 0, 0, 255);
        text.raycastTarget = false;
        return text;
    }

    void SetTurnText(string msg)
    {
        if (turnText != null) turnText.text = msg;
    }

    void ShowMessage(string msg, float duration)
    {
        if (messageText == null) return;
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageText.text = msg;
        if (duration > 0f) messageRoutine = StartCoroutine(ClearMessage(duration));
    }

    IEnumerator ClearMessage(float duration)
    {
        yield return new WaitForSeconds(duration);
        messageText.text = "";
    }
}
