using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Editor helper: menu "Vincent's Canvas > Apply Main Menu Style".
// Gives the main menu its painted look: the gallery wall with gold and blue swirls,
// a gilded parchment panel and gold-framed painted buttons (Play, How to Play, Credits, Quit).
// Only the MainMenu objects are touched, so the rest of the Game scene keeps any hand edits.
// Build Game Scene calls this too, so a rebuilt scene keeps the same style.
public static class MainMenuStyle
{
    const string ScenePath = "Assets/Scenes/Game.unity";
    const string Background = "Assets/Art/Rooms/bg_menu_ornate.jpg";
    const string YellowButton = "Assets/Art/UI/ui_button_ornate_yellow.png";
    const string BlueButton = "Assets/Art/UI/ui_button_ornate_blue.png";
    const string PanelSprite = "Assets/Art/UI/ui_panel_ornate.png";

    static readonly Color TitleCream = new Color32(0xF6, 0xE6, 0xB4, 0xFF);
    static readonly Color TitleOutline = new Color32(0x4A, 0x2E, 0x12, 0xFF);
    static readonly Color Ink = new Color32(0x3B, 0x24, 0x10, 0xFF);
    static readonly Color Cream = new Color32(0xF8, 0xEE, 0xD6, 0xFF);

    [MenuItem("Vincent's Canvas/Apply Main Menu Style")]
    public static void ApplyToGameScene()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        Apply();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Vincent's Canvas] Main menu style applied.");
    }

    public static void Apply()
    {
        ImportSprites();
        var canvas = GameObject.Find("Canvas");
        var menu = canvas != null ? canvas.transform.Find("MainMenu") : null;
        if (menu == null) { Debug.LogError("[Vincent's Canvas] MainMenu not found in the open scene."); return; }

        // Painted wall with swirls, behind everything else on the main menu
        var bgT = menu.Find("OrnateBackground");
        Image bg;
        if (bgT == null)
        {
            var go = new GameObject("OrnateBackground", typeof(RectTransform));
            go.transform.SetParent(menu, false);
            bg = go.AddComponent<Image>();
            var fit = go.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;
        }
        else bg = bgT.GetComponent<Image>();
        bg.transform.SetAsFirstSibling();
        bg.sprite = Load(Background);
        bg.raycastTarget = false;

        // Title: pale gold with a dark brown outline
        var title = menu.Find("Title")?.GetComponent<Text>();
        if (title != null)
        {
            title.color = TitleCream;
            var outline = title.GetComponent<Outline>() ?? title.gameObject.AddComponent<Outline>();
            outline.effectColor = TitleOutline;
            outline.effectDistance = new Vector2(3f, -3f);
        }
        var subtitle = menu.Find("Subtitle")?.GetComponent<Text>();
        if (subtitle != null) subtitle.color = Cream;

        // Story panel: gilded parchment
        var story = menu.Find("Story")?.GetComponent<Image>();
        if (story != null)
        {
            story.sprite = Load(PanelSprite);
            story.type = Image.Type.Simple;
            Place(story.rectTransform, new Vector2(0, 72), 1000f, story.sprite);
            var text = story.transform.Find("StoryText")?.GetComponent<Text>();
            if (text != null) { text.color = Ink; text.rectTransform.sizeDelta = new Vector2(920, 150); }
        }

        // Buttons: gold frames, painted yellow / blue fills
        EnsureCreditsButton(menu, canvas.GetComponent<UIManager>());
        StyleButton(menu, "PlayButton", YellowButton, new Vector2(0, -92), 440f, Ink, 48);
        StyleButton(menu, "HowToButton", BlueButton, new Vector2(0, -200), 430f, Cream, 39);
        StyleButton(menu, "CreditsButton", BlueButton, new Vector2(0, -297), 430f, Cream, 39);
        StyleButton(menu, "QuitButton", BlueButton, new Vector2(0, -394), 430f, Cream, 39);
    }

    // Recreates the Credits button (opens the team and asset credits) if it is missing
    static void EnsureCreditsButton(Transform menu, UIManager ui)
    {
        if (menu.Find("CreditsButton") != null) return;
        var howTo = menu.Find("HowToButton");
        var go = Object.Instantiate(howTo.gameObject, menu);
        go.name = "CreditsButton";
        go.transform.SetSiblingIndex(howTo.GetSiblingIndex() + 1);
        var b = go.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent();
        if (ui != null) UnityEventTools.AddPersistentListener(b.onClick, ui.OnCredits);
        var label = go.transform.Find("Label")?.GetComponent<Text>();
        if (label != null) label.text = "Credits";
    }

    static void StyleButton(Transform menu, string name, string spritePath, Vector2 pos, float width, Color labelColor, int fontSize)
    {
        var img = menu.Find(name)?.GetComponent<Image>();
        if (img == null) { Debug.LogWarning("[Vincent's Canvas] Button not found: " + name); return; }
        img.sprite = Load(spritePath);
        img.type = Image.Type.Simple;
        Place(img.rectTransform, pos, width, img.sprite);
        var label = img.transform.Find("Label")?.GetComponent<Text>();
        if (label != null)
        {
            label.color = labelColor;
            label.fontSize = fontSize;
            label.rectTransform.sizeDelta = img.rectTransform.sizeDelta;
            var shadow = label.GetComponent<Shadow>() ?? label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, labelColor == Ink ? 0.15f : 0.55f);
            shadow.effectDistance = new Vector2(2f, -2f);
        }
    }

    // Keeps each frame at its painted proportions so the ornaments never stretch
    static void Place(RectTransform rt, Vector2 pos, float width, Sprite sprite)
    {
        rt.anchoredPosition = pos;
        float aspect = sprite != null ? sprite.rect.width / sprite.rect.height : 4f;
        rt.sizeDelta = new Vector2(width, Mathf.Round(width / aspect));
    }

    static Sprite Load(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogWarning("[Vincent's Canvas] Sprite not found: " + path);
        return s;
    }

    static void ImportSprites()
    {
        foreach (var path in new[] { Background, YellowButton, BlueButton, PanelSprite })
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }
    }
}
