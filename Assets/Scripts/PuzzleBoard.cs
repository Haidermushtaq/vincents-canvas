using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// The heart of the puzzle. Loads a level, checks placements, locks pieces,
// runs the Swirl, checks for a win and tells everyone else what happened through events.
//
// For teammates:
//   Zohaib (GameManager, hints, save): LoadLevel, RestartLevel, PuzzleCompleted, PaintDropEarned,
//                                      PickHintPiece, ShowSlotHint, ShowPeek, GetSaveData, LoadFromSave
//   Hammad (audio):  PiecePickedUp, PieceLocked, WrongPlacement, SwirlHappened, PuzzleCompleted
//   Fariha (effects): PieceLocked (sparkle), SwirlHappened (brushstroke ribbon), PuzzleCompleted (reveal)
public class PuzzleBoard : MonoBehaviour
{
    const int LockedOrder = 1;
    const int TrayOrderStart = 100;
    const int HeldOrder = 9000;
    const int GhostRawOrder = 8;          // above locked pieces, below tray pieces
    const int FxRawOrder = 30000;         // sparkles on top of everything

    [Header("Levels")]
    [SerializeField] LevelData[] levels;
    [SerializeField] int startLevelIndex = 0;
    [SerializeField] bool loadOnStart = true;

    [Header("References")]
    [SerializeField] PieceSpawner spawner;
    [SerializeField] Camera cam;

    [Header("Rules")]
    [SerializeField, Min(1)] int paintDropEveryLocks = 3;
    [SerializeField, Range(0.1f, 0.5f)] float snapTolerance = 0.35f; // how close to the slot counts, as a fraction of a cell

    [Header("Look")]
    [SerializeField] Color boardColor = new Color(0.95f, 0.9f, 0.78f, 0.10f);
    [SerializeField] Color gridColor = new Color(1f, 1f, 1f, 0.12f);
    [SerializeField] Color swirlTint = new Color(0.45f, 0.6f, 1f, 1f);
    [SerializeField] bool fitCameraToContent = true;
    [SerializeField] float cameraMargin = 0.6f;
    [SerializeField] float frameAllowance = 0f;    // extra room around the canvas for a picture frame
    [SerializeField] float hudTopReserve = 0f;     // extra room at the top for the HUD bar

    // ---------- State ----------
    public LevelData CurrentLevel { get; private set; }
    public int CurrentLevelIndex { get; private set; } = -1;
    public int LevelCount => levels != null ? levels.Length : 0;
    public bool HasNextLevel => levels != null && CurrentLevelIndex >= 0 && CurrentLevelIndex + 1 < levels.Length;
    public IReadOnlyList<PuzzlePiece> Pieces => spawner.Pieces;
    public int LockedCount { get; private set; }
    public int TotalPieces => spawner.Pieces.Count;
    public bool IsComplete => TotalPieces > 0 && LockedCount == TotalPieces;
    public bool RotationEnabled => CurrentLevel != null && CurrentLevel.rotationEnabled;

    // ---------- Events ----------
    public event Action<LevelData> LevelStarted;
    public event Action<PuzzlePiece> PiecePickedUp;
    public event Action<PuzzlePiece> PieceRotated;
    public event Action<PuzzlePiece> PieceLocked;             // click sound + sparkle
    public event Action<PuzzlePiece> WrongPlacement;          // piece bounced back
    public event Action<Vector3> PaintDropEarned;             // every 3rd lock: spawn a paint drop here
    public event Action<List<PuzzlePiece>> SwirlHappened;     // Level 3 obstacle fired
    public event Action<LevelData> PuzzleCompleted;           // all pieces locked
    public event Action BoardCleared;                         // board emptied (back to a menu)

    public PieceSpawner Spawner => spawner;
    public LevelData GetLevel(int index) =>
        levels != null && index >= 0 && index < levels.Length ? levels[index] : null;

    Transform decorRoot;
    readonly List<SpriteRenderer> gridLines = new List<SpriteRenderer>();
    int trayOrder = TrayOrderStart;
    float lastAspect = -1f;
    Coroutine peekCo;

    void Awake()
    {
        if (cam == null) cam = Camera.main;
    }

    void Start()
    {
        if (loadOnStart && LevelCount > 0) LoadLevel(startLevelIndex);
    }

    void LateUpdate()
    {
        // Re-fit the camera when the window shape changes
        if (fitCameraToContent && cam != null && !Mathf.Approximately(cam.aspect, lastAspect))
            FitCamera();
    }

    // =====================================================================
    // Levels
    // =====================================================================

    public void LoadLevel(int index)
    {
        if (levels == null || index < 0 || index >= levels.Length || levels[index] == null)
        {
            Debug.LogWarning($"[PuzzleBoard] No level at index {index}.");
            return;
        }
        CurrentLevelIndex = index;
        BuildLevel(levels[index]);
    }

    public void LoadLevel(LevelData data)
    {
        CurrentLevelIndex = levels != null ? Array.IndexOf(levels, data) : -1;
        BuildLevel(data);
    }

    public void LoadNextLevel()
    {
        if (HasNextLevel) LoadLevel(CurrentLevelIndex + 1);
    }

    // Restart = same painting, pieces reshuffled
    public void RestartLevel()
    {
        if (CurrentLevel != null) BuildLevel(CurrentLevel);
    }

    // Removes every piece and the canvas, for example when going back to the main menu
    public void ClearBoard()
    {
        StopAllCoroutines();
        peekCo = null;
        spawner.Clear();
        if (decorRoot) Destroy(decorRoot.gameObject);
        decorRoot = null;
        gridLines.Clear();
        CurrentLevel = null;
        CurrentLevelIndex = -1;
        LockedCount = 0;
        BoardCleared?.Invoke();
    }

    void BuildLevel(LevelData data)
    {
        StopAllCoroutines();
        peekCo = null;

        CurrentLevel = data;
        LockedCount = 0;
        trayOrder = TrayOrderStart;

        spawner.Spawn(data);
        spawner.Scatter(data.rotationEnabled);

        foreach (var p in spawner.Pieces)
        {
            p.SetSortingOrder(NextTrayOrder());
            p.SetGlow(data.edgeGlow && p.IsEdge);   // Level 1 tutorial: edge and corner pieces glow
        }

        BuildDecor();
        FitCamera();
        LevelStarted?.Invoke(data);
    }

    // Faint canvas and grid lines so the player can see the slots
    void BuildDecor()
    {
        if (decorRoot) Destroy(decorRoot.gameObject);
        gridLines.Clear();

        decorRoot = new GameObject("BoardDecor").transform;
        decorRoot.SetParent(transform, false);

        int n = spawner.GridSize;
        if (n == 0) return;

        Vector3 c = spawner.Center;
        Vector2 size = spawner.BoardSize;
        Vector2 cell = spawner.CellSize;
        const float thick = 0.025f;

        FxUtil.MakeQuad("Canvas", decorRoot, c, size, boardColor, -10);
        for (int i = 1; i < n; i++)
        {
            float x = c.x - size.x * 0.5f + i * cell.x;
            float y = c.y - size.y * 0.5f + i * cell.y;
            gridLines.Add(FxUtil.MakeQuad("GridV" + i, decorRoot, new Vector3(x, c.y, 0f), new Vector2(thick, size.y), gridColor, -9));
            gridLines.Add(FxUtil.MakeQuad("GridH" + i, decorRoot, new Vector3(c.x, y, 0f), new Vector2(size.x, thick), gridColor, -9));
        }
    }

    // Frames the board and the tray so both always fit on screen
    public void FitCamera()
    {
        if (!fitCameraToContent || cam == null || !cam.orthographic) return;

        Rect b = spawner.BoardRect;
        b.xMin -= frameAllowance; b.xMax += frameAllowance;
        b.yMin -= frameAllowance; b.yMax += frameAllowance;
        Rect t = spawner.TrayArea;
        float xMin = Mathf.Min(b.xMin, t.xMin) - cameraMargin;
        float xMax = Mathf.Max(b.xMax, t.xMax) + cameraMargin;
        float yMin = Mathf.Min(b.yMin, t.yMin) - cameraMargin;
        float yMax = Mathf.Max(b.yMax, t.yMax) + cameraMargin + hudTopReserve;

        float w = xMax - xMin;
        float h = yMax - yMin;
        cam.orthographicSize = Mathf.Max(h * 0.5f, w * 0.5f / cam.aspect);
        cam.transform.position = new Vector3((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f, cam.transform.position.z);
        lastAspect = cam.aspect;
    }

    // =====================================================================
    // Holding and placing pieces (called by PieceInteraction)
    // =====================================================================

    // Top-most loose piece under the mouse, or null
    public PuzzlePiece PieceAt(Vector3 worldPoint)
    {
        PuzzlePiece best = null;
        foreach (var p in spawner.Pieces)
        {
            if (p.IsLocked || !p.Contains(worldPoint)) continue;
            if (best == null || p.SortingOrder > best.SortingOrder) best = p;
        }
        return best;
    }

    public void BeginHold(PuzzlePiece piece)
    {
        piece.SetHeld(true);
        piece.SetSortingOrder(HeldOrder);
        foreach (var p in spawner.Pieces)
            if (p != piece) p.SetDimmed(true);   // other pieces dim slightly
        PiecePickedUp?.Invoke(piece);
    }

    // Returns true if the piece locked
    public bool EndHold(PuzzlePiece piece, Vector3 pickupPosition)
    {
        ReleasePiece(piece);
        return TryPlace(piece, pickupPosition);
    }

    // Used when input is switched off mid-drag (for example the pause menu opens)
    public void CancelHold(PuzzlePiece piece, Vector3 pickupPosition)
    {
        ReleasePiece(piece);
        piece.MoveTo(pickupPosition, 0.2f);
    }

    public void NotifyRotated(PuzzlePiece piece) => PieceRotated?.Invoke(piece);

    void ReleasePiece(PuzzlePiece piece)
    {
        piece.SetHeld(false);
        foreach (var p in spawner.Pieces) p.SetDimmed(false);
        piece.SetSortingOrder(NextTrayOrder());
    }

    bool TryPlace(PuzzlePiece piece, Vector3 pickupPosition)
    {
        Vector3 pos = piece.transform.position;

        // Dropped outside the canvas: it just stays there (kept on screen)
        if (!spawner.BoardRect.Contains(pos))
        {
            Vector3 clamped = ClampToView(pos, piece.Size);
            if ((clamped - pos).sqrMagnitude > 0.0001f) piece.MoveTo(clamped, 0.15f);
            else piece.PlaceAt(pos);
            return false;
        }

        // Dropped on the canvas: lock only if it is the right slot AND the right rotation
        Vector2 cell = spawner.CellSize;
        float tolerance = snapTolerance * Mathf.Min(cell.x, cell.y);
        bool rightSlot = Vector2.Distance(pos, piece.CorrectPosition) <= tolerance;

        if (rightSlot && piece.RotationSteps == 0)
        {
            LockPiece(piece, true);
            return true;
        }

        // Wrong slot or wrong rotation: gently bounce back, no penalty
        piece.MoveTo(pickupPosition, 0.3f, true);
        WrongPlacement?.Invoke(piece);
        return false;
    }

    void LockPiece(PuzzlePiece piece, bool playFeedback)
    {
        piece.Lock(!playFeedback);
        piece.SetSortingOrder(LockedOrder);
        LockedCount++;

        if (!playFeedback) return;

        FxUtil.Sparkle(piece.CorrectPosition, (piece.Size.x + piece.Size.y) * 0.25f, FxRawOrder);
        PieceLocked?.Invoke(piece);

        if (LockedCount % paintDropEveryLocks == 0)
            PaintDropEarned?.Invoke(piece.CorrectPosition);

        if (IsComplete)
        {
            StartCoroutine(CompleteRoutine());
            return;
        }

        if (CurrentLevel.swirlEnabled && LockedCount % CurrentLevel.swirlEveryLocks == 0)
            DoSwirl();
    }

    IEnumerator CompleteRoutine()
    {
        yield return new WaitForSeconds(0.35f);
        foreach (var g in gridLines) if (g) g.enabled = false;

        // A small wave across the painting, corner to corner.
        // Placeholder until Fariha's "painting comes alive" effect is in.
        int n = spawner.GridSize;
        for (int d = 0; d <= 2 * (n - 1); d++)
        {
            foreach (var p in spawner.Pieces)
                if (p.Row + p.Col == d) p.Pop(0.06f, 0.3f);
            yield return new WaitForSeconds(0.06f);
        }

        PuzzleCompleted?.Invoke(CurrentLevel);
    }

    // =====================================================================
    // The Swirl (Level 3 obstacle)
    // =====================================================================

    // Turns a few loose tray pieces by 90 or 180 degrees. Locked and held pieces are never touched.
    public void DoSwirl()
    {
        if (CurrentLevel == null) return;

        var candidates = new List<PuzzlePiece>();
        foreach (var p in spawner.Pieces)
            if (!p.IsLocked && !p.IsHeld) candidates.Add(p);
        Shuffle(candidates);

        int count = Mathf.Min(CurrentLevel.swirlPiecesPerEvent, candidates.Count);
        var turned = candidates.GetRange(0, count);

        foreach (var p in turned)
        {
            int steps = Random.value < 0.5f ? 1 : 2;     // 90 or 180 degrees
            if (Random.value < 0.5f) steps = -steps;
            p.RotateBy(steps, 0.45f);
            p.Tint(swirlTint, 0.9f);
            p.Pop(0.1f, 0.45f);
        }

        if (turned.Count > 0) SwirlHappened?.Invoke(turned);
    }

    // =====================================================================
    // Hints (Zohaib's HintSystem decides when; the board draws them)
    // =====================================================================

    // A random loose piece to give a hint about
    public PuzzlePiece PickHintPiece()
    {
        var loose = new List<PuzzlePiece>();
        foreach (var p in spawner.Pieces)
            if (!p.IsLocked && !p.IsHeld) loose.Add(p);
        return loose.Count == 0 ? null : loose[Random.Range(0, loose.Count)];
    }

    // Faint outline of the whole painting over the canvas
    public void ShowPeek(float seconds = 1.5f)
    {
        if (spawner.FullSprite == null) return;
        if (peekCo != null) StopCoroutine(peekCo);
        peekCo = StartCoroutine(GhostRoutine(spawner.FullSprite, spawner.Center, 0.35f, seconds, null));
    }

    // Shows one piece's correct slot AND its correct (upright) orientation, and makes that piece glow
    public void ShowSlotHint(PuzzlePiece piece, float seconds = 2f)
    {
        if (piece == null || piece.IsLocked) return;
        StartCoroutine(GhostRoutine(piece.Sprite, piece.CorrectPosition, 0.6f, seconds, piece));
        piece.RimFlash(0.9f, seconds);
    }

    IEnumerator GhostRoutine(Sprite sprite, Vector3 position, float alpha, float seconds, PuzzlePiece piece)
    {
        var ghost = FxUtil.MakeSprite("HintGhost", decorRoot, sprite, new Color(1f, 1f, 1f, 0f), GhostRawOrder);
        ghost.transform.position = position;

        const float fade = 0.25f;
        float t = 0f;
        while (t < seconds + fade * 2f)
        {
            if (ghost == null || (piece != null && piece.IsLocked)) break;
            t += Time.deltaTime;
            float a = t < fade ? t / fade
                    : t > seconds + fade ? 1f - (t - seconds - fade) / fade
                    : 1f;
            ghost.color = new Color(1f, 1f, 1f, alpha * Mathf.Clamp01(a));
            yield return null;
        }
        if (ghost) Destroy(ghost.gameObject);
    }

    // =====================================================================
    // Save / load (Zohaib's save system stores the JSON)
    // =====================================================================

    public BoardSaveData GetSaveData()
    {
        var data = new BoardSaveData
        {
            levelIndex = CurrentLevelIndex,
            levelName = CurrentLevel != null ? CurrentLevel.name : ""
        };
        foreach (var p in spawner.Pieces)
        {
            Vector3 pos = p.IsHeld ? p.RestPosition : p.transform.position;
            data.pieces.Add(new PieceSaveData
            {
                id = p.Id,
                locked = p.IsLocked,
                x = pos.x,
                y = pos.y,
                rotation = p.RotationSteps
            });
        }
        return data;
    }

    // Rebuilds the level and puts every piece back where it was. Returns false if the save doesn't fit.
    public bool LoadFromSave(BoardSaveData data)
    {
        if (data == null || levels == null || data.levelIndex < 0 || data.levelIndex >= levels.Length)
            return false;

        LoadLevel(data.levelIndex);
        if (data.pieces == null || data.pieces.Count != spawner.Pieces.Count)
            return false; // the grid size changed since the save, keep the fresh level

        foreach (var s in data.pieces)
        {
            if (s.id < 0 || s.id >= spawner.Pieces.Count) continue;
            var p = spawner.Pieces[s.id];
            if (s.locked) LockPiece(p, false);
            else
            {
                p.PlaceAt(new Vector3(s.x, s.y, 0f));
                p.SetRotationInstant(s.rotation);
            }
        }

        if (IsComplete)
            foreach (var g in gridLines) if (g) g.enabled = false;
        return true;
    }

    // =====================================================================
    // Testing
    // =====================================================================

    // Locks a random loose piece as if the player placed it (for quick testing only)
    public void DebugLockRandom()
    {
        var p = PickHintPiece();
        if (p != null) LockPiece(p, true);
    }

    // =====================================================================
    // Helpers
    // =====================================================================

    int NextTrayOrder()
    {
        // After many moves, renumber the loose pieces so the numbers never reach the "held" range
        if (trayOrder >= HeldOrder - 100)
        {
            var loose = spawner.Pieces.FindAll(p => !p.IsLocked && !p.IsHeld);
            loose.Sort((a, b) => a.SortingOrder.CompareTo(b.SortingOrder));
            trayOrder = TrayOrderStart;
            foreach (var p in loose) p.SetSortingOrder(trayOrder++);
        }
        return trayOrder++;
    }

    Vector3 ClampToView(Vector3 p, Vector2 size)
    {
        p.z = 0f;
        if (cam == null || !cam.orthographic) return p;
        float half = Mathf.Max(size.x, size.y) * 0.5f;
        float hh = cam.orthographicSize;
        float hw = hh * cam.aspect;
        Vector3 c = cam.transform.position;
        p.x = Mathf.Clamp(p.x, c.x - hw + half, c.x + hw - half);
        p.y = Mathf.Clamp(p.y, c.y - hh + half, c.y + hh - half);
        return p;
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
