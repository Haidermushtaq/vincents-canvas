using System.Collections;
using UnityEngine;

// One puzzle piece. Knows where it belongs, draws its own shadow and glow,
// and animates moving, rotating, popping and locking.
// The PuzzleBoard decides WHEN these things happen; the piece only does them.
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class PuzzlePiece : MonoBehaviour
{
    static readonly Vector3 ShadowOffset = new Vector3(0.08f, -0.1f, 0f);
    static readonly Color DimColor = new Color(0.72f, 0.72f, 0.72f, 1f);
    static readonly Color GlowColor = new Color(1f, 0.82f, 0.3f, 1f);

    public int Id { get; private set; }               // row * gridSize + col
    public int Row { get; private set; }
    public int Col { get; private set; }
    public Vector3 CorrectPosition { get; private set; }
    public bool IsEdge { get; private set; }
    public bool IsLocked { get; private set; }
    public bool IsHeld { get; private set; }
    public int RotationSteps { get; private set; }    // 0..3, each step is 90 degrees. 0 = upright (correct)
    public Vector2 Size { get; private set; }         // world size of the piece
    public Vector3 RestPosition { get; private set; } // where the piece sits when nobody holds it
    public int SortingOrder { get; private set; }
    public Sprite Sprite => sr.sprite;

    SpriteRenderer sr, shadow, glow;
    bool dimmed, glowing, selected;

    public bool IsSelected => selected;
    Coroutine moveCo, rotateCo, tintCo, scaleCo, rimCo;

    Color BaseColor => dimmed ? DimColor : Color.white;

    public void Init(Sprite sprite, int id, int row, int col, Vector3 correctPosition, bool isEdge)
    {
        sr = GetComponent<SpriteRenderer>();
        sr.sprite = sprite;

        Id = id;
        Row = row;
        Col = col;
        CorrectPosition = correctPosition;
        IsEdge = isEdge;
        Size = sprite.bounds.size;
        name = $"Piece_r{row}_c{col}";

        var box = GetComponent<BoxCollider2D>();
        box.size = Size;
        box.offset = Vector2.zero;

        // Glow: a soft gold rim behind the piece (Level 1 edge pieces, lock flash, hints)
        glow = FxUtil.MakeQuad("Glow", transform, Vector3.zero, Size * 1.12f, new Color(GlowColor.r, GlowColor.g, GlowColor.b, 0f), 0);
        glow.enabled = false;

        // Shadow: a dark copy of the sprite, only shown while the piece is held
        shadow = FxUtil.MakeSprite("Shadow", transform, sprite, new Color(0f, 0f, 0f, 0.35f), 0);
        shadow.enabled = false;

        SetSortingOrder(0);
    }

    void LateUpdate()
    {
        // Keep the shadow offset in world space so it always falls down-right, even when rotated
        if (shadow.enabled)
            shadow.transform.position = transform.position + ShadowOffset;

        if (rimCo == null)
        {
            if (selected)
            {
                // the piece you clicked: a bright white outline
                glow.enabled = true;
                glow.color = new Color(1f, 1f, 1f, 0.75f + 0.2f * Mathf.Sin(Time.time * 6f));
            }
            else if (glowing)
            {
                glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, 0.30f + 0.18f * Mathf.Sin(Time.time * 3f));
            }
        }
    }

    // ---------- Drawing order ----------

    // Each piece uses 3 sorting slots: glow, shadow, sprite
    public void SetSortingOrder(int logicalOrder)
    {
        SortingOrder = logicalOrder;
        int b = logicalOrder * 3;
        glow.sortingOrder = b;
        shadow.sortingOrder = b + 1;
        sr.sortingOrder = b + 2;
    }

    // ---------- Hit test ----------

    public bool Contains(Vector3 worldPoint)
    {
        Vector3 local = transform.InverseTransformPoint(worldPoint);
        return Mathf.Abs(local.x) <= Size.x * 0.5f && Mathf.Abs(local.y) <= Size.y * 0.5f;
    }

    // ---------- States ----------

    public void SetHeld(bool held)
    {
        IsHeld = held;
        shadow.enabled = held;
        if (held) StopMove();
        ScaleTo(held ? 1.06f : 1f, 0.08f);
    }

    public void SetDimmed(bool on)
    {
        dimmed = on;
        if (tintCo == null) sr.color = BaseColor;
    }

    public void SetGlow(bool on)
    {
        glowing = on && !IsLocked;
        if (rimCo == null) glow.enabled = glowing || selected;
    }

    // The selected piece is the one that R, right-click, the wheel and the Rotate button turn
    public void SetSelected(bool on)
    {
        selected = on && !IsLocked;
        if (rimCo != null) return;
        glow.enabled = glowing || selected;
        if (!selected && glowing)
            glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, 0.3f);
    }

    public void Lock(bool instant = false)
    {
        StopAllCoroutines();
        moveCo = rotateCo = tintCo = scaleCo = rimCo = null;

        IsLocked = true;
        IsHeld = false;
        RotationSteps = 0;
        transform.SetPositionAndRotation(CorrectPosition, Quaternion.identity);
        transform.localScale = Vector3.one;
        RestPosition = CorrectPosition;

        shadow.enabled = false;
        glowing = false;
        selected = false;
        glow.enabled = false;
        dimmed = false;
        sr.color = Color.white;
        GetComponent<BoxCollider2D>().enabled = false;

        if (!instant)
        {
            Pop(0.12f, 0.25f);
            RimFlash(0.9f, 0.45f);
        }
    }

    // ---------- Movement ----------

    public void PlaceAt(Vector3 position)
    {
        StopMove();
        position.z = 0f;
        transform.position = position;
        RestPosition = position;
    }

    public void MoveTo(Vector3 target, float duration, bool overshoot = false)
    {
        StopMove();
        target.z = 0f;
        RestPosition = target;
        moveCo = StartCoroutine(MoveRoutine(target, duration, overshoot));
    }

    void StopMove()
    {
        if (moveCo != null) StopCoroutine(moveCo);
        moveCo = null;
    }

    IEnumerator MoveRoutine(Vector3 target, float duration, bool overshoot)
    {
        Vector3 start = transform.position;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float k = Mathf.Clamp01(t);
            float e = overshoot ? EaseOutBack(k) : EaseOutCubic(k);
            transform.position = Vector3.LerpUnclamped(start, target, e);
            yield return null;
        }
        transform.position = target;
        moveCo = null;
    }

    // ---------- Rotation ----------

    // +1 = 90 degrees counter-clockwise, -1 = 90 degrees clockwise
    public void RotateBy(int steps, float duration = 0.12f)
    {
        RotationSteps = Mod4(RotationSteps + steps);
        if (rotateCo != null) StopCoroutine(rotateCo);
        rotateCo = StartCoroutine(RotateRoutine(RotationSteps * 90f, duration));
    }

    public void SetRotationInstant(int steps)
    {
        if (rotateCo != null) StopCoroutine(rotateCo);
        rotateCo = null;
        RotationSteps = Mod4(steps);
        transform.rotation = Quaternion.Euler(0f, 0f, RotationSteps * 90f);
    }

    IEnumerator RotateRoutine(float targetAngle, float duration)
    {
        float start = transform.eulerAngles.z;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float a = Mathf.LerpAngle(start, targetAngle, EaseOutCubic(Mathf.Clamp01(t)));
            transform.rotation = Quaternion.Euler(0f, 0f, a);
            yield return null;
        }
        transform.rotation = Quaternion.Euler(0f, 0f, targetAngle);
        rotateCo = null;
    }

    // ---------- Little effects (placeholders until the art and audio are in) ----------

    public void Pop(float amount = 0.15f, float duration = 0.25f)
    {
        if (scaleCo != null) StopCoroutine(scaleCo);
        scaleCo = StartCoroutine(PopRoutine(amount, duration));
    }

    IEnumerator PopRoutine(float amount, float duration)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float s = 1f + amount * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            transform.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        transform.localScale = Vector3.one;
        scaleCo = null;
    }

    void ScaleTo(float target, float duration)
    {
        if (scaleCo != null) StopCoroutine(scaleCo);
        scaleCo = StartCoroutine(ScaleRoutine(target, duration));
    }

    IEnumerator ScaleRoutine(float target, float duration)
    {
        float start = transform.localScale.x;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float s = Mathf.Lerp(start, target, Mathf.Clamp01(t));
            transform.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        transform.localScale = new Vector3(target, target, 1f);
        scaleCo = null;
    }

    // Tints the piece a colour and fades back to normal
    public void Tint(Color color, float duration)
    {
        if (tintCo != null) StopCoroutine(tintCo);
        tintCo = StartCoroutine(TintRoutine(color, duration));
    }

    IEnumerator TintRoutine(Color color, float duration)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            sr.color = Color.Lerp(color, BaseColor, Mathf.Clamp01(t));
            yield return null;
        }
        sr.color = BaseColor;
        tintCo = null;
    }

    // Flashes the gold rim and fades it out
    public void RimFlash(float alpha, float duration)
    {
        if (rimCo != null) StopCoroutine(rimCo);
        rimCo = StartCoroutine(RimRoutine(alpha, duration));
    }

    IEnumerator RimRoutine(float alpha, float duration)
    {
        glow.enabled = true;
        glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, alpha);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            var c = glow.color;
            c.a = Mathf.Lerp(alpha, 0f, Mathf.Clamp01(t));
            glow.color = c;
            yield return null;
        }
        glow.enabled = glowing || selected;
        rimCo = null;
    }

    // ---------- Helpers ----------

    static int Mod4(int x) => ((x % 4) + 4) % 4;
    static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);

    static float EaseOutBack(float x)
    {
        const float c1 = 1.4f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
