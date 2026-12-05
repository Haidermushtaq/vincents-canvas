using UnityEngine;
using UnityEngine.InputSystem;

// TESTING ONLY. Lets you play and check the puzzle before the real
// GameManager, HintSystem and UI exist. Turn it off (or delete it) once they do.
//   H  slot hint (uses a paint drop)      P  peek at whole painting (uses a paint drop)
//   L  lock a random piece (cheat)        G  force a Swirl
//   Backspace  restart level              1 / 2 / 3  jump to a level      N  next level
public class PuzzleDevTools : MonoBehaviour
{
    [SerializeField] PuzzleBoard board;
    [SerializeField] bool showOverlay = true;
    [SerializeField] bool logEvents = true;
    [SerializeField] int startingDrops = 2; // design: each level starts with 2 paint drops

    int drops;
    bool complete;
    string lastEvent = "";
    GUIStyle style;

    void OnEnable()
    {
        if (board == null) return;
        board.LevelStarted += OnLevelStarted;
        board.PieceLocked += OnLocked;
        board.WrongPlacement += OnWrong;
        board.PaintDropEarned += OnDrop;
        board.SwirlHappened += OnSwirl;
        board.PuzzleCompleted += OnComplete;
    }

    void OnDisable()
    {
        if (board == null) return;
        board.LevelStarted -= OnLevelStarted;
        board.PieceLocked -= OnLocked;
        board.WrongPlacement -= OnWrong;
        board.PaintDropEarned -= OnDrop;
        board.SwirlHappened -= OnSwirl;
        board.PuzzleCompleted -= OnComplete;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || board == null) return;

        if (kb.digit1Key.wasPressedThisFrame) board.LoadLevel(0);
        if (kb.digit2Key.wasPressedThisFrame) board.LoadLevel(1);
        if (kb.digit3Key.wasPressedThisFrame) board.LoadLevel(2);
        if (kb.nKey.wasPressedThisFrame) board.LoadNextLevel();
        if (kb.backspaceKey.wasPressedThisFrame) board.RestartLevel();
        if (kb.lKey.wasPressedThisFrame) board.DebugLockRandom();
        if (kb.gKey.wasPressedThisFrame) board.DoSwirl();
        if (kb.hKey.wasPressedThisFrame) UseHint(true);
        if (kb.pKey.wasPressedThisFrame) UseHint(false);
    }

    void UseHint(bool slotHint)
    {
        if (board.IsComplete) return;
        if (drops <= 0) { Note("No paint drops left. Lock 3 more pieces to earn one."); return; }
        drops--;
        if (slotHint) board.ShowSlotHint(board.PickHintPiece());
        else board.ShowPeek();
        Note(slotHint ? "Hint: the glowing piece goes where the ghost is." : "Peek at the whole painting.");
    }

    void OnLevelStarted(LevelData data) { drops = startingDrops; complete = false; Note($"Level started: {data.paintingTitle}"); }
    void OnLocked(PuzzlePiece p) => Note($"Locked {p.name}");
    void OnWrong(PuzzlePiece p) => Note(p.RotationSteps != 0 ? "Right idea? Check the rotation. Bounced back." : "Not that slot. Bounced back.");
    void OnDrop(Vector3 _) { drops++; Note("Paint drop earned!"); }
    void OnSwirl(System.Collections.Generic.List<PuzzlePiece> turned) => Note($"The Swirl turned {turned.Count} pieces in the tray!");
    void OnComplete(LevelData data) { complete = true; Note($"{data.paintingTitle} complete!"); }

    void Note(string msg)
    {
        lastEvent = msg;
        if (logEvents) Debug.Log("[Puzzle] " + msg);
    }

    void OnGUI()
    {
        if (!showOverlay || board == null || board.CurrentLevel == null) return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            style.normal.textColor = Color.white;
            style.padding = new RectOffset(10, 10, 8, 8);
        }
        style.fontSize = Mathf.Max(12, Screen.height / 50);

        string text =
            $"DEV  Level {board.CurrentLevelIndex + 1}: {board.CurrentLevel.paintingTitle}\n" +
            $"Locked {board.LockedCount}/{board.TotalPieces}    Paint drops: {drops}\n" +
            (board.RotationEnabled ? "Rotate held piece: R, right-click or scroll\n" : "") +
            "H hint   P peek   L lock one   G swirl   Backspace restart   1/2/3 level   N next\n" +
            (complete ? (board.HasNextLevel ? "PAINTING COMPLETE! Press N for the next level\n" : "ALL PAINTINGS COMPLETE!\n") : "") +
            lastEvent;

        float width = Mathf.Min(Screen.width * 0.5f, style.fontSize * 34f);
        float height = style.CalcHeight(new GUIContent(text), width);
        GUI.Box(new Rect(10, 10, width, height), text, style);
    }
}
