using UnityEngine;

public class DiceRollScript : MonoBehaviour
{
    Rigidbody rb;
    Vector3 pos;
    [SerializeField] float maxRandforce, startRollingForce;
    float forceX, forceY, forceZ;
    public string diceFaceNumb;
    public bool isLanded = false;
    public bool firstThrow = false;

    [Tooltip("Whether the player may roll the dice with the mouse (toggled by the game logic).")]
    public bool canRoll = true;

    // Fired when the dice has stopped after a roll. Parameter = rolled number.
    public event System.Action<int> OnDiceLanded;

    bool rolling;
    float rollStartTime;
    float stillTime;
    CursorScript cursor;
    public bool IsRolling => rolling;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        cursor = FindFirstObjectByType<CursorScript>();
        pos = transform.position;
        transform.rotation = new Quaternion(Random.Range(0, 360), Random.Range(0, 360), Random.Range(0, 360), 0);
    }

    // Update is called once per frame
    void Update()
    {
        if (rb == null) return;

        // Roll finished - report the result.
        if (rolling && isLanded && Time.time - rollStartTime > 0.5f)
        {
            rolling = false;
            if (int.TryParse(diceFaceNumb, out int number))
                OnDiceLanded?.Invoke(number);
        }

        // Safety net: the dice escaped the table and is falling - put it back and roll again.
        if (rolling && transform.position.y < pos.y - 5f)
        {
            Debug.Log("Dice fell off the table - rolling again.");
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            transform.position = pos;
            rolling = false;
            RollDice();
            return;
        }

        // Safety net: the dice is still but no face was read
        // (landed on an edge, fell off the board, ...) - roll again.
        if (rolling && !isLanded && Time.time - rollStartTime > 1f)
        {
            if (rb.linearVelocity.sqrMagnitude < 0.0001f && rb.angularVelocity.sqrMagnitude < 0.0001f)
            {
                stillTime += Time.deltaTime;
                if (stillTime > 1.5f)
                {
                    Debug.Log("Dice stopped without a result - rolling again.");
                    rolling = false;
                    if (transform.position.y < pos.y - 3f || Vector3.Distance(transform.position, pos) > 8f)
                        transform.position = pos;   // fell off the board - back to the start
                    RollDice();
                }
            }
            else stillTime = 0f;
        }

        if (!canRoll || rolling) return;

        if (Input.GetMouseButtonDown(0) && (isLanded || !firstThrow))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
            {
                if (hit.collider != null && hit.collider.gameObject == this.gameObject)
                {
                    RollDice();
                }
            }
        }
    }

    // "Prop" cursor while hovering the dice when it can be rolled (same as the dice in the main menu).
    void OnMouseEnter()
    {
        if (canRoll && !rolling && enabled && cursor != null) cursor.OnPropCursor();
    }

    void OnMouseExit()
    {
        if (cursor != null) cursor.DefaultCursor();
    }

    public void RollDice()
    {
        if (rolling) return;
        if (cursor != null) cursor.DefaultCursor();
        firstThrow = true;
        isLanded = false;
        rolling = true;
        rollStartTime = Time.time;
        stillTime = 0f;

        rb.isKinematic = false;
        forceX = Random.Range(0, maxRandforce);
        forceY = Random.Range(0, maxRandforce);
        forceZ = Random.Range(0, maxRandforce);
        rb.AddForce(Vector3.up * Random.Range(800, startRollingForce));
        rb.AddTorque(forceX, forceY, forceZ);
    }

    public void ResetDice()
    {
        rb.isKinematic = true;
        firstThrow = false;
        isLanded = false;
        rolling = false;
        transform.position = pos;
    }
}
