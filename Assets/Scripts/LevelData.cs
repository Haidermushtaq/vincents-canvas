using UnityEngine;

// One asset per level. Right-click in Project window:
// Create > Vincent's Canvas > Level Data
[CreateAssetMenu(fileName = "Level_", menuName = "Vincent's Canvas/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("Painting")]
    public Texture2D painting;
    public string paintingTitle;
    [TextArea(3, 6)] public string factText;     // for the fact card (UI side)

    [Header("Story")]
    public string roomName;                       // e.g. "The Sunflower Room"
    [TextArea(2, 4)] public string memoryText;    // the memory of Vincent unlocked by this painting

    [Header("Grid")]
    [Min(2)] public int gridSize = 3;             // 3 = 3x3, 4 = 4x4, 5 = 5x5

    [Header("Twists")]
    public bool rotationEnabled = false;          // Levels 2 and 3
    public bool edgeGlow = false;                 // Level 1 tutorial
    public bool swirlEnabled = false;             // Level 3 only
    [Min(1)] public int swirlEveryLocks = 5;      // swirl after every N locked pieces
    [Min(1)] public int swirlPiecesPerEvent = 2;  // how many tray pieces get turned
}
