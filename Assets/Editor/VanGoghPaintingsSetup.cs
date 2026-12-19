using UnityEditor;
using UnityEngine;

// Editor helper: menu "Vincent's Canvas > Use Van Gogh Paintings".
// Sets good import settings on the 3 paintings and puts each one into its level.
// Paintings are public domain, from Wikimedia Commons.
public static class VanGoghPaintingsSetup
{
    struct Entry
    {
        public string level, image, title, fact;
        public Entry(string level, string image, string title, string fact)
        { this.level = level; this.image = image; this.title = title; this.fact = fact; }
    }

    static readonly Entry[] Entries =
    {
        new Entry("Assets/Levels/Level_1.asset", "Assets/Paintings/VanGogh_Sunflowers.jpg", "Sunflowers",
            "Van Gogh painted Sunflowers in Arles in August 1888 to decorate the room of his friend, the painter Paul Gauguin. " +
            "He made several versions. This one hangs in the National Gallery in London."),
        new Entry("Assets/Levels/Level_2.asset", "Assets/Paintings/VanGogh_Bedroom.jpg", "The Bedroom",
            "This is Van Gogh's own bedroom in the Yellow House in Arles, painted in October 1888. " +
            "He liked it so much that he painted three versions. This one is in the Van Gogh Museum in Amsterdam."),
        new Entry("Assets/Levels/Level_3.asset", "Assets/Paintings/VanGogh_StarryNight.jpg", "The Starry Night",
            "Van Gogh painted The Starry Night in June 1889 at Saint-Remy-de-Provence, showing the view from his window before sunrise. " +
            "It is now in the Museum of Modern Art in New York."),
    };

    [MenuItem("Vincent's Canvas/Use Van Gogh Paintings")]
    public static void Apply()
    {
        int done = 0;
        foreach (var e in Entries)
        {
            var importer = AssetImporter.GetAtPath(e.image) as TextureImporter;
            if (importer == null) { Debug.LogError("[Vincent's Canvas] Missing painting: " + e.image); continue; }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            var level = AssetDatabase.LoadAssetAtPath<LevelData>(e.level);
            if (level == null) { Debug.LogError("[Vincent's Canvas] Missing level: " + e.level); continue; }

            level.painting = AssetDatabase.LoadAssetAtPath<Texture2D>(e.image);
            level.paintingTitle = e.title;
            level.factText = e.fact;
            EditorUtility.SetDirty(level);
            done++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[Vincent's Canvas] {done}/3 levels now use the real Van Gogh paintings. Press Play.");
    }
}
