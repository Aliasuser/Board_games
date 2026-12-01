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

    [Tooltip("Vai spēlētājs drīkst ar peli uzmest kauliņu (spēles loģika to ieslēdz/izslēdz).")]
    public bool canRoll = true;

    // Izsauc, kad kauliņš pēc metiena ir apstājies. Parametrs - uzmestais skaitlis.
    public event System.Action<int> OnDiceLanded;

    bool rolling;
    float rollStartTime;
    float stillTime;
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
        pos = transform.position;
        transform.rotation = new Quaternion(Random.Range(0, 360), Random.Range(0, 360), Random.Range(0, 360), 0);
    }

    // Update is called once per frame
    void Update()
    {
        if (rb == null) return;

        // Metiens beidzies - paziņo rezultātu.
        if (rolling && isLanded && Time.time - rollStartTime > 0.5f)
        {
            rolling = false;
            if (int.TryParse(diceFaceNumb, out int number))
                OnDiceLanded?.Invoke(number);
        }

        // Drošības tīkls: kauliņš stāv uz vietas, bet neviena puse nav nolasīta
        // (uzkrita uz šķautnes, nokrita no galda u.c.) - metam vēlreiz.
        if (rolling && !isLanded && Time.time - rollStartTime > 1f)
        {
            if (rb.linearVelocity.sqrMagnitude < 0.0001f && rb.angularVelocity.sqrMagnitude < 0.0001f)
            {
                stillTime += Time.deltaTime;
                if (stillTime > 1.5f)
                {
                    Debug.Log("Kauliņš apstājās bez rezultāta - metam vēlreiz.");
                    rolling = false;
                    if (transform.position.y < pos.y - 3f || Vector3.Distance(transform.position, pos) > 8f)
                        transform.position = pos;   // nokrita no galda - atpakaļ sākumā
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

    public void RollDice()
    {
        if (rolling) return;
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
