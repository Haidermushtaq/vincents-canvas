using UnityEngine;
using UnityEngine.InputSystem;

// Mouse and keyboard controls for the pieces (new Input System).
//   Left drag:                      pick up and move a piece
//   R / right-click / mouse wheel:  rotate the held piece (Levels 2 and 3)
public class PieceInteraction : MonoBehaviour
{
    [SerializeField] PuzzleBoard board;
    [SerializeField] Camera cam;
    [SerializeField] float scrollCooldown = 0.15f; // trackpads send lots of scroll events, so rotate at most this often

    // Set this to false while the pause menu or a fact card is open
    public bool InputEnabled { get; set; } = true;
    public PuzzlePiece HeldPiece => held;

    PuzzlePiece held;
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

        if (!held) held = null; // piece was destroyed (level reloaded while holding)

        if (!InputEnabled || board.IsComplete)
        {
            if (held) Cancel();
            return;
        }

        Vector3 world = MouseWorld(mouse);

        if (held == null)
        {
            if (mouse.leftButton.wasPressedThisFrame) PickUp(world);
            return;
        }

        // Piece follows the cursor, keeping the spot where it was grabbed under the mouse
        held.transform.position = world + grabOffset;

        if (board.RotationEnabled) HandleRotation(mouse);

        if (!mouse.leftButton.isPressed) Drop();
    }

    void PickUp(Vector3 world)
    {
        var piece = board.PieceAt(world);
        if (piece == null) return;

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
        board.EndHold(piece, pickupPosition);
    }

    public void Cancel()
    {
        if (!held) { held = null; return; }
        var piece = held;
        held = null;
        board.CancelHold(piece, pickupPosition);
    }

    void HandleRotation(Mouse mouse)
    {
        int steps = 0;
        var kb = Keyboard.current;

        if ((kb != null && kb.rKey.wasPressedThisFrame) || mouse.rightButton.wasPressedThisFrame)
            steps = -1; // clockwise

        float scroll = mouse.scroll.ReadValue().y;
        if (steps == 0 && Mathf.Abs(scroll) > 0.01f && Time.unscaledTime >= nextScrollTime)
        {
            steps = scroll > 0f ? 1 : -1;
            nextScrollTime = Time.unscaledTime + scrollCooldown;
        }

        if (steps != 0)
        {
            held.RotateBy(steps);
            board.NotifyRotated(held);
        }
    }

    Vector3 MouseWorld(Mouse mouse)
    {
        Vector2 screen = mouse.position.ReadValue();
        Vector3 w = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        w.z = 0f;
        return w;
    }
}
