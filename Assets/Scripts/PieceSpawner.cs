using System.Collections.Generic;
using UnityEngine;

// Cuts the painting into gridSize x gridSize pieces and lays them out.
// The PuzzleBoard calls Spawn() and then Scatter().
public class PieceSpawner : MonoBehaviour
{
    [Header("Board")]
    [SerializeField] Transform boardCenter;            // empty GameObject where the canvas sits
    [SerializeField] float boardWidth = 6f;            // board width in world units
    [SerializeField] Transform pieceParent;            // keeps the Hierarchy tidy

    [Header("Tray")]
    [SerializeField] Rect trayArea = new Rect(1f, -4f, 6.5f, 8f); // x, y (bottom-left), width, height
    [SerializeField, Range(0f, 0.4f)] float trayJitter = 0.12f;   // how messy the tray looks

    // Row-major order, so Pieces[id] is the piece with that id (id = row * GridSize + col)
    public List<PuzzlePiece> Pieces { get; } = new List<PuzzlePiece>();
    public int GridSize { get; private set; }
    public Vector2 CellSize { get; private set; }
    public Vector2 BoardSize { get; private set; }
    public Sprite FullSprite { get; private set; }     // whole painting, used by the Peek hint
    public Vector3 Center => boardCenter ? boardCenter.position : transform.position;
    public Rect BoardRect => new Rect(Center.x - BoardSize.x * 0.5f, Center.y - BoardSize.y * 0.5f, BoardSize.x, BoardSize.y);
    public Rect TrayArea => trayArea;

    public void Spawn(LevelData data)
    {
        Clear();
        if (data == null || data.painting == null)
        {
            Debug.LogError("[PieceSpawner] This level has no painting assigned.");
            return;
        }

        Texture2D tex = data.painting;
        int n = Mathf.Max(2, data.gridSize);
        GridSize = n;

        // Size of one piece in pixels
        int pieceW = tex.width / n;
        int pieceH = tex.height / n;

        // Pixels per unit: chosen so the whole painting is exactly boardWidth wide
        float ppu = (pieceW * n) / boardWidth;

        CellSize = new Vector2(pieceW / ppu, pieceH / ppu);
        BoardSize = CellSize * n;
        Vector3 center = Center;

        FullSprite = Sprite.Create(tex, new Rect(0, 0, pieceW * n, pieceH * n),
            new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);

        for (int row = 0; row < n; row++)
        {
            for (int col = 0; col < n; col++)
            {
                // Texture pixel (0,0) is the BOTTOM-left, but row 0 is the TOP of the painting
                int px = col * pieceW;
                int py = (n - 1 - row) * pieceH;

                Sprite sprite = Sprite.Create(tex, new Rect(px, py, pieceW, pieceH),
                    new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);

                Vector3 slotPos = center + new Vector3(
                    -BoardSize.x * 0.5f + (col + 0.5f) * CellSize.x,
                     BoardSize.y * 0.5f - (row + 0.5f) * CellSize.y,
                     0f);

                var go = new GameObject();
                go.transform.SetParent(pieceParent ? pieceParent : transform, false);

                var piece = go.AddComponent<PuzzlePiece>(); // also adds SpriteRenderer + BoxCollider2D
                bool isEdge = row == 0 || col == 0 || row == n - 1 || col == n - 1;
                piece.Init(sprite, row * n + col, row, col, slotPos, isEdge);
                piece.PlaceAt(slotPos);
                Pieces.Add(piece);
            }
        }
    }

    // Spreads the pieces over the tray in a loose, shuffled grid so they don't pile up
    public void Scatter(bool randomRotation)
    {
        int count = Pieces.Count;
        if (count == 0) return;

        float aspect = trayArea.width / trayArea.height;
        int cols = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(count * aspect)));
        int rows = Mathf.CeilToInt(count / (float)cols);
        float cw = trayArea.width / cols;
        float ch = trayArea.height / rows;

        var spots = new List<Vector3>();
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                spots.Add(new Vector3(trayArea.xMin + (c + 0.5f) * cw, trayArea.yMax - (r + 0.5f) * ch, 0f));

        // Shuffle the spots (Fisher-Yates). The Pieces list itself stays in id order.
        for (int i = spots.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (spots[i], spots[j]) = (spots[j], spots[i]);
        }

        for (int i = 0; i < count; i++)
        {
            Vector3 jitter = new Vector3(Random.Range(-1f, 1f) * cw, Random.Range(-1f, 1f) * ch, 0f) * trayJitter;
            Pieces[i].PlaceAt(spots[i] + jitter);
            Pieces[i].SetRotationInstant(randomRotation ? Random.Range(0, 4) : 0);
        }
    }

    public void Clear()
    {
        foreach (var p in Pieces)
        {
            if (p == null) continue;
            if (p.Sprite) Destroy(p.Sprite); // Sprite.Create makes new objects, clean them up
            Destroy(p.gameObject);
        }
        Pieces.Clear();
        if (FullSprite) Destroy(FullSprite);
        FullSprite = null;
    }

    // Board (yellow) and tray (cyan) in the Scene view
    void OnDrawGizmos()
    {
        Vector3 c = Center;
        Vector2 size = BoardSize == Vector2.zero ? new Vector2(boardWidth, boardWidth) : BoardSize;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(c, new Vector3(size.x, size.y, 0f));

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(new Vector3(trayArea.center.x, trayArea.center.y, 0f),
                            new Vector3(trayArea.width, trayArea.height, 0f));
    }
}
