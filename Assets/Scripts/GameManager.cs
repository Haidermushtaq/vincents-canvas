using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum GameState { MainMenu, LevelSelect, Playing, Paused, LevelComplete, Final }

// Runs the whole game: which screen is showing, starting and finishing levels,
// unlocking the next room, star ratings and saving progress automatically.
//   Esc / Android back  close a dialog, pause / resume, go back   H  use a paint drop for a hint
public class GameManager : MonoBehaviour
{
    [SerializeField] PuzzleBoard board;
    [SerializeField] PieceInteraction interaction;
    [SerializeField] HintSystem hints;
    [SerializeField] UIManager ui;
    [SerializeField] AudioManager audioManager;
    [SerializeField] RoomBackground room;

    [Header("Feel")]
    [SerializeField] Texture2D cursorTexture;                      // the Restorer's paintbrush
    [SerializeField] Vector2 cursorHotspot = new Vector2(6f, 6f);
    [SerializeField] float factCardDelay = 2.2f;                   // time to enjoy the finished painting first

    public GameState State { get; private set; }
    public LevelData GetLevel(int index) => board.GetLevel(index);

    bool rotateTipShown, dropTipShown;

    void OnEnable()
    {
        board.PieceLocked += OnPieceLocked;
        board.PuzzleCompleted += OnPuzzleCompleted;
        board.SwirlHappened += OnSwirl;
        board.WrongPlacement += OnWrong;
        hints.DropsChanged += ui.UpdateDrops;
        hints.DropAppeared += OnDropAppeared;
        hints.NoDropsLeft += OnNoDrops;
        hints.HintUsed += OnHintUsed;
    }

    void OnDisable()
    {
        board.PieceLocked -= OnPieceLocked;
        board.PuzzleCompleted -= OnPuzzleCompleted;
        board.SwirlHappened -= OnSwirl;
        board.WrongPlacement -= OnWrong;
        hints.DropsChanged -= ui.UpdateDrops;
        hints.DropAppeared -= OnDropAppeared;
        hints.NoDropsLeft -= OnNoDrops;
        hints.HintUsed -= OnHintUsed;
    }

    void Start()
    {
        if (cursorTexture != null) Cursor.SetCursor(cursorTexture, cursorHotspot, CursorMode.Auto);
        if (Application.isMobilePlatform)
        {
            Application.targetFrameRate = 60;               // phones default to 30 fps; dragging feels smoother at 60
            Screen.sleepTimeout = SleepTimeout.NeverSleep;  // don't dim the screen while the player is thinking
        }
        hints.PaletteWorldPosition = ui.PaletteWorldPosition;
        OpenMainMenu();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        // Esc on a computer, the back button on Android
        if (kb.escapeKey.wasPressedThisFrame)
        {
            if (ui.CloseTopOverlay()) { }
            else if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
            else if (State == GameState.LevelSelect || State == GameState.Final) OpenMainMenu();
            else if (State == GameState.MainMenu) ui.OnQuit();
        }

        if (kb.hKey.wasPressedThisFrame && State == GameState.Playing && !ui.IsOverlayOpen) UseHint();

#if UNITY_EDITOR
        // Editor-only shortcut: F9 resets all progress
        if (kb.f9Key.wasPressedThisFrame)
        {
            SaveSystem.ResetAll();
            Debug.Log("[Vincent's Canvas] All progress reset.");
            if (State == GameState.LevelSelect) ui.ShowLevelSelect();
        }

        // Editor-only shortcut for testing: F10 locks one piece
        if (kb.f10Key.wasPressedThisFrame && State == GameState.Playing) board.DebugLockRandom();
#endif
    }

    // ======================= Screens =======================

    public void OpenMainMenu()
    {
        SaveInProgress();
        board.ClearBoard();
        State = GameState.MainMenu;
        interaction.InputEnabled = false;
        room.ShowMenu();
        ui.ShowMainMenu();
        audioManager.PlayGalleryMusic();
    }

    public void OpenLevelSelect()
    {
        SaveInProgress();
        board.ClearBoard();
        State = GameState.LevelSelect;
        interaction.InputEnabled = false;
        room.ShowMenu();
        ui.ShowLevelSelect();
        audioManager.PlayGalleryMusic();
    }

    public void OpenFinal()
    {
        board.ClearBoard();
        State = GameState.Final;
        interaction.InputEnabled = false;
        room.ShowFinal();
        int total = 0;
        for (int i = 0; i < board.LevelCount; i++) total += SaveSystem.GetStars(i);
        ui.ShowFinal(total, board.LevelCount * 3);
        audioManager.PlayGalleryMusic();
        audioManager.PlayComplete();
    }

    // ======================= Playing =======================

    public void StartLevel(int index)
    {
        var level = board.GetLevel(index);
        if (level == null || index > SaveSystem.UnlockedLevel) return;

        // Resume a half-finished puzzle of this level if there is one
        bool resumed = false;
        var progress = SaveSystem.LoadProgress();
        if (progress != null && progress.board != null && progress.board.levelIndex == index)
        {
            resumed = board.LoadFromSave(progress.board) && !board.IsComplete;
            if (resumed) hints.SetState(progress.drops, progress.hintsUsed);
        }
        if (!resumed)
        {
            SaveSystem.ClearProgress();
            board.LoadLevel(index);
        }

        State = GameState.Playing;
        interaction.InputEnabled = true;
        room.ShowRoom(index);
        ui.ShowHUD(level, index);
        ui.UpdateProgress(board.LockedCount, board.TotalPieces);
        ui.UpdateDrops(hints.Drops);
        if (level.swirlEnabled) audioManager.PlayNightMusic(); else audioManager.PlayGalleryMusic();
        ui.Toast(resumed ? "Welcome back! Your progress was saved." : level.roomName, 2.5f);
    }

    public void Pause()
    {
        if (State != GameState.Playing) return;
        State = GameState.Paused;
        interaction.Cancel();
        interaction.InputEnabled = false;
        ui.ShowPause(true);
        SaveInProgress();
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        State = GameState.Playing;
        interaction.InputEnabled = true;
        ui.ShowPause(false);
    }

    // Same painting, pieces reshuffled, drops and hints reset
    public void RestartLevel()
    {
        if (board.CurrentLevel == null) return;
        SaveSystem.ClearProgress();
        board.RestartLevel();
        State = GameState.Playing;
        interaction.InputEnabled = true;
        ui.ShowPause(false);
        ui.UpdateProgress(board.LockedCount, board.TotalPieces);
    }

    public void UseHint()
    {
        if (State == GameState.Playing) hints.UseHint();
    }

    // HUD Rotate button: turns only the piece the player clicked
    public void RotateSelected()
    {
        if (State != GameState.Playing) return;
        if (!interaction.RotateSelected(-1))
            ui.Toast($"{UIManager.Tap} a piece first, then rotate it.", 2.5f);
    }

    public void NextAfterComplete()
    {
        int next = board.CurrentLevelIndex + 1;
        if (next >= board.LevelCount) OpenFinal();
        else StartLevel(next);
    }

    public void QuitGame()
    {
        SaveInProgress();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ======================= Board events =======================

    void OnPieceLocked(PuzzlePiece _)
    {
        ui.UpdateProgress(board.LockedCount, board.TotalPieces);
        if (!board.IsComplete) SaveInProgress();
    }

    void OnPuzzleCompleted(LevelData level)
    {
        State = GameState.LevelComplete;
        interaction.InputEnabled = false;

        int index = board.CurrentLevelIndex;
        int stars = hints.StarsForCurrentLevel;
        SaveSystem.SetStars(index, stars);
        if (index + 1 < board.LevelCount && index + 1 > SaveSystem.UnlockedLevel) SaveSystem.UnlockedLevel = index + 1;
        SaveSystem.ClearProgress();

        StartCoroutine(ShowFactCardLater(level, stars, index >= board.LevelCount - 1));
    }

    IEnumerator ShowFactCardLater(LevelData level, int stars, bool isLast)
    {
        yield return new WaitForSeconds(factCardDelay);
        if (State == GameState.LevelComplete) ui.ShowFactCard(level, stars, isLast);
    }

    void OnSwirl(List<PuzzlePiece> _) => ui.Toast("Whoosh! The Swirl turned some pieces in the tray.", 2.5f);

    void OnWrong(PuzzlePiece piece)
    {
        if (!rotateTipShown && board.RotationEnabled && piece.RotationSteps != 0)
        {
            rotateTipShown = true;
            ui.Toast(UIManager.IsTouch
                ? "Tip: a piece only fits the right way up. Tap it, then press Rotate."
                : "Tip: a piece only fits the right way up. Click it, then press R or the Rotate button.", 3.5f);
        }
    }

    void OnDropAppeared()
    {
        if (dropTipShown) return;
        dropTipShown = true;
        ui.Toast($"A paint drop appeared! {UIManager.Tap} it to put it in your palette.", 3f);
    }

    void OnNoDrops() => ui.Toast("No paint drops yet. Every 3rd piece you place gives one.", 3f);
    void OnHintUsed() => ui.Toast("The glowing piece belongs where its ghost appears.", 2.5f);

    // ======================= Saving =======================

    void SaveInProgress()
    {
        if (board == null || board.CurrentLevel == null || board.IsComplete) return;
        if (State != GameState.Playing && State != GameState.Paused) return;

        if (board.LockedCount == 0)
        {
            SaveSystem.ClearProgress();
            return;
        }
        SaveSystem.SaveProgress(new SaveSystem.Progress
        {
            board = board.GetSaveData(),
            drops = hints.Drops,
            hintsUsed = hints.HintsUsed
        });
    }

    // Phones: save when the app goes to the background, and come back to the pause menu
    void OnApplicationPause(bool paused)
    {
        if (!paused) return;
        SaveInProgress();
        if (Application.isMobilePlatform && State == GameState.Playing) Pause();
    }

    void OnApplicationQuit() => SaveInProgress();
}
