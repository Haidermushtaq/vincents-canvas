using UnityEngine;

// Keeps a full-screen UI panel inside the phone's safe area, so nothing sits under
// a camera notch or rounded corner. Put it on a screen's root RectTransform.
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    RectTransform rt;
    Rect lastArea;
    Vector2Int lastSize;

    void Awake() => rt = (RectTransform)transform;
    void OnEnable() => Apply(true);
    void Update() => Apply(false);

    void Apply(bool force)
    {
        if (rt == null) rt = (RectTransform)transform;
        Rect area = Screen.safeArea;
        var size = new Vector2Int(Screen.width, Screen.height);
        if (!force && area == lastArea && size == lastSize) return;
        lastArea = area; lastSize = size;
        if (size.x <= 0 || size.y <= 0) return;

        rt.anchorMin = new Vector2(area.xMin / size.x, area.yMin / size.y);
        rt.anchorMax = new Vector2(area.xMax / size.x, area.yMax / size.y);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
