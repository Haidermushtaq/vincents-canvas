using System;
using System.Collections.Generic;
using UnityEngine;

// Paint drops and the Peek hint.
// Every 3rd locked piece makes a paint drop appear on the canvas. Click it (or wait) and it
// flies into the palette. Pressing H or clicking the palette spends one drop on a hint.
// Stars at the end depend only on how many hints were used.
public class HintSystem : MonoBehaviour
{
    [SerializeField] PuzzleBoard board;
    [SerializeField] PieceInteraction interaction;
    [SerializeField] Sprite dropSprite;
    [SerializeField] int startingDrops = 2;          // design: each level starts with 2 drops
    [SerializeField] float autoCollectAfter = 8f;    // no pressure: drops collect themselves
    [SerializeField] float dropWorldSize = 0.75f;

    public int Drops { get; private set; }
    public int HintsUsed { get; private set; }

    // 3 stars with no hints, 2 stars with 1 or 2 hints, 1 star with more
    public int StarsForCurrentLevel => HintsUsed == 0 ? 3 : HintsUsed <= 2 ? 2 : 1;

    // Where collected drops fly to (the palette in the HUD). Set by the GameManager.
    public Func<Vector3> PaletteWorldPosition;

    public event Action<int> DropsChanged;
    public event Action DropAppeared;
    public event Action DropCollected;
    public event Action HintUsed;
    public event Action NoDropsLeft;

    class Pickup
    {
        public Transform t;
        public SpriteRenderer sr;
        public Vector3 basePos;
        public float age;
        public float baseScale;
        public bool flying;
    }

    readonly List<Pickup> pickups = new List<Pickup>();

    void OnEnable()
    {
        board.LevelStarted += OnLevelStarted;
        board.PaintDropEarned += OnDropEarned;
        board.PuzzleCompleted += OnPuzzleCompleted;
        board.BoardCleared += ClearPickups;
        if (interaction) interaction.ClickInterceptor = TryCollectAt;
    }

    void OnDisable()
    {
        board.LevelStarted -= OnLevelStarted;
        board.PaintDropEarned -= OnDropEarned;
        board.PuzzleCompleted -= OnPuzzleCompleted;
        board.BoardCleared -= ClearPickups;
        if (interaction) interaction.ClickInterceptor = null;
    }

    void OnLevelStarted(LevelData _)
    {
        ClearPickups();
        SetState(startingDrops, 0);
    }

    // Used when a saved game is resumed
    public void SetState(int drops, int hintsUsed)
    {
        Drops = Mathf.Max(0, drops);
        HintsUsed = Mathf.Max(0, hintsUsed);
        DropsChanged?.Invoke(Drops);
    }

    // Spends one drop: shows a faint outline of the whole painting and where one piece goes (upright)
    public bool UseHint()
    {
        if (board.CurrentLevel == null || board.IsComplete) return false;
        if (Drops <= 0)
        {
            NoDropsLeft?.Invoke();
            return false;
        }

        var piece = board.PickHintPiece();
        if (piece == null) return false;

        Drops--;
        HintsUsed++;
        board.ShowPeek(1.2f);
        board.ShowSlotHint(piece, 2.4f);
        DropsChanged?.Invoke(Drops);
        HintUsed?.Invoke();
        return true;
    }

    // ---------- Paint drop pickups ----------

    void OnDropEarned(Vector3 position)
    {
        var go = new GameObject("PaintDrop");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = dropSprite != null ? dropSprite : FxUtil.WhiteSprite;
        sr.sortingOrder = 29000;

        float scale = dropWorldSize / Mathf.Max(0.01f, sr.sprite.bounds.size.x);
        var start = position + new Vector3(0f, 0.35f, 0f);
        go.transform.position = start;
        go.transform.localScale = Vector3.zero;

        pickups.Add(new Pickup { t = go.transform, sr = sr, basePos = start, baseScale = scale });
        DropAppeared?.Invoke();
    }

    // Called by PieceInteraction before it picks up a piece
    bool TryCollectAt(Vector3 world)
    {
        foreach (var p in pickups)
        {
            if (p.flying) continue;
            if (Vector2.Distance(world, p.t.position) <= dropWorldSize * 0.7f)
            {
                p.flying = true;
                return true;
            }
        }
        return false;
    }

    void OnPuzzleCompleted(LevelData _)
    {
        foreach (var p in pickups) p.flying = true;
    }

    void Update()
    {
        for (int i = pickups.Count - 1; i >= 0; i--)
        {
            var p = pickups[i];
            if (p.t == null) { pickups.RemoveAt(i); continue; }
            p.age += Time.deltaTime;

            if (!p.flying)
            {
                // pop in, then bob gently
                float pop = Mathf.Clamp01(p.age / 0.25f);
                float s = p.baseScale * (pop < 1f ? Mathf.Sin(pop * Mathf.PI * 0.75f) / 0.7071f : 1f + 0.06f * Mathf.Sin(p.age * 4f));
                p.t.localScale = new Vector3(s, s, 1f);
                p.t.position = p.basePos + new Vector3(0f, 0.07f * Mathf.Sin(p.age * 3f), 0f);
                if (p.age > autoCollectAfter) p.flying = true;
                continue;
            }

            Vector3 target = PaletteWorldPosition != null ? PaletteWorldPosition() : p.basePos + Vector3.up * 6f;
            target.z = 0f;
            p.t.position = Vector3.MoveTowards(p.t.position, target, (6f + 18f * Time.deltaTime) * Time.deltaTime * 3f);
            float shrink = Mathf.Clamp01(Vector2.Distance(p.t.position, target) / 2f);
            float sc = p.baseScale * Mathf.Lerp(0.5f, 1f, shrink);
            p.t.localScale = new Vector3(sc, sc, 1f);

            if (Vector2.Distance(p.t.position, target) < 0.15f)
            {
                Destroy(p.t.gameObject);
                pickups.RemoveAt(i);
                Drops++;
                DropsChanged?.Invoke(Drops);
                DropCollected?.Invoke();
            }
        }
    }

    void ClearPickups()
    {
        foreach (var p in pickups)
            if (p.t) Destroy(p.t.gameObject);
        pickups.Clear();
    }
}
