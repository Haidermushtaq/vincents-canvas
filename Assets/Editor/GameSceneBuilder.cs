using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor helper: menu "Vincent's Canvas > Build Game Scene".
// Sets import settings for the art, audio and fonts, fills in the story text of the levels,
// and builds Assets/Scenes/Game.unity with every object, screen and button wired up.
// Everything it makes is a normal scene object, so it can be edited by hand afterwards.
public static class GameSceneBuilder
{
    const string ScenePath = "Assets/Scenes/Game.unity";
    const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

    static readonly Color Cream = Hex("#f4ead3");
    static readonly Color Gold = Hex("#e8c46a");
    static readonly Color Ink = Hex("#2b2320");
    static readonly Color Blue = Hex("#23395b");

    static Font titleFont, bodyFont;
    static Sprite panelSprite, yellowButton, blueButton;

    [MenuItem("Vincent's Canvas/Build Game Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        ImportSettings();
        FillLevelStory();

        titleFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Caveat.ttf");
        bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/PatrickHand-Regular.ttf");
        panelSprite = LoadSprite("Assets/Art/UI/ui_panel.png");
        yellowButton = LoadSprite("Assets/Art/UI/ui_button_yellow.png");
        blueButton = LoadSprite("Assets/Art/UI/ui_button_blue.png");

        // ---------- Scene ----------
        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        Scene scene;
        if (File.Exists(SampleScenePath) && AssetDatabase.CopyAsset(SampleScenePath, ScenePath))
            scene = EditorSceneManager.OpenScene(ScenePath);
        else
        {
            scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        var levels = new LevelData[3];
        for (int i = 0; i < 3; i++)
            levels[i] = AssetDatabase.LoadAssetAtPath<LevelData>($"Assets/Levels/Level_{i + 1}.asset");

        var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.4f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Hex("#1a1412");

        // ---------- World ----------
        var world = new GameObject("World").transform;

        var bgGo = new GameObject("RoomBackground");
        bgGo.transform.SetParent(world, false);
        var bgSr = bgGo.AddComponent<SpriteRenderer>();
        bgSr.sortingOrder = -100;
        var room = bgGo.AddComponent<RoomBackground>();
        var so = new SerializedObject(room);
        Set(so, "cam", cam);
        Set(so, "sr", bgSr);
        Set(so, "menuSprite", LoadSprite("Assets/Art/Rooms/bg_menu.jpg"));
        Set(so, "finalSprite", LoadSprite("Assets/Art/Rooms/bg_final.jpg"));
        SetArray(so, "roomSprites", new Object[]
        {
            LoadSprite("Assets/Art/Rooms/bg_room1_sunflower.jpg"),
            LoadSprite("Assets/Art/Rooms/bg_room2_bedroom.jpg"),
            LoadSprite("Assets/Art/Rooms/bg_room3_night.jpg")
        });
        so.ApplyModifiedPropertiesWithoutUndo();

        var boardCenter = new GameObject("BoardCenter");
        boardCenter.transform.SetParent(world, false);
        boardCenter.transform.position = new Vector3(-3f, -0.2f, 0f);
        var pieces = new GameObject("Pieces");
        pieces.transform.SetParent(world, false);

        // ---------- Puzzle (Haider's part) ----------
        var puzzle = new GameObject("Puzzle");
        var spawner = puzzle.AddComponent<PieceSpawner>();
        var board = puzzle.AddComponent<PuzzleBoard>();
        var interaction = puzzle.AddComponent<PieceInteraction>();
        var dressing = puzzle.AddComponent<BoardDressing>();

        so = new SerializedObject(spawner);
        Set(so, "boardCenter", boardCenter.transform);
        so.FindProperty("boardWidth").floatValue = 6f;
        Set(so, "pieceParent", pieces.transform);
        so.FindProperty("trayArea").rectValue = new Rect(1.2f, -3.9f, 6.4f, 7.6f);
        so.ApplyModifiedPropertiesWithoutUndo();

        so = new SerializedObject(board);
        SetArray(so, "levels", levels);
        so.FindProperty("loadOnStart").boolValue = false;
        Set(so, "spawner", spawner);
        Set(so, "cam", cam);
        so.FindProperty("boardColor").colorValue = Hex("#ece4d2");
        so.FindProperty("gridColor").colorValue = new Color(0.35f, 0.28f, 0.2f, 0.22f);
        so.FindProperty("cameraMargin").floatValue = 0.9f;
        so.FindProperty("frameAllowance").floatValue = 0.5f;
        so.FindProperty("hudTopReserve").floatValue = 1.5f;
        so.ApplyModifiedPropertiesWithoutUndo();

        so = new SerializedObject(interaction);
        Set(so, "board", board);
        Set(so, "cam", cam);
        so.ApplyModifiedPropertiesWithoutUndo();

        so = new SerializedObject(dressing);
        Set(so, "board", board);
        Set(so, "frameSprite", LoadSprite("Assets/Art/UI/frame_gold.png"));
        Set(so, "trayMatSprite", panelSprite);
        Set(so, "brushStrokeSprite", LoadSprite("Assets/Art/FX/fx_brushstroke.png"));
        Set(so, "sparkleSprite", LoadSprite("Assets/Art/FX/fx_sparkle.png"));
        so.ApplyModifiedPropertiesWithoutUndo();

        // ---------- Systems ----------
        var systems = new GameObject("Systems");
        var game = systems.AddComponent<GameManager>();
        var hints = systems.AddComponent<HintSystem>();
        var audioGo = new GameObject("Audio");
        audioGo.transform.SetParent(systems.transform, false);
        var music = audioGo.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        var sfx = audioGo.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        var audio = audioGo.AddComponent<AudioManager>();

        so = new SerializedObject(hints);
        Set(so, "board", board);
        Set(so, "interaction", interaction);
        Set(so, "dropSprite", LoadSprite("Assets/Art/UI/icon_drop.png"));
        so.ApplyModifiedPropertiesWithoutUndo();

        so = new SerializedObject(audio);
        Set(so, "board", board);
        Set(so, "hints", hints);
        Set(so, "musicSource", music);
        Set(so, "sfxSource", sfx);
        Set(so, "galleryMusic", Clip("music_gallery"));
        Set(so, "nightMusic", Clip("music_night"));
        Set(so, "pickup", Clip("sfx_pickup"));
        Set(so, "rotate", Clip("sfx_rotate"));
        Set(so, "lockClick", Clip("sfx_lock"));
        Set(so, "wrong", Clip("sfx_wrong"));
        Set(so, "wind", Clip("sfx_wind"));
        Set(so, "complete", Clip("sfx_complete"));
        Set(so, "dropAppear", Clip("sfx_drop_appear"));
        Set(so, "dropCollect", Clip("sfx_drop_collect"));
        Set(so, "hint", Clip("sfx_hint"));
        Set(so, "button", Clip("sfx_button"));
        so.ApplyModifiedPropertiesWithoutUndo();

        // ---------- UI ----------
        var canvasGo = new GameObject("Canvas", typeof(RectTransform));
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        var ui = canvasGo.AddComponent<UIManager>();
        var c = canvasGo.transform;

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        var module = es.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();

        // Main menu
        var mainMenu = MakeScreen("MainMenu", c);
        Txt("Title", mainMenu, "Vincent's Canvas", titleFont, 150, Gold, new Vector2(0, 330), new Vector2(1400, 190), true);
        Txt("Subtitle", mainMenu, "A Van Gogh Jigsaw Puzzle Journey", bodyFont, 44, Cream, new Vector2(0, 215), new Vector2(1200, 70), true);
        var story = Panel("Story", mainMenu, new Vector2(0, 75), new Vector2(980, 170));
        Txt("StoryText", story, "A storm has scattered Vincent van Gogh's paintings into colourful fragments. You are the Restorer. " +
            "Put every piece back on the canvas and unlock a memory from Vincent's life.", bodyFont, 31, Ink, Vector2.zero, new Vector2(900, 150), false);
        Btn("PlayButton", mainMenu, "Play", true, new Vector2(0, -95), new Vector2(440, 92), ui.OnPlay);
        Btn("HowToButton", mainMenu, "How to Play", false, new Vector2(0, -200), new Vector2(440, 84), ui.OnHowTo);
        Btn("CreditsButton", mainMenu, "Credits", false, new Vector2(0, -300), new Vector2(440, 84), ui.OnCredits);
        Btn("QuitButton", mainMenu, "Quit", false, new Vector2(0, -400), new Vector2(440, 84), ui.OnQuit);

        // How to play
        var howTo = Overlay("HowTo", c);
        var howPanel = Panel("Panel", howTo, Vector2.zero, new Vector2(1200, 860));
        Txt("Title", howPanel, "How to Play", titleFont, 90, Blue, new Vector2(0, 345), new Vector2(1000, 110), false);
        Txt("Body", howPanel,
            "•  Drag a piece from the tray onto the canvas.\n" +
            "•  A piece locks only in its own spot AND the right way up. A wrong drop just bounces back.\n" +
            "•  Levels 2 and 3: click a piece to select it (white outline), then turn it with R, right-click, the wheel or Rotate.\n" +
            "•  Every 3rd piece you place leaves a paint drop. Click it to collect it.\n" +
            "•  Stuck? Press H or click the palette to spend a drop on a hint.\n" +
            "•  Level 3: the Swirl turns some tray pieces after every 5 pieces you place.\n" +
            "•  No timer and no losing. Esc pauses, and your progress saves automatically.\n" +
            "•  Stars: 3 with no hints, 2 with one or two hints, 1 with more.",
            bodyFont, 33, Ink, new Vector2(0, -15), new Vector2(1060, 560), false, TextAnchor.UpperLeft);
        Btn("BackButton", howPanel, "Back", false, new Vector2(0, -350), new Vector2(320, 80), ui.OnCloseOverlay);

        // Credits
        var credits = Overlay("Credits", c);
        var credPanel = Panel("Panel", credits, Vector2.zero, new Vector2(1200, 880));
        Txt("Title", credPanel, "Credits", titleFont, 90, Blue, new Vector2(0, 355), new Vector2(1000, 110), false);
        Txt("Body", credPanel,
            "Team\n" +
            "Ayesha Liaquat (054)  ·  Game design, level design and balancing\n" +
            "Haider Mushtaq (044)  ·  Lead programmer: puzzle board and pieces\n" +
            "Muhammad Zohaib (040)  ·  Programmer: UI, game manager, save system and hints\n" +
            "Fariha (053)  ·  Artist and UI designer\n" +
            "Muhammad Hammad (049)  ·  Audio, testing and documentation\n\n" +
            "Paintings by Vincent van Gogh (public domain), images from Wikimedia Commons:\n" +
            "Sunflowers (National Gallery, London), The Bedroom (Van Gogh Museum, Amsterdam),\n" +
            "The Starry Night (Museum of Modern Art, New York).\n" +
            "Fonts: Caveat and Patrick Hand (SIL Open Font License).\n" +
            "Gallery art, music and sound effects made for this project. Built with Unity 6.",
            bodyFont, 29, Ink, new Vector2(0, -20), new Vector2(1100, 600), false, TextAnchor.UpperCenter);
        Btn("BackButton", credPanel, "Back", false, new Vector2(0, -365), new Vector2(320, 80), ui.OnCloseOverlay);

        // Level select
        var levelSelect = MakeScreen("LevelSelect", c);
        Txt("Title", levelSelect, "Choose a Room", titleFont, 110, Gold, new Vector2(0, 410), new Vector2(1200, 140), true);
        var levelButtons = new Button[3];
        var levelTitles = new Text[3];
        var levelInfo = new Text[3];
        var levelThumbs = new Image[3];
        var levelLocks = new GameObject[3];
        var levelStars = new Image[9];
        var starFull = LoadSprite("Assets/Art/UI/icon_star.png");
        var starEmpty = LoadSprite("Assets/Art/UI/icon_star_empty.png");
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 580f;
            var card = Btn("Level" + (i + 1) + "Card", levelSelect, "", false, new Vector2(x, 10), new Vector2(520, 650), null);
            card.GetComponent<Image>().sprite = panelSprite;
            UnityEventTools.AddIntPersistentListener(card.onClick, ui.OnLevelCard, i);
            var colors = card.colors;
            colors.disabledColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            card.colors = colors;
            levelButtons[i] = card;

            var thumb = Img("Thumbnail", card.transform, null, Color.white, new Vector2(0, 120), new Vector2(440, 330), false);
            thumb.preserveAspect = true;
            thumb.raycastTarget = false;
            levelThumbs[i] = thumb;
            levelTitles[i] = Txt("Title", card.transform, "Painting", titleFont, 58, Blue, new Vector2(0, -95), new Vector2(480, 75), false);
            levelInfo[i] = Txt("Info", card.transform, "Room", bodyFont, 27, Ink, new Vector2(0, -170), new Vector2(480, 80), false);
            for (int k = 0; k < 3; k++)
            {
                var star = Img("Star" + (k + 1), card.transform, starEmpty, Color.white, new Vector2((k - 1) * 72f, -255), new Vector2(60, 60), false);
                star.raycastTarget = false;
                levelStars[i * 3 + k] = star;
            }
            var lockGo = Img("Locked", card.transform, panelSprite, new Color(0.12f, 0.1f, 0.09f, 0.9f), Vector2.zero, new Vector2(520, 650), true).gameObject;
            Img("LockIcon", lockGo.transform, LoadSprite("Assets/Art/UI/icon_lock.png"), Color.white, new Vector2(0, 70), new Vector2(140, 140), false).raycastTarget = false;
            Txt("LockText", lockGo.transform, "Restore the previous\npainting to open this room", bodyFont, 32, Cream, new Vector2(0, -70), new Vector2(460, 100), false);
            levelLocks[i] = lockGo;
        }
        Btn("BackButton", levelSelect, "Back", false, new Vector2(0, -430), new Vector2(320, 80), ui.OnBackToMenu);

        // HUD
        var hud = MakeScreen("HUD", c);
        var top = Img("TopBar", hud, null, new Color(0.08f, 0.06f, 0.05f, 0.6f), Vector2.zero, Vector2.zero, false).rectTransform;
        top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.pivot = new Vector2(0.5f, 1);
        top.anchoredPosition = Vector2.zero; top.sizeDelta = new Vector2(0, 120);
        var hudTitle = Txt("LevelTitle", top, "Level 1", titleFont, 58, Gold, Vector2.zero, new Vector2(900, 70), true, TextAnchor.MiddleLeft);
        Anchor(hudTitle.rectTransform, new Vector2(0, 1), new Vector2(40, -42));
        var hudRoom = Txt("RoomName", top, "Room", bodyFont, 28, Cream, Vector2.zero, new Vector2(900, 40), true, TextAnchor.MiddleLeft);
        Anchor(hudRoom.rectTransform, new Vector2(0, 1), new Vector2(40, -92));
        var hudProgress = Txt("Progress", top, "Pieces 0 / 9", bodyFont, 44, Cream, new Vector2(0, -60), new Vector2(500, 70), true);
        Anchor(hudProgress.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -60));
        var hintBtn = Btn("HintButton", top, "", false, Vector2.zero, new Vector2(250, 90), ui.OnHint);
        Anchor((RectTransform)hintBtn.transform, new Vector2(1, 1), new Vector2(-330, -60));
        var palette = Img("Palette", hintBtn.transform, LoadSprite("Assets/Art/UI/icon_palette.png"), Color.white, new Vector2(-75, 0), new Vector2(76, 76), false);
        palette.raycastTarget = false;
        var hudDrops = Txt("Drops", hintBtn.transform, "x 2", bodyFont, 42, Cream, new Vector2(20, 2), new Vector2(110, 70), false, TextAnchor.MiddleLeft);
        Txt("Key", hintBtn.transform, "H", bodyFont, 24, Gold, new Vector2(95, -22), new Vector2(40, 30), false);
        var rotateBtn = Btn("RotateButton", top, "Rotate  (R)", false, Vector2.zero, new Vector2(250, 90), ui.OnRotate);
        rotateBtn.GetComponentInChildren<Text>().fontSize = 36;
        Anchor((RectTransform)rotateBtn.transform, new Vector2(1, 1), new Vector2(-610, -60));
        var pauseBtn = Btn("PauseButton", top, "II", false, Vector2.zero, new Vector2(130, 90), ui.OnPause);
        Anchor((RectTransform)pauseBtn.transform, new Vector2(1, 1), new Vector2(-100, -60));
        var hudTip = Txt("Tip", hud, "Tip", bodyFont, 30, Cream, Vector2.zero, new Vector2(1500, 50), true);
        Anchor(hudTip.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 40));
        var toast = Panel("Toast", hud, Vector2.zero, new Vector2(1100, 90));
        Anchor((RectTransform)toast, new Vector2(0.5f, 1), new Vector2(0, -190));
        var toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f; toastGroup.blocksRaycasts = false; toastGroup.interactable = false;
        var toastText = Txt("Text", toast, "Message", bodyFont, 34, Ink, Vector2.zero, new Vector2(1040, 80), false);

        // Pause
        var pause = Overlay("Pause", c);
        var pausePanel = Panel("Panel", pause, Vector2.zero, new Vector2(640, 720));
        Txt("Title", pausePanel, "Paused", titleFont, 96, Blue, new Vector2(0, 270), new Vector2(560, 110), false);
        Btn("ResumeButton", pausePanel, "Resume", true, new Vector2(0, 150), new Vector2(460, 84), ui.OnResume);
        Btn("RestartButton", pausePanel, "Restart Level", false, new Vector2(0, 50), new Vector2(460, 80), ui.OnRestart);
        Btn("LevelSelectButton", pausePanel, "Level Select", false, new Vector2(0, -45), new Vector2(460, 80), ui.OnLevelSelect);
        Btn("MainMenuButton", pausePanel, "Main Menu", false, new Vector2(0, -140), new Vector2(460, 80), ui.OnBackToMenu);
        var soundBtn = Btn("SoundButton", pausePanel, "Sound: On", false, new Vector2(0, -250), new Vector2(460, 80), ui.OnToggleSound);
        var soundLabel = soundBtn.GetComponentInChildren<Text>();

        // Fact card (sits over the empty tray so the finished painting stays visible)
        var fact = MakeScreen("FactCard", c);
        var factPanel = Panel("Panel", fact, Vector2.zero, new Vector2(640, 900));
        Anchor((RectTransform)factPanel, new Vector2(1, 0.5f), new Vector2(-360, -30));
        Txt("Heading", factPanel, "Painting restored!", bodyFont, 34, Ink, new Vector2(0, 385), new Vector2(560, 50), false);
        var factTitle = Txt("Title", factPanel, "Sunflowers", titleFont, 80, Blue, new Vector2(0, 315), new Vector2(580, 100), false);
        var factStars = new Image[3];
        for (int k = 0; k < 3; k++)
        {
            factStars[k] = Img("Star" + (k + 1), factPanel, starEmpty, Color.white, new Vector2((k - 1) * 100f, 215), new Vector2(86, 86), false);
            factStars[k].raycastTarget = false;
        }
        var factMemory = Txt("Memory", factPanel, "Memory", bodyFont, 31, Hex("#7a5410"), new Vector2(0, 110), new Vector2(560, 110), false);
        var factBody = Txt("Fact", factPanel, "Fact", bodyFont, 28, Ink, new Vector2(0, -75), new Vector2(560, 250), false, TextAnchor.UpperCenter);
        var nextBtn = Btn("NextButton", factPanel, "Next Room", true, new Vector2(0, -280), new Vector2(460, 86), ui.OnFactNext);
        var factNextLabel = nextBtn.GetComponentInChildren<Text>();
        Btn("LevelSelectButton", factPanel, "Level Select", false, new Vector2(0, -378), new Vector2(460, 76), ui.OnLevelSelect);

        // Final screen
        var final = MakeScreen("FinalScreen", c);
        Txt("Title", final, "The Gallery is Restored!", titleFont, 120, Gold, new Vector2(0, 400), new Vector2(1600, 150), true);
        var frameSprite = LoadSprite("Assets/Art/UI/frame_gold.png");
        var finalThumbs = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var fr = Img("Frame" + (i + 1), final, frameSprite, Color.white, new Vector2((i - 1) * 540f, 95), new Vector2(480, 380), true);
            fr.raycastTarget = false;
            var th = Img("Painting", fr.transform, null, Color.white, Vector2.zero, new Vector2(384, 284), false);
            th.preserveAspect = true;
            th.raycastTarget = false;
            finalThumbs[i] = th;
        }
        var finalStars = Txt("Stars", final, "Stars collected: 0 / 9", bodyFont, 48, Cream, new Vector2(0, -165), new Vector2(1000, 70), true);
        Txt("Message", final, "Thank you, Restorer. Sunflowers, the Bedroom and the Starry Night hang on their walls again, " +
            "and with them Vincent's memories of Arles and Saint-Remy.", bodyFont, 34, Cream, new Vector2(0, -260), new Vector2(1400, 110), true);
        Btn("PlayAgainButton", final, "Play Again", true, new Vector2(-250, -405), new Vector2(420, 88), ui.OnLevelSelect);
        Btn("MainMenuButton", final, "Main Menu", false, new Vector2(250, -405), new Vector2(420, 88), ui.OnBackToMenu);

        // Wire the UIManager
        so = new SerializedObject(ui);
        Set(so, "game", game);
        Set(so, "audioManager", audio);
        Set(so, "cam", cam);
        Set(so, "mainMenu", mainMenu.gameObject);
        Set(so, "howTo", howTo.gameObject);
        Set(so, "credits", credits.gameObject);
        Set(so, "levelSelect", levelSelect.gameObject);
        Set(so, "hud", hud.gameObject);
        Set(so, "pause", pause.gameObject);
        Set(so, "factCard", fact.gameObject);
        Set(so, "finalScreen", final.gameObject);
        Set(so, "hudLevelTitle", hudTitle);
        Set(so, "hudRoomName", hudRoom);
        Set(so, "hudProgress", hudProgress);
        Set(so, "hudDrops", hudDrops);
        Set(so, "hudTip", hudTip);
        Set(so, "paletteIcon", palette.rectTransform);
        Set(so, "rotateButton", rotateBtn.gameObject);
        Set(so, "toastGroup", toastGroup);
        Set(so, "toastText", toastText);
        SetArray(so, "levelButtons", levelButtons);
        SetArray(so, "levelTitles", levelTitles);
        SetArray(so, "levelInfo", levelInfo);
        SetArray(so, "levelThumbs", levelThumbs);
        SetArray(so, "levelLocks", levelLocks);
        SetArray(so, "levelStars", levelStars);
        Set(so, "factTitle", factTitle);
        Set(so, "factMemory", factMemory);
        Set(so, "factBody", factBody);
        SetArray(so, "factStars", factStars);
        Set(so, "factNextLabel", factNextLabel);
        Set(so, "finalStarsText", finalStars);
        SetArray(so, "finalThumbs", finalThumbs);
        Set(so, "soundLabel", soundLabel);
        Set(so, "starFull", starFull);
        Set(so, "starEmpty", starEmpty);
        so.ApplyModifiedPropertiesWithoutUndo();

        // Wire the GameManager
        so = new SerializedObject(game);
        Set(so, "board", board);
        Set(so, "interaction", interaction);
        Set(so, "hints", hints);
        Set(so, "ui", ui);
        Set(so, "audioManager", audio);
        Set(so, "room", room);
        Set(so, "cursorTexture", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/UI/cursor_brush.png"));
        so.ApplyModifiedPropertiesWithoutUndo();

        // Start on the main menu: every other screen hidden
        foreach (var s in new Component[] { howTo, credits, levelSelect, hud, pause, fact, final })
            s.gameObject.SetActive(false);

        MainMenuStyle.Apply();   // painted main menu: swirl background, gilded panel and buttons
        AddPlayerComforts();     // settings, confirm dialog, safe area, version label

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        // Build settings and player settings
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "Vincent's Canvas";
        PlayerSettings.companyName = "Vincents Canvas Team";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.vincentscanvas.game");
        AssetDatabase.SaveAssets();

        Selection.activeGameObject = systems;
        Debug.Log("[Vincent's Canvas] Game scene built: " + ScenePath + ". Press Play to start from the main menu.");
    }

    // ======================= Player comforts =======================
    // Adds to the open Game scene (only if missing): a Settings screen (music and effects volume,
    // fullscreen, reset progress), a Yes / Cancel confirmation dialog, a settings button and version
    // label on the main menu, Settings in the pause menu, and safe-area handling for phones.

    [MenuItem("Vincent's Canvas/Add Settings and Dialogs")]
    public static void AddPlayerComfortsToGameScene()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        AddPlayerComforts();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Vincent's Canvas] Settings and dialogs added.");
    }

    public static void AddPlayerComforts()
    {
        titleFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Caveat.ttf");
        bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/PatrickHand-Regular.ttf");
        panelSprite = LoadSprite("Assets/Art/UI/ui_panel.png");
        yellowButton = LoadSprite("Assets/Art/UI/ui_button_yellow.png");
        blueButton = LoadSprite("Assets/Art/UI/ui_button_blue.png");
        foreach (var path in new[] { "Assets/Art/UI/icon_settings.png", "Assets/Art/UI/slider_track.png", "Assets/Art/UI/slider_fill.png", "Assets/Art/UI/slider_handle.png" })
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.spriteBorder = path.Contains("slider_track") || path.Contains("slider_fill") ? new Vector4(22, 0, 22, 0) : Vector4.zero;
            ti.SaveAndReimport();
        }

        var canvasGo = GameObject.Find("Canvas");
        var ui = canvasGo.GetComponent<UIManager>();
        var c = canvasGo.transform;
        var so = new SerializedObject(ui);

        // ---- Settings screen ----
        var settings = c.Find("Settings") as RectTransform;
        if (settings == null)
        {
            settings = Overlay("Settings", c);
            var panel = Panel("Panel", settings, Vector2.zero, new Vector2(820, 760));
            Txt("Title", panel, "Settings", titleFont, 96, Blue, new Vector2(0, 285), new Vector2(700, 120), false);
            Txt("MusicLabel", panel, "Music", bodyFont, 40, Ink, new Vector2(-200, 150), new Vector2(300, 60), false, TextAnchor.MiddleLeft);
            var music = MakeSlider("MusicSlider", panel, new Vector2(110, 150), ui.OnMusicVolume);
            Txt("SfxLabel", panel, "Sound effects", bodyFont, 40, Ink, new Vector2(-200, 50), new Vector2(300, 60), false, TextAnchor.MiddleLeft);
            var sfx = MakeSlider("SfxSlider", panel, new Vector2(110, 50), ui.OnSfxVolume);
            var full = Btn("FullscreenButton", panel, "Fullscreen: On", false, new Vector2(0, -60), new Vector2(520, 84), ui.OnToggleFullscreen);
            Btn("ResetButton", panel, "Reset Progress", false, new Vector2(0, -160), new Vector2(520, 84), ui.OnResetProgress);
            Btn("BackButton", panel, "Back", true, new Vector2(0, -280), new Vector2(360, 88), ui.OnCloseSettings);
            settings.gameObject.SetActive(false);
            Set(so, "settings", settings.gameObject);
            Set(so, "musicSlider", music);
            Set(so, "sfxSlider", sfx);
            Set(so, "fullscreenButton", full.gameObject);
            Set(so, "fullscreenLabel", full.GetComponentInChildren<Text>());
        }

        // ---- Confirmation dialog (always on top) ----
        var confirm = c.Find("Confirm") as RectTransform;
        if (confirm == null)
        {
            confirm = Overlay("Confirm", c);
            var panel = Panel("Panel", confirm, Vector2.zero, new Vector2(860, 440));
            var text = Txt("Message", panel, "Are you sure?", bodyFont, 40, Ink, new Vector2(0, 70), new Vector2(760, 180), false);
            var yes = Btn("YesButton", panel, "Yes", true, new Vector2(-165, -125), new Vector2(290, 88), ui.OnConfirmYes);
            Btn("NoButton", panel, "Cancel", false, new Vector2(165, -125), new Vector2(290, 88), ui.OnConfirmNo);
            confirm.gameObject.SetActive(false);
            Set(so, "confirm", confirm.gameObject);
            Set(so, "confirmText", text);
            Set(so, "confirmYesLabel", yes.GetComponentInChildren<Text>());
        }
        confirm.SetAsLastSibling();

        // ---- Main menu: settings button (bottom left) and version label (bottom right) ----
        var menu = c.Find("MainMenu");
        if (menu.Find("SettingsButton") == null)
        {
            var icon = Img("SettingsButton", menu, LoadSprite("Assets/Art/UI/icon_settings.png"), Color.white, Vector2.zero, new Vector2(110, 110), false);
            Anchor(icon.rectTransform, new Vector2(0, 0), new Vector2(50, 90));
            var b = icon.gameObject.AddComponent<Button>();
            var colors = b.colors; colors.highlightedColor = new Color(1f, 0.95f, 0.8f); colors.pressedColor = new Color(0.8f, 0.75f, 0.6f); b.colors = colors;
            UnityEventTools.AddPersistentListener(b.onClick, ui.OnSettings);
        }
        if (menu.Find("Version") == null)
        {
            var v = Txt("Version", menu, "v1.0", bodyFont, 30, new Color(0.96f, 0.92f, 0.83f, 0.7f), Vector2.zero, new Vector2(240, 50), true, TextAnchor.MiddleRight);
            v.rectTransform.anchorMin = v.rectTransform.anchorMax = new Vector2(1, 0);
            v.rectTransform.pivot = new Vector2(1, 0.5f);
            v.rectTransform.anchoredPosition = new Vector2(-40, 50);
            Set(so, "versionText", v);
        }

        // ---- Pause menu: the Sound button becomes Settings ----
        var sound = c.Find("Pause/Panel/SoundButton");
        if (sound != null)
        {
            sound.name = "SettingsButton";
            var b = sound.GetComponent<Button>();
            b.onClick = new Button.ButtonClickedEvent();
            UnityEventTools.AddPersistentListener(b.onClick, ui.OnSettings);
            sound.GetComponentInChildren<Text>().text = "Settings";
            Set(so, "soundLabel", null);
        }

        // ---- Phones: keep the HUD, level select and fact card out of notches ----
        foreach (var name in new[] { "HUD", "LevelSelect", "FactCard" })
        {
            var t = c.Find(name);
            if (t != null && t.GetComponent<SafeArea>() == null) t.gameObject.AddComponent<SafeArea>();
        }

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Slider MakeSlider(string name, Transform parent, Vector2 pos, UnityAction<float> onChange)
    {
        var root = new GameObject(name, typeof(RectTransform));
        root.transform.SetParent(parent, false);
        var rt = (RectTransform)root.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(400, 46);

        var track = Img("Background", root.transform, LoadSprite("Assets/Art/UI/slider_track.png"), Color.white, Vector2.zero, Vector2.zero, true);
        Stretch(track.rectTransform, Vector2.zero);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(root.transform, false);
        Stretch((RectTransform)fillArea.transform, Vector2.zero);
        var fill = Img("Fill", fillArea.transform, LoadSprite("Assets/Art/UI/slider_fill.png"), Color.white, Vector2.zero, Vector2.zero, true);
        Stretch(fill.rectTransform, Vector2.zero);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(root.transform, false);
        Stretch((RectTransform)handleArea.transform, new Vector2(28, 0));
        var handle = Img("Handle", handleArea.transform, LoadSprite("Assets/Art/UI/slider_handle.png"), Color.white, Vector2.zero, new Vector2(64, 64), false);
        handle.rectTransform.anchorMin = new Vector2(0, 0.5f);
        handle.rectTransform.anchorMax = new Vector2(0, 0.5f);

        var slider = root.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f; slider.maxValue = 1f; slider.value = 1f;
        UnityEventTools.AddPersistentListener(slider.onValueChanged, onChange);
        return slider;
    }

    static void Stretch(RectTransform rt, Vector2 inset)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset.x, inset.y); rt.offsetMax = new Vector2(-inset.x, -inset.y);
    }

    // ======================= Import settings =======================

    static void ImportSettings()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            string file = Path.GetFileNameWithoutExtension(path);

            if (file == "cursor_brush")
            {
                ti.textureType = TextureImporterType.Cursor;
                ti.isReadable = true;
                ti.mipmapEnabled = false;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
                continue;
            }

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);

            int border = file == "frame_gold" ? 48 : file == "ui_panel" ? 44 : file.StartsWith("ui_button") && !file.Contains("ornate") ? 36 : 0;
            ti.spriteBorder = new Vector4(border, border, border, border);
            ti.SaveAndReimport();
        }

        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ai = AssetImporter.GetAtPath(path) as AudioImporter;
            if (ai == null) continue;
            var s = ai.defaultSampleSettings;
            bool isMusic = Path.GetFileName(path).StartsWith("music_");
            s.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = isMusic ? 0.6f : 0.8f;
            ai.defaultSampleSettings = s;
            ai.SaveAndReimport();
        }
    }

    static void FillLevelStory()
    {
        string[] rooms = { "The Sunflower Room", "The Yellow House Room", "The Night Sky Room" };
        string[] memories =
        {
            "Memory unlocked: Vincent's love of sunflowers in sunny Arles.",
            "Memory unlocked: his small bedroom in the Yellow House.",
            "Memory unlocked: the night sky he watched from his window at Saint-Remy."
        };
        for (int i = 0; i < 3; i++)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelData>($"Assets/Levels/Level_{i + 1}.asset");
            if (level == null) continue;
            level.roomName = rooms[i];
            level.memoryText = memories[i];
            EditorUtility.SetDirty(level);
        }
        AssetDatabase.SaveAssets();
    }

    // ======================= UI helpers =======================

    static RectTransform MakeScreen(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    // A full-screen dark layer that also blocks clicks to things behind it
    static RectTransform Overlay(string name, Transform parent)
    {
        var rt = MakeScreen(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(0.05f, 0.04f, 0.03f, 0.65f);
        return rt;
    }

    static RectTransform Panel(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var img = Img(name, parent, panelSprite, Color.white, pos, size, true);
        return img.rectTransform;
    }

    static Image Img(string name, Transform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size, bool sliced)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        if (sliced && sprite != null) img.type = Image.Type.Sliced;
        var rt = img.rectTransform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return img;
    }

    static Text Txt(string name, Transform parent, string text, Font font, int size, Color color, Vector2 pos, Vector2 box, bool shadow, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.text = text;
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.lineSpacing = 1.05f;
        var rt = t.rectTransform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        if (shadow)
        {
            var s = go.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.75f);
            s.effectDistance = new Vector2(3f, -3f);
        }
        return t;
    }

    static Button Btn(string name, Transform parent, string label, bool primary, Vector2 pos, Vector2 size, UnityAction action)
    {
        var img = Img(name, parent, primary ? yellowButton : blueButton, Color.white, pos, size, true);
        var b = img.gameObject.AddComponent<Button>();
        var colors = b.colors;
        colors.highlightedColor = new Color(1f, 0.95f, 0.85f);
        colors.pressedColor = new Color(0.85f, 0.8f, 0.7f);
        b.colors = colors;
        if (action != null) UnityEventTools.AddPersistentListener(b.onClick, action);
        if (!string.IsNullOrEmpty(label))
            Txt("Label", img.transform, label, bodyFont, Mathf.RoundToInt(size.y * 0.46f), primary ? Ink : Cream, Vector2.zero, size, false);
        return b;
    }

    static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        if (anchor.x == 0f) { rt.pivot = new Vector2(0f, 0.5f); }
    }

    // ======================= Misc helpers =======================

    static Sprite LoadSprite(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogWarning("[Vincent's Canvas] Sprite not found: " + path);
        return s;
    }

    static AudioClip Clip(string name)
    {
        var a = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/{name}.wav");
        if (a == null) Debug.LogWarning("[Vincent's Canvas] Audio not found: " + name);
        return a;
    }

    static void Set(SerializedObject so, string prop, Object value)
    {
        var p = so.FindProperty(prop);
        if (p == null) { Debug.LogError($"[Vincent's Canvas] '{prop}' not found on {so.targetObject.GetType().Name}"); return; }
        p.objectReferenceValue = value;
    }

    static void SetArray(SerializedObject so, string prop, Object[] values)
    {
        var p = so.FindProperty(prop);
        if (p == null) { Debug.LogError($"[Vincent's Canvas] '{prop}' not found on {so.targetObject.GetType().Name}"); return; }
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var col);
        return col;
    }
}
