using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The look around the puzzle: the gold picture frame, the tray mat,
// the brushstroke ribbon when the Swirl happens and the "painting comes alive" reveal at the end.
public class BoardDressing : MonoBehaviour
{
    [SerializeField] PuzzleBoard board;
    [SerializeField] Sprite frameSprite;        // 9-sliced gold frame
    [SerializeField] Sprite trayMatSprite;      // 9-sliced panel
    [SerializeField] Sprite brushStrokeSprite;  // blue and yellow brushstroke
    [SerializeField] Sprite sparkleSprite;      // four-point star
    [SerializeField] Color trayMatColor = new Color(0.08f, 0.06f, 0.05f, 0.35f);

    SpriteRenderer frame, mat;
    Transform fxRoot;

    void Awake()
    {
        frame = MakeSliced("GoldFrame", frameSprite, Color.white, -8);
        mat = MakeSliced("TrayMat", trayMatSprite, trayMatColor, -11);
        fxRoot = new GameObject("Effects").transform;
        fxRoot.SetParent(transform, false);
        Hide();
    }

    SpriteRenderer MakeSliced(string name, Sprite sprite, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.drawMode = SpriteDrawMode.Sliced;
        r.color = color;
        r.sortingOrder = order;
        return r;
    }

    void OnEnable()
    {
        board.LevelStarted += OnLevelStarted;
        board.BoardCleared += Hide;
        board.SwirlHappened += OnSwirl;
        board.PuzzleCompleted += OnCompleted;
    }

    void OnDisable()
    {
        board.LevelStarted -= OnLevelStarted;
        board.BoardCleared -= Hide;
        board.SwirlHappened -= OnSwirl;
        board.PuzzleCompleted -= OnCompleted;
    }

    void OnLevelStarted(LevelData _)
    {
        ClearFx();
        Rect b = board.Spawner.BoardRect;
        if (frameSprite != null)
        {
            // the frame's border width comes from the sprite, so the opening matches the canvas exactly
            float border = frameSprite.border.x / frameSprite.pixelsPerUnit;
            frame.transform.position = new Vector3(b.center.x, b.center.y, 0f);
            frame.size = b.size + Vector2.one * border * 2f;
            frame.enabled = true;
        }

        Rect t = board.Spawner.TrayArea;
        if (trayMatSprite != null)
        {
            mat.transform.position = new Vector3(t.center.x, t.center.y, 0f);
            mat.size = t.size + Vector2.one * 0.5f;
            mat.enabled = true;
        }
    }

    void Hide()
    {
        if (frame) frame.enabled = false;
        if (mat) mat.enabled = false;
        ClearFx();
    }

    void ClearFx()
    {
        StopAllCoroutines();
        if (fxRoot == null) return;
        for (int i = fxRoot.childCount - 1; i >= 0; i--) Destroy(fxRoot.GetChild(i).gameObject);
    }

    // ---------- The Swirl: a ribbon of blue and yellow brushstrokes across the tray ----------

    void OnSwirl(List<PuzzlePiece> turned)
    {
        if (brushStrokeSprite == null) return;
        Rect t = board.Spawner.TrayArea;
        StartCoroutine(Ribbon(new Vector3(t.xMin - 1f, t.center.y + 0.6f, 0f), new Vector3(t.xMax + 1f, t.center.y - 0.6f, 0f), t.width * 0.9f, 1.4f, 1.0f));
        foreach (var p in turned)
            if (p) StartCoroutine(Ribbon(p.transform.position + Vector3.left * 0.9f, p.transform.position + Vector3.right * 0.9f, p.Size.x * 1.3f, 0.5f, 0.6f));
    }

    IEnumerator Ribbon(Vector3 from, Vector3 to, float width, float height, float duration)
    {
        var r = MakeFx("SwirlRibbon", brushStrokeSprite, 29500);
        Vector2 size = brushStrokeSprite.bounds.size;
        r.transform.localScale = new Vector3(width / size.x, height / size.y, 1f);
        float t = 0f;
        while (t < 1f && r)
        {
            t += Time.deltaTime / duration;
            r.transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * Mathf.Sin(t * Mathf.PI * 2f) * 0.25f;
            r.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 2f) * 12f);
            r.color = new Color(1f, 1f, 1f, Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.9f);
            yield return null;
        }
        if (r) Destroy(r.gameObject);
    }

    // ---------- Completion: a shimmer sweeps across and the painting twinkles ----------

    void OnCompleted(LevelData level)
    {
        StartCoroutine(Reveal(level));
    }

    IEnumerator Reveal(LevelData level)
    {
        Rect b = board.Spawner.BoardRect;

        if (brushStrokeSprite != null)
        {
            var sweep = MakeFx("Shimmer", brushStrokeSprite, 29400);
            Vector2 size = brushStrokeSprite.bounds.size;
            sweep.transform.rotation = Quaternion.Euler(0f, 0f, 80f);
            sweep.transform.localScale = new Vector3(b.height * 1.3f / size.x, b.width * 0.35f / size.y, 1f);
            float t = 0f;
            while (t < 1f && sweep)
            {
                t += Time.deltaTime / 1.1f;
                sweep.transform.position = new Vector3(Mathf.Lerp(b.xMin - 1f, b.xMax + 1f, t), b.center.y, 0f);
                sweep.color = new Color(1f, 0.95f, 0.8f, Mathf.Sin(t * Mathf.PI) * 0.55f);
                yield return null;
            }
            if (sweep) Destroy(sweep.gameObject);
        }

        if (sparkleSprite == null) yield break;

        // more stars for the night sky
        bool night = level != null && level.swirlEnabled;
        int count = night ? 28 : 14;
        float maxSize = Mathf.Min(b.width, b.height) * (night ? 0.09f : 0.12f);
        for (int i = 0; i < count; i++)
        {
            float y = night ? Random.Range(b.center.y, b.yMax) : Random.Range(b.yMin, b.yMax);
            var pos = new Vector3(Random.Range(b.xMin + 0.2f, b.xMax - 0.2f), y, 0f);
            StartCoroutine(Twinkle(pos, Random.Range(maxSize * 0.5f, maxSize), Random.Range(0f, 2.5f), night));
        }
    }

    IEnumerator Twinkle(Vector3 pos, float size, float delay, bool loop)
    {
        yield return new WaitForSeconds(delay);
        var r = MakeFx("Twinkle", sparkleSprite, 29300);
        r.transform.position = pos;
        float k = size / Mathf.Max(0.01f, sparkleSprite.bounds.size.x);
        int cycles = loop ? 4 : 1;
        for (int c = 0; c < cycles && r; c++)
        {
            float t = 0f;
            while (t < 1f && r)
            {
                t += Time.deltaTime / 0.9f;
                float s = Mathf.Sin(t * Mathf.PI);
                r.transform.localScale = new Vector3(k * s, k * s, 1f);
                r.transform.rotation = Quaternion.Euler(0f, 0f, t * 45f);
                r.color = new Color(1f, 0.97f, 0.8f, s);
                yield return null;
            }
            yield return new WaitForSeconds(Random.Range(0.3f, 1.2f));
        }
        if (r) Destroy(r.gameObject);
    }

    SpriteRenderer MakeFx(string name, Sprite sprite, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(fxRoot, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingOrder = order;
        return r;
    }
}
