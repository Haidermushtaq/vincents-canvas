using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Mouse and keyboard controls for the pieces (new Input System).
//   Left click / drag:   select a piece and move it. The selected piece gets a white outline.
//   Right-click a piece: select that piece and turn it 90 degrees
//   R or mouse wheel:    turn the selected (or held) piece
//   Rotate button:       same, from the HUD (calls RotateSelected)
// Only the piece you clicked ever turns. Rotation only works in levels that allow it.
public class PieceInteraction : MonoBehaviour
{
    [SerializeField] PuzzleBoard board;
    [SerializeField] Camera cam;
    [SerializeField] float scrollCooldown = 0.15f; // trackpads send lots of scroll events, so rotate at most this often

    // Set this to false while the pause menu or a fact card is open
    public bool InputEnabled { get; set; } = true;
    public PuzzlePiece HeldPiece => held;
    public PuzzlePiece SelectedPiece => selected;

    // Lets another system (the paint drops) take a click first. Return true to use up the click.
    public Func<Vector3, bool> ClickInterceptor;

    PuzzlePiece held;
    PuzzlePiece selected;
    Vector3 grabOffset;
    Vector3 pickupPosition;
    float nextScrollTime;

    void Awake()
    {
        if (cam == null) cam = Camera.main;
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || board == null || cam == null) return;

        if (!held) held = null;                         // piece was destroyed (level reloaded)
        if (!selected) selected = null;
        else if (selected.IsLocked) Select(null);       // locked pieces can't be selected

        if (!InputEnabled || board.IsComplete)
        {
            if (held) Cancel();
            return;
        }

        Vector3 world = MouseWorld(mouse);
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        if (held == null)
        {
            if (mouse.leftButton.wasPressedThisFrame && !overUI)
            {
                if (ClickInterceptor != null && ClickInterceptor(world)) return;
                PickUp(world);
            }
            else if (mouse.rightButton.wasPressedThisFrame && !overUI && board.RotationEnabled)
            {
                // right-click turns exactly the piece under the mouse
                var piece = board.PieceAt(world);
                if (piece != null)
                {
                    Select(piece);
                    Rotate(piece, -1);
                }
            }
            else if (board.RotationEnabled)
            {
                HandleKeyAndWheel(mouse, selected);
            }
            return;
        }

        // Piece follows the cursor, keeping the spot where it was grabbed under the mouse
        held.transform.position = world + grabOffset;

        if (board.RotationEnabled)
        {
            if (mouse.rightButton.wasPressedThisFrame) Rotate(held, -1);
            else HandleKeyAndWheel(mouse, held);
        }

        if (!mouse.leftButton.isPressed) Drop();
    }

    void PickUp(Vector3 world)
    {
        var piece = board.PieceAt(world);
        if (piece == null)
        {
            Select(null);   // clicking empty space clears the selection
            return;
        }

        Select(piece);
        held = piece;
        pickupPosition = piece.RestPosition;
        grabOffset = piece.transform.position - world;
        grabOffset.z = 0f;
        board.BeginHold(piece);
    }

    void Drop()
    {
        var piece = held;
        held = null;
        bool locked = board.EndHold(piece, pickupPosition);
        if (locked && selected == piece) Select(null);
    }

    public void Cancel()
    {
        if (!held) { held = null; return; }
        var piece = held;
        held = null;
        board.CancelHold(piece, pickupPosition);
    }

    // Used by the HUD Rotate button. Returns false when there is no piece to turn.
    public bool RotateSelected(int steps = -1)
    {
        if (!InputEnabled || !board.RotationEnabled) return false;
        var target = held != null ? held : selected;
        if (target == null || target.IsLocked) return false;
        Rotate(target, steps);
        return true;
    }

    void HandleKeyAndWheel(Mouse mouse, PuzzlePiece target)
    {
        if (target == null) return;
        var kb = Keyboard.current;

        if (kb != null && kb.rKey.wasPressedThisFrame)
        {
            Rotate(target, -1);
            return;
        }

        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f && Time.unscaledTime >= nextScrollTime)
        {
            Rotate(target, scroll > 0f ? 1 : -1);
            nextScrollTime = Time.unscaledTime + scrollCooldown;
        }
    }

    void Rotate(PuzzlePiece piece, int steps)
    {
        if (piece == null || piece.IsLocked) return;
        piece.RotateBy(steps);
        board.NotifyRotated(piece);
    }

    void Select(PuzzlePiece piece)
    {
        if (selected == piece) return;
        if (selected) selected.SetSelected(false);
        selected = piece;
        if (selected) selected.SetSelected(true);
    }

    Vector3 MouseWorld(Mouse mouse)
    {
        Vector2 screen = mouse.position.ReadValue();
        Vector3 w = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        w.z = 0f;
        return w;
    }
}
