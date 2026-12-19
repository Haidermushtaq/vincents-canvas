using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// All the screens: main menu, how to play, credits, level select, HUD, pause, fact card and final screen.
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
    [SerializeField] Text soundLabel;

    [Header("Sprites")]
    [SerializeField] Sprite starFull;
    [SerializeField] Sprite starEmpty;

    readonly Dictionary<Texture2D, Sprite> thumbCache = new Dictionary<Texture2D, Sprite>();
    Coroutine toastCo, starsCo;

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
        hudTip.text = level.swirlEnabled
            ? "Click a piece, then turn it with R, right-click, the wheel or Rotate. Watch out for the Swirl!"
            : level.rotationEnabled
                ? "Some pieces arrive turned. Click a piece, then turn it with R, right-click, the wheel or Rotate."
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
    public void OnQuit() { Click(); game.QuitGame(); }
    public void OnLevelCard(int index) { Click(); game.StartLevel(index); }
    public void OnBackToMenu() { Click(); game.OpenMainMenu(); }
    public void OnHint() { game.UseHint(); }
    public void OnRotate() { game.RotateSelected(); }
    public void OnPause() { Click(); game.Pause(); }
    public void OnResume() { Click(); game.Resume(); }
    public void OnRestart() { Click(); game.RestartLevel(); }
    public void OnLevelSelect() { Click(); game.OpenLevelSelect(); }
    public void OnToggleSound()
    {
        if (audioManager) audioManager.SetSound(!audioManager.SoundOn);
        Click();
        UpdateSoundLabel();
    }
    public void OnFactNext() { Click(); game.NextAfterComplete(); }

    public bool IsOverlayOpen => (howTo && howTo.activeSelf) || (credits && credits.activeSelf);
}
