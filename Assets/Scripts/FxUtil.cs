using UnityEngine;

// Small drawing helpers used by the board and pieces.
// Everything here is a placeholder look until Fariha's art and effects are in.
public static class FxUtil
{
    static Sprite white;

    // A plain white square, exactly 1 world unit wide. Scale it to any size and tint it any colour.
    public static Sprite WhiteSprite
    {
        get
        {
            if (white == null)
            {
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var px = new Color32[16];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(px);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.Apply();
                white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);
                white.name = "FxWhite";
            }
            return white;
        }
    }

    public static SpriteRenderer MakeQuad(string name, Transform parent, Vector3 localPosition, Vector2 size, Color color, int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = WhiteSprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    public static SpriteRenderer MakeSprite(string name, Transform parent, Sprite sprite, Color color, int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    public static void Sparkle(Vector3 position, float radius, int sortingOrder)
    {
        var go = new GameObject("Sparkle");
        go.transform.position = position;
        go.AddComponent<SparkleBurst>().Play(radius, sortingOrder);
    }
}
