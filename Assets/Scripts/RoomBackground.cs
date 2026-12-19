using UnityEngine;

// The painted gallery wall behind everything. Each level has its own room,
// and the picture always stretches to cover whatever the camera sees.
public class RoomBackground : MonoBehaviour
{
    [SerializeField] Camera cam;
    [SerializeField] SpriteRenderer sr;
    [SerializeField] Sprite menuSprite;
    [SerializeField] Sprite finalSprite;
    [SerializeField] Sprite[] roomSprites;    // one per level: Sunflower Room, Yellow House Room, Night Sky Room

    float lastSize = -1f, lastAspect = -1f;
    Vector3 lastCamPos;

    public void ShowMenu() => Set(menuSprite);
    public void ShowFinal() => Set(finalSprite);

    public void ShowRoom(int levelIndex)
    {
        if (roomSprites == null || roomSprites.Length == 0) return;
        Set(roomSprites[Mathf.Clamp(levelIndex, 0, roomSprites.Length - 1)]);
    }

    void Set(Sprite sprite)
    {
        if (sprite == null) return;
        sr.sprite = sprite;
        Fit();
    }

    void LateUpdate()
    {
        if (cam == null) return;
        if (!Mathf.Approximately(cam.orthographicSize, lastSize) || !Mathf.Approximately(cam.aspect, lastAspect) || cam.transform.position != lastCamPos)
            Fit();
    }

    void Fit()
    {
        if (cam == null || sr.sprite == null) return;
        float h = cam.orthographicSize * 2f;
        float w = h * cam.aspect;
        Vector2 size = sr.sprite.bounds.size;
        float k = Mathf.Max(w / size.x, h / size.y) * 1.02f;
        transform.localScale = new Vector3(k, k, 1f);
        transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 5f);
        lastSize = cam.orthographicSize;
        lastAspect = cam.aspect;
        lastCamPos = cam.transform.position;
    }
}
