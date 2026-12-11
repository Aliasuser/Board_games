using System.Collections;
using UnityEngine;

// One checkers piece on the board: a disc from Board Game Essentials with the player's
// character standing on it. All the piece animations live here: walking, jumping over a piece,
// being pushed backwards, dying, becoming a king, being selected, frozen and celebrating.
public class CheckersPieceView : MonoBehaviour
{
    public int Id { get; private set; }
    public Side Side { get; private set; }
    public bool IsKing { get; private set; }

    Transform disc;
    Transform kingDisc;
    Transform character;
    Animator animator;
    SpriteRenderer sprite;
    Renderer[] discRenderers;
    float discHeight;
    float feet;
    Vector3 characterBase;
    bool selected;
    bool spritesFaceRight;
    Color spriteColor = Color.white;

    public void Init(int id, Side side, GameObject discPrefab, Material discMaterial, Material kingMaterial,
                     GameObject characterPrefab, float discScale, float characterScale, bool faceRight, Camera cam)
    {
        Id = id;
        Side = side;
        spritesFaceRight = faceRight;
        name = (side == Side.White ? "White_" : "Black_") + id;

        disc = Instantiate(discPrefab, transform).transform;
        disc.name = "Disc";
        disc.localPosition = Vector3.zero;
        disc.localScale = discPrefab.transform.localScale * discScale;
        foreach (Renderer r in disc.GetComponentsInChildren<Renderer>()) r.sharedMaterial = discMaterial;
        foreach (Collider c in disc.GetComponentsInChildren<Collider>()) Destroy(c);
        Bounds b = disc.GetComponentInChildren<Renderer>().bounds;
        discHeight = b.max.y - transform.position.y;

        // The king disc sits on top of the normal one; hidden until the piece is crowned.
        kingDisc = Instantiate(discPrefab, transform).transform;
        kingDisc.name = "KingDisc";
        kingDisc.localScale = discPrefab.transform.localScale * discScale * 0.85f;
        kingDisc.localPosition = Vector3.up * discHeight;
        foreach (Renderer r in kingDisc.GetComponentsInChildren<Renderer>()) r.sharedMaterial = kingMaterial;
        foreach (Collider c in kingDisc.GetComponentsInChildren<Collider>()) Destroy(c);
        kingDisc.gameObject.SetActive(false);
        discRenderers = GetComponentsInChildren<Renderer>(true);

        character = Instantiate(characterPrefab, transform).transform;
        character.name = "Character";
        character.localScale = characterPrefab.transform.localScale * characterScale;
        Transform nameField = character.Find("NameField");
        if (nameField != null) nameField.gameObject.SetActive(false);   // 24 names would cover the board
        if (cam != null) character.rotation = Quaternion.Euler(cam.transform.eulerAngles.x, 0f, 0f);
        animator = character.GetComponentInChildren<Animator>();
        sprite = character.GetComponentInChildren<SpriteRenderer>();
        character.localPosition = Vector3.zero;
        if (sprite != null) feet = character.position.y - sprite.bounds.min.y;
        PlaceCharacter();
        SetWalking(false);

        // Both armies look towards each other at the start.
        FaceRight(side == Side.White);
    }

    void PlaceCharacter()
    {
        float top = IsKing ? discHeight * 1.85f : discHeight;
        characterBase = new Vector3(0f, top + feet, 0f);
        character.localPosition = characterBase;
    }

    void Update()
    {
        // The selected piece bobs up and down.
        if (character == null) return;
        Vector3 target = characterBase + (selected ? Vector3.up * (0.12f + Mathf.Sin(Time.time * 8f) * 0.08f) : Vector3.zero);
        character.localPosition = Vector3.Lerp(character.localPosition, target, Time.deltaTime * 14f);
    }

    // ---------- State ----------

    public void SetSelected(bool value)
    {
        selected = value;
    }

    public void SetFrozen(bool frozen)
    {
        spriteColor = frozen ? new Color(0.55f, 0.8f, 1f, 1f) : Color.white;
        if (sprite != null) sprite.color = spriteColor;
    }

    public void SetKingInstant()
    {
        IsKing = true;
        kingDisc.gameObject.SetActive(true);
        PlaceCharacter();
    }

    void SetWalking(bool walking)
    {
        if (animator == null) return;
        SetBool("walk", walking);
        SetBool("idle", !walking);
    }

    void SetBool(string param, bool value)
    {
        foreach (AnimatorControllerParameter p in animator.parameters)
            if (p.name == param && p.type == AnimatorControllerParameterType.Bool) { animator.SetBool(param, value); return; }
    }

    void FaceRight(bool right)
    {
        if (sprite != null) sprite.flipX = spritesFaceRight ? !right : right;
    }

    // Faces the direction of travel as seen on screen. backwards = look the other way (walking backwards).
    void Face(Vector3 from, Vector3 to, bool backwards = false)
    {
        Camera cam = Camera.main;
        float dx = cam != null ? cam.WorldToScreenPoint(to).x - cam.WorldToScreenPoint(from).x : to.x - from.x;
        if (Mathf.Abs(dx) < 0.5f) return;
        bool right = dx > 0f;
        FaceRight(backwards ? !right : right);
    }

    // ---------- Animations ----------

    // Normal move: walks to the square (kings may walk several squares).
    public IEnumerator WalkTo(Vector3 target, float secondsPerSquare, float squareSize)
    {
        Vector3 from = transform.position;
        Face(from, target);
        SetWalking(true);
        float duration = Mathf.Max(0.2f, Vector3.Distance(from, target) / (squareSize * 1.414f) * secondsPerSquare);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            transform.position = Vector3.Lerp(from, target, k) + Vector3.up * Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * 0.05f;
            yield return null;
        }
        transform.position = target;
        SetWalking(false);
    }

    // Capture: a big jump over the captured piece with a squash on landing.
    public IEnumerator JumpTo(Vector3 target, float duration, float height)
    {
        Vector3 from = transform.position;
        Face(from, target);
        SetWalking(false);

        yield return Squash(0.1f, 0.18f);   // crouch before the jump
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float k = Mathf.Clamp01(t);
            transform.position = Vector3.Lerp(from, target, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * height;
            yield return null;
        }
        transform.position = target;
        yield return Squash(0.14f, 0.22f);
    }

    // Trap: shakes, then walks backwards (still looking forward) one square towards its own side.
    public IEnumerator PushBack(Vector3 target, float duration)
    {
        Vector3 from = transform.position;
        yield return Shake(0.35f, 0.06f);
        Face(from, target, true);
        SetWalking(true);
        if (animator != null) animator.speed = 0.8f;   // careful, slower steps backwards
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            transform.position = Vector3.Lerp(from, target, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)));
            yield return null;
        }
        transform.position = target;
        if (animator != null) animator.speed = 1f;
        SetWalking(false);
    }

    // Becoming a king: hop, the crown disc pops in under the character.
    public IEnumerator Promote()
    {
        IsKing = true;
        yield return Hop(0.35f, 0.7f);
        kingDisc.gameObject.SetActive(true);
        Vector3 full = kingDisc.localScale;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.3f;
            float k = Mathf.Clamp01(t);
            kingDisc.localScale = full * (k + Mathf.Sin(k * Mathf.PI) * 0.3f);
            characterBase = new Vector3(0f, Mathf.Lerp(discHeight, discHeight * 1.85f, k) + feet, 0f);
            yield return null;
        }
        kingDisc.localScale = full;
        PlaceCharacter();
    }

    // Captured: plays the dying animation, then the piece sinks into the board and disappears.
    public IEnumerator Die()
    {
        selected = false;
        SetWalking(false);
        if (animator != null)
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.name == "die" && p.type == AnimatorControllerParameterType.Trigger) animator.SetTrigger("die");
        yield return new WaitForSeconds(0.9f);

        Vector3 start = transform.localScale;
        Vector3 startPos = transform.position;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.45f;
            float k = Mathf.Clamp01(t);
            transform.localScale = Vector3.Lerp(start, new Vector3(start.x * 1.2f, 0.01f, start.z * 1.2f), k);
            transform.position = startPos + Vector3.down * 0.05f * k;
            if (sprite != null) sprite.color = new Color(spriteColor.r, spriteColor.g, spriteColor.b, 1f - k);
            yield return null;
        }
        Destroy(gameObject);
    }

    // Losing side at the end of the game: just the dying animation, the piece stays.
    public void PlayDefeat()
    {
        selected = false;
        SetWalking(false);
        if (animator != null)
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.name == "die" && p.type == AnimatorControllerParameterType.Trigger) animator.SetTrigger("die");
    }

    public IEnumerator Celebrate()
    {
        yield return new WaitForSeconds(Random.Range(0f, 0.5f));
        while (true)
        {
            yield return Hop(0.35f, 0.6f);
            yield return new WaitForSeconds(Random.Range(0.2f, 0.6f));
        }
    }

    public IEnumerator Hop(float duration, float height)
    {
        Vector3 basePos = transform.position;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            transform.position = basePos + Vector3.up * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * height;
            yield return null;
        }
        transform.position = basePos;
        yield return Squash(0.12f, 0.15f);
    }

    IEnumerator Squash(float duration, float amount)
    {
        Vector3 baseScale = Vector3.one;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float s = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * amount;
            transform.localScale = new Vector3(baseScale.x * (1f + s), baseScale.y * (1f - s), baseScale.z * (1f + s));
            yield return null;
        }
        transform.localScale = baseScale;
    }

    IEnumerator Shake(float duration, float strength)
    {
        Vector3 basePos = transform.position;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            transform.position = basePos + new Vector3(Mathf.Sin(t * 60f) * strength, 0f, 0f);
            yield return null;
        }
        transform.position = basePos;
    }
}
