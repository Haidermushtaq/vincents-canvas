using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Editor helper: menu "Vincent's Canvas > Build Test Scene".
// Sets the test painting's import settings, makes Level_1/2/3 data assets,
// and builds a PuzzleTest scene with the board, controls and dev tools wired up.
public static class VincentsCanvasSetup
{
    const string PaintingPath = "Assets/Paintings/TestGrid.png";
    const string LevelsFolder = "Assets/Levels";
    const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    const string ScenePath = "Assets/Scenes/PuzzleTest.unity";

    [MenuItem("Vincent's Canvas/Build Test Scene")]
    public static void BuildTestScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // 1. Import settings for the painting
        var importer = AssetImporter.GetAtPath(PaintingPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("[Vincent's Canvas] Test painting not found at " + PaintingPath);
            return;
        }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.maxTextureSize = 4096;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        var painting = AssetDatabase.LoadAssetAtPath<Texture2D>(PaintingPath);

        // 2. Level data assets (only filled in when first created, so your edits are kept)
        if (!AssetDatabase.IsValidFolder(LevelsFolder)) AssetDatabase.CreateFolder("Assets", "Levels");
        MakeLevel("Level_1", painting, "Sunflowers (test image)", 3, false, true, false);
        MakeLevel("Level_2", painting, "The Bedroom (test image)", 4, true, false, false);
        MakeLevel("Level_3", painting, "The Starry Night (test image)", 5, true, false, true);
        AssetDatabase.SaveAssets();

        // 3. Scene: copy the template's SampleScene (it already has a camera and a 2D global light)
        Scene scene;
        if (File.Exists(ScenePath))
            scene = EditorSceneManager.OpenScene(ScenePath);
        else if (File.Exists(SampleScenePath) && AssetDatabase.CopyAsset(SampleScenePath, ScenePath))
            scene = EditorSceneManager.OpenScene(ScenePath);
        else
        {
            scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // Opening a scene can drop in-memory references, so load the assets again from disk
        var levelAssets = new LevelData[3];
        for (int i = 0; i < 3; i++)
            levelAssets[i] = AssetDatabase.LoadAssetAtPath<LevelData>($"{LevelsFolder}/Level_{i + 1}.asset");

        foreach (var oldName in new[] { "PuzzleManager", "BoardCenter", "Pieces" })
        {
            var old = GameObject.Find(oldName);
            if (old) Object.DestroyImmediate(old);
        }

        // Camera: orthographic (PuzzleBoard re-fits it at runtime)
        var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.09f, 0.08f, 0.12f);

        // Board centre, piece parent and the manager with all puzzle components
        var boardCenter = new GameObject("BoardCenter");
        boardCenter.transform.position = new Vector3(-3f, 0f, 0f);
        var pieces = new GameObject("Pieces");
        var manager = new GameObject("PuzzleManager");

        var spawner = manager.AddComponent<PieceSpawner>();
        var board = manager.AddComponent<PuzzleBoard>();
        var interaction = manager.AddComponent<PieceInteraction>();
        var dev = manager.AddComponent<PuzzleDevTools>();

        var sp = new SerializedObject(spawner);
        Set(sp, "boardCenter", boardCenter.transform);
        sp.FindProperty("boardWidth").floatValue = 6f;
        Set(sp, "pieceParent", pieces.transform);
        sp.FindProperty("trayArea").rectValue = new Rect(1f, -4f, 6.5f, 8f);
        sp.ApplyModifiedPropertiesWithoutUndo();

        var bp = new SerializedObject(board);
        var levelsProp = bp.FindProperty("levels");
        levelsProp.arraySize = levelAssets.Length;
        for (int i = 0; i < levelAssets.Length; i++)
            levelsProp.GetArrayElementAtIndex(i).objectReferenceValue = levelAssets[i];
        Set(bp, "spawner", spawner);
        Set(bp, "cam", cam);
        bp.ApplyModifiedPropertiesWithoutUndo();

        var ip = new SerializedObject(interaction);
        Set(ip, "board", board);
        Set(ip, "cam", cam);
        ip.ApplyModifiedPropertiesWithoutUndo();

        var dp = new SerializedObject(dev);
        Set(dp, "board", board);
        dp.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Selection.activeGameObject = manager;

        Debug.Log("[Vincent's Canvas] PuzzleTest scene ready. Press Play and drag the pieces onto the canvas.");
    }

    static void Set(SerializedObject so, string property, Object value)
    {
        var prop = so.FindProperty(property);
        if (prop == null) { Debug.LogError($"[Vincent's Canvas] Property '{property}' not found on {so.targetObject.GetType().Name}"); return; }
        prop.objectReferenceValue = value;
    }

    static void MakeLevel(string name, Texture2D painting, string title, int grid,
                          bool rotation, bool edgeGlow, bool swirl)
    {
        string path = $"{LevelsFolder}/{name}.asset";
        if (AssetDatabase.LoadAssetAtPath<LevelData>(path) != null) return;

        var data = ScriptableObject.CreateInstance<LevelData>();
        data.painting = painting;
        data.paintingTitle = title;
        data.gridSize = grid;
        data.rotationEnabled = rotation;
        data.edgeGlow = edgeGlow;
        data.swirlEnabled = swirl;
        AssetDatabase.CreateAsset(data, path);
    }
}
