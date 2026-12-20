using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// All the screens: main menu, how to play, credits, settings, level select, HUD, pause, fact card,
// final screen and the Yes / Cancel confirmation dialog.
// The screens are real objects under the Canvas in the Hierarchy, so you can move and restyle them.
// Buttons call the public On... methods below (see each Button's On Click list in the Inspector).
public class UIManager : MonoBehaviour
{
    [Header("Systems")]
    [SerializeField] GameManager game;
    [SerializeField] AudioManager audioManager;
    [SerializeField] Camera cam;

    [Header("Screens")]
    [SerializeField] GameObject mainMenu;
    [SerializeField] GameObject howTo;
    [SerializeField] GameObject credits;
    [SerializeField] GameObject levelSelect;
    [SerializeField] GameObject hud;
    [SerializeField] GameObject pause;
    [SerializeField] GameObject factCard;
    [SerializeField] GameObject finalScreen;

    [Header("HUD")]
    [SerializeField] Text hudLevelTitle;
    [SerializeField] Text hudRoomName;
    [SerializeField] Text hudProgress;
    [SerializeField] Text hudDrops;
    [SerializeField] Text hudTip;
    [SerializeField] RectTransform paletteIcon;
    [SerializeField] GameObject rotateButton;
    [SerializeField] CanvasGroup toastGroup;
    [SerializeField] Text toastText;

    [Header("Level select")]
    [SerializeField] Button[] levelButtons;
    [SerializeField] Text[] levelTitles;
    [SerializeField] Text[] levelInfo;
    [SerializeField] Image[] levelThumbs;
    [SerializeField] GameObject[] levelLocks;
    [SerializeField] Image[] levelStars;          // 3 per level

    [Header("Fact card")]
    [SerializeField] Text factTitle;
    [SerializeField] Text factMemory;
    [SerializeField] Text factBody;
    [SerializeField] Image[] factStars;
    [SerializeField] Text factNextLabel;

    [Header("Final screen")]
    [SerializeField] Text finalStarsText;
    [SerializeField] Image[] finalThumbs;

    [Header("Pause")]
    [SerializeField] Text soundLabel;           // older scenes only; the pause menu now opens Settings

    [Header("Settings")]
    [SerializeField] GameObject settings;
    [SerializeField] Slider musicSlider;
    [SerializeField] Slider sfxSlider;
    [SerializeField] GameObject fullscreenButton;
    [SerializeField] Text fullscreenLabel;

    [Header("Confirm dialog")]
    [SerializeField] GameObject confirm;
    [SerializeField] Text confirmText;
    [SerializeField] Text confirmYesLabel;

    [Header("Main menu")]
    [SerializeField] Text versionText;

    [Header("Sprites")]
    [SerializeField] Sprite starFull;
    [SerializeField] Sprite starEmpty;

    readonly Dictionary<Texture2D, Sprite> thumbCache = new Dictionary<Texture2D, Sprite>();
    Coroutine toastCo, starsCo;
    Action pendingConfirm;

    // True on phones and tablets: instructions then say "tap" and leave out keyboard keys
    public static bool IsTouch => Application.isMobilePlatform || (Touchscreen.current != null && Mouse.current == null);
    public static string Tap => IsTouch ? "Tap" : "Click";
    static bool IsDesktop => Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.OSXPlayer
                          || Application.platform == RuntimePlatform.LinuxPlayer || Application.isEditor;

    void Awake()
    {
        if (versionText) versionText.text = "v" + Application.version;
        if (settings) settings.SetActive(false);
        if (confirm) confirm.SetActive(false);

        // There is nothing to quit to in a browser
        if (Application.platform == RuntimePlatform.WebGLPlayer && mainMenu)
        {
            var quit = mainMenu.transform.Find("QuitButton");
            if (quit) quit.gameObject.SetActive(false);
        }

        if (IsTouch) UseTouchWording();
    }

    // Phones: no keyboard keys or mouse words in the help and the HUD
    void UseTouchWording()
    {
        var body = howTo ? howTo.transform.Find("Panel/Body")?.GetComponent<Text>() : null;
        if (body)
            body.text =
                "•  Drag a piece from the tray onto the canvas.\n" +
                "•  A piece locks only in its own spot AND the right way up. A wrong drop just bounces back.\n" +
                "•  Levels 2 and 3: tap a piece to select it (white outline), then press Rotate to turn it.\n" +
                "•  Every 3rd piece you place leaves a paint drop. Tap it to collect it.\n" +
                "•  Stuck? Tap the palette to spend a drop on a hint.\n" +
                "•  Level 3: the Swirl turns some tray pieces after every 5 pieces you place.\n" +
                "•  No timer and no losing. Your progress saves automatically.\n" +
                "•  Stars: 3 with no hints, 2 with one or two hints, 1 with more.";
        var rotateLabel = rotateButton ? rotateButton.GetComponentInChildren<Text>() : null;
        if (rotateLabel) rotateLabel.text = "Rotate";
        var key = paletteIcon ? paletteIcon.parent.Find("Key") : null;
        if (key) key.gameObject.SetActive(false);
    }

    // ======================= Showing screens =======================

    void ShowOnly(params GameObject[] screens)
    {
        foreach (var s in new[] { mainMenu, howTo, credits, levelSelect, hud, pause, factCard, finalScreen })
            if (s) s.SetActive(false);
        foreach (var s in screens)
            if (s) s.SetActive(true);
        if (toastGroup) toastGroup.alpha = 0f;
    }

    public void ShowMainMenu() => ShowOnly(mainMenu);

    public void ShowLevelSelect()
    {
        ShowOnly(levelSelect);
        int unlocked = SaveSystem.UnlockedLevel;
        for (int i = 0; i < levelButtons.Length; i++)
        {
            var level = game.GetLevel(i);
            bool open = level != null && i <= unlocked;
            levelButtons[i].interactable = open;
            if (levelLocks[i]) levelLocks[i].SetActive(!open);
            if (level == null) continue;

            levelTitles[i].text = level.paintingTitle;
            string twist = level.swirlEnabled ? "Rotation + the Swirl" : level.rotationEnabled ? "Rotation" : "Tutorial";
            levelInfo[i].text = $"{level.roomName}\n{level.gridSize} x {level.gridSize} pieces  ·  {twist}";
            levelThumbs[i].sprite = Thumb(level.painting);
            levelThumbs[i].preserveAspect = true;

            int stars = SaveSystem.GetStars(i);
            for (int k = 0; k < 3; k++)
            {
                var img = levelStars[i * 3 + k];
                img.sprite = k < stars ? starFull : starEmpty;
            }
        }
    }

    public void ShowHUD(LevelData level, int index)
    {
        ShowOnly(hud);
        hudLevelTitle.text = $"Level {index + 1}  ·  {level.paintingTitle}";
        hudRoomName.text = level.roomName;
        if (rotateButton) rotateButton.SetActive(level.rotationEnabled);
        string turn = IsTouch ? "Tap a piece, then press Rotate." : "Click a piece, then turn it with R, right-click, the wheel or Rotate.";
        hudTip.text = level.swirlEnabled
            ? turn + " Watch out for the Swirl!"
            : level.rotationEnabled
                ? "Some pieces arrive turned. " + turn
                : "Drag pieces onto the canvas. Glowing pieces belong on the edges.";
    }

    public void UpdateProgress(int locked, int total)
    {
        if (hudProgress) hudProgress.text = $"Pieces  {locked} / {total}";
    }

    public void UpdateDrops(int drops)
    {
        if (hudDrops) hudDrops.text = "x " + drops;
    }

    public void ShowPause(bool show)
    {
        if (pause) pause.SetActive(show);
        UpdateSoundLabel();
    }

    public void ShowFactCard(LevelData level, int stars, bool isLast)
    {
        ShowOnly(hud, factCard);
        factTitle.text = level.paintingTitle;
        factMemory.text = level.memoryText;
        factBody.text = level.factText;
        factNextLabel.text = isLast ? "Finish" : "Next Room";
        if (starsCo != null) StopCoroutine(starsCo);
        starsCo = StartCoroutine(PopStars(factStars, stars));
    }

    public void ShowFinal(int totalStars, int maxStars)
    {
        ShowOnly(finalScreen);
        finalStarsText.text = $"Stars collected:  {totalStars} / {maxStars}";
        for (int i = 0; i < finalThumbs.Length; i++)
        {
            var level = game.GetLevel(i);
            if (level == null) continue;
            finalThumbs[i].sprite = Thumb(level.painting);
            finalThumbs[i].preserveAspect = true;
        }
    }

    // A short message near the top of the screen that fades away
    public void Toast(string message, float seconds = 2.5f)
    {
        if (!toastGroup || !toastText) return;
        if (toastCo != null) StopCoroutine(toastCo);
        toastCo = StartCoroutine(ToastRoutine(message, seconds));
    }

    IEnumerator ToastRoutine(string message, float seconds)
    {
        toastText.text = message;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.2f) { toastGroup.alpha = t; yield return null; }
        toastGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(seconds);
        for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.4f) { toastGroup.alpha = t; yield return null; }
        toastGroup.alpha = 0f;
        toastCo = null;
    }

    IEnumerator PopStars(Image[] images, int stars)
    {
        foreach (var img in images) { img.sprite = starEmpty; img.transform.localScale = Vector3.one; }
        yield return new WaitForSecondsRealtime(0.3f);
        for (int i = 0; i < images.Length && i < stars; i++)
        {
            images[i].sprite = starFull;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.25f)
            {
                float s = 1f + 0.35f * Mathf.Sin(t * Mathf.PI);
                images[i].transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            images[i].transform.localScale = Vector3.one;
        }
        starsCo = null;
    }

    // Where collected paint drops fly to: the palette in the HUD, in world space
    public Vector3 PaletteWorldPosition()
    {
        if (!paletteIcon || !cam) return Vector3.zero;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, paletteIcon.position);
        var w = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        w.z = 0f;
        return w;
    }

    Sprite Thumb(Texture2D tex)
    {
        if (tex == null) return null;
        if (!thumbCache.TryGetValue(tex, out var s) || s == null)
        {
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            thumbCache[tex] = s;
        }
        return s;
    }

    void UpdateSoundLabel()
    {
        if (soundLabel && audioManager) soundLabel.text = audioManager.SoundOn ? "Sound: On" : "Sound: Off";
    }

    void Click()
    {
        if (audioManager) audioManager.PlayButton();
    }

    // ======================= Button handlers =======================

    public void OnPlay() { Click(); game.OpenLevelSelect(); }
    public void OnHowTo() { Click(); ShowOnly(mainMenu, howTo); }
    public void OnCredits() { Click(); ShowOnly(mainMenu, credits); }
    public void OnCloseOverlay() { Click(); ShowOnly(mainMenu); }
    public void OnQuit() { Click(); Ask("Quit the game?\nYour progress is saved.", "Quit", game.QuitGame); }
    public void OnLevelCard(int index) { Click(); game.StartLevel(index); }
    public void OnBackToMenu() { Click(); game.OpenMainMenu(); }
    public void OnHint() { game.UseHint(); }
    public void OnRotate() { game.RotateSelected(); }
    public void OnPause() { Click(); game.Pause(); }
    public void OnResume() { Click(); game.Resume(); }
    public void OnRestart() { Click(); Ask("Restart this painting?\nThe placed pieces go back to the tray.", "Restart", game.RestartLevel); }
    public void OnLevelSelect() { Click(); game.OpenLevelSelect(); }
    public void OnToggleSound()
    {
        if (audioManager) audioManager.SetSound(!audioManager.SoundOn);
        Click();
        UpdateSoundLabel();
    }
    public void OnFactNext() { Click(); game.NextAfterComplete(); }

    public bool IsOverlayOpen => (howTo && howTo.activeSelf) || (credits && credits.activeSelf)
                              || (settings && settings.activeSelf) || (confirm && confirm.activeSelf);

    // Esc / Android back: closes the top-most dialog. Returns false when nothing was open.
    public bool CloseTopOverlay()
    {
        if (confirm && confirm.activeSelf) { OnConfirmNo(); return true; }
        if (settings && settings.activeSelf) { OnCloseSettings(); return true; }
        if ((howTo && howTo.activeSelf) || (credits && credits.activeSelf)) { OnCloseOverlay(); return true; }
        return false;
    }

    // ======================= Settings =======================

    public void OnSettings()
    {
        Click();
        if (!settings) return;
        if (musicSlider && audioManager) musicSlider.SetValueWithoutNotify(audioManager.MusicLevel);
        if (sfxSlider && audioManager) sfxSlider.SetValueWithoutNotify(audioManager.SfxLevel);
        if (fullscreenButton) fullscreenButton.SetActive(IsDesktop);
        UpdateFullscreenLabel(Screen.fullScreen);
        settings.SetActive(true);
        settings.transform.SetAsLastSibling();
        if (confirm) confirm.transform.SetAsLastSibling();
    }

    public void OnCloseSettings() { Click(); if (settings) settings.SetActive(false); }
    public void OnMusicVolume(float value) { if (audioManager) audioManager.SetMusicLevel(value); }
    public void OnSfxVolume(float value) { if (audioManager) audioManager.SetSfxLevel(value); }

    public void OnToggleFullscreen()
    {
        Click();
        bool goFull = !Screen.fullScreen;
        if (goFull)
        {
            var r = Screen.currentResolution;
            Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
        }
        else
        {
            var r = Screen.currentResolution;
            int w = Mathf.RoundToInt(r.width * 0.75f), h = Mathf.RoundToInt(w * 9f / 16f);
            Screen.SetResolution(w, h, FullScreenMode.Windowed);
        }
        UpdateFullscreenLabel(goFull);
    }

    void UpdateFullscreenLabel(bool on)
    {
        if (fullscreenLabel) fullscreenLabel.text = on ? "Fullscreen: On" : "Fullscreen: Off";
    }

    public void OnResetProgress()
    {
        Click();
        Ask("Reset all progress?\nUnlocked rooms and stars will be cleared.", "Reset", () =>
        {
            SaveSystem.ResetAll();
            if (levelSelect && levelSelect.activeSelf) ShowLevelSelect();
            Toast("Progress reset.", 2f);
        });
    }

    // ======================= Confirm dialog =======================

    public void Ask(string message, string yesLabel, Action onYes)
    {
        if (!confirm) { onYes?.Invoke(); return; }   // scenes without the dialog just do it
        pendingConfirm = onYes;
        if (confirmText) confirmText.text = message;
        if (confirmYesLabel) confirmYesLabel.text = yesLabel;
        confirm.SetActive(true);
        confirm.transform.SetAsLastSibling();
    }

    public void OnConfirmYes()
    {
        Click();
        var action = pendingConfirm;
        pendingConfirm = null;
        if (confirm) confirm.SetActive(false);
        action?.Invoke();
    }

    public void OnConfirmNo()
    {
        Click();
        pendingConfirm = null;
        if (confirm) confirm.SetActive(false);
    }
}
