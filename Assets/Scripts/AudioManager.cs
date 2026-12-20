using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Background music and sound effects. Listens to the board and the hint system,
// so no other script has to call it for gameplay sounds.
public class AudioManager : MonoBehaviour
{
    [SerializeField] PuzzleBoard board;
    [SerializeField] HintSystem hints;
    [SerializeField] AudioSource musicSource;
    [SerializeField] AudioSource sfxSource;

    [Header("Music")]
    [SerializeField] AudioClip galleryMusic;
    [SerializeField] AudioClip nightMusic;

    [Header("Sound effects")]
    [SerializeField] AudioClip pickup;
    [SerializeField] AudioClip rotate;
    [SerializeField] AudioClip lockClick;
    [SerializeField] AudioClip wrong;
    [SerializeField] AudioClip wind;
    [SerializeField] AudioClip complete;
    [SerializeField] AudioClip dropAppear;
    [SerializeField] AudioClip dropCollect;
    [SerializeField] AudioClip hint;
    [SerializeField] AudioClip button;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] float musicVolume = 0.45f;
    [SerializeField, Range(0f, 1f)] float sfxVolume = 0.9f;

    public bool SoundOn { get; private set; } = true;
    public float MusicLevel { get; private set; } = 1f;   // player setting, 0 to 1
    public float SfxLevel { get; private set; } = 1f;     // player setting, 0 to 1
    float TargetMusicVolume => musicVolume * MusicLevel;
    Coroutine fadeCo;

    void Awake()
    {
        // Older saves only had Sound On/Off: turn that into the volume sliders
        if (!SaveSystem.SoundOn) { SaveSystem.MusicLevel = 0f; SaveSystem.SfxLevel = 0f; SaveSystem.SoundOn = true; }
        SoundOn = true;
        MusicLevel = SaveSystem.MusicLevel;
        SfxLevel = SaveSystem.SfxLevel;
        musicSource.loop = true;
        musicSource.volume = 0f;
        ApplyMute();
    }

    public void SetMusicLevel(float level)
    {
        MusicLevel = Mathf.Clamp01(level);
        SaveSystem.MusicLevel = MusicLevel;
        if (fadeCo == null) musicSource.volume = TargetMusicVolume;
    }

    public void SetSfxLevel(float level)
    {
        SfxLevel = Mathf.Clamp01(level);
        SaveSystem.SfxLevel = SfxLevel;
    }

    void OnEnable()
    {
        board.PiecePickedUp += OnPickedUp;
        board.PieceRotated += OnRotated;
        board.PieceLocked += OnLocked;
        board.WrongPlacement += OnWrong;
        board.SwirlHappened += OnSwirl;
        board.PuzzleCompleted += OnCompleted;
        hints.DropAppeared += OnDropAppeared;
        hints.DropCollected += OnDropCollected;
        hints.HintUsed += OnHint;
    }

    void OnDisable()
    {
        board.PiecePickedUp -= OnPickedUp;
        board.PieceRotated -= OnRotated;
        board.PieceLocked -= OnLocked;
        board.WrongPlacement -= OnWrong;
        board.SwirlHappened -= OnSwirl;
        board.PuzzleCompleted -= OnCompleted;
        hints.DropAppeared -= OnDropAppeared;
        hints.DropCollected -= OnDropCollected;
        hints.HintUsed -= OnHint;
    }

    void OnPickedUp(PuzzlePiece _) => Play(pickup, 0.7f);
    void OnRotated(PuzzlePiece _) => Play(rotate, 0.6f);
    void OnLocked(PuzzlePiece _) => Play(lockClick);
    void OnWrong(PuzzlePiece _) => Play(wrong, 0.7f);
    void OnSwirl(List<PuzzlePiece> _) => Play(wind, 0.9f);
    void OnCompleted(LevelData _) => Play(complete);
    void OnDropAppeared() => Play(dropAppear, 0.7f);
    void OnDropCollected() => Play(dropCollect, 0.8f);
    void OnHint() => Play(hint, 0.8f);

    public void PlayButton() => Play(button, 0.6f);
    public void PlayComplete() => Play(complete);

    public void Play(AudioClip clip, float volume = 1f)
    {
        if (clip != null && SoundOn && SfxLevel > 0f) sfxSource.PlayOneShot(clip, volume * sfxVolume * SfxLevel);
    }

    public void PlayGalleryMusic() => PlayMusic(galleryMusic);
    public void PlayNightMusic() => PlayMusic(nightMusic);

    // Cross-fades to another track (does nothing if it is already playing)
    public void PlayMusic(AudioClip clip)
    {
        if (clip == null) return;
        if (musicSource.clip == clip && musicSource.isPlaying) return;
        if (fadeCo != null) StopCoroutine(fadeCo);
        fadeCo = StartCoroutine(FadeTo(clip));
    }

    IEnumerator FadeTo(AudioClip clip)
    {
        while (musicSource.isPlaying && musicSource.volume > 0.01f)
        {
            musicSource.volume -= Time.unscaledDeltaTime * Mathf.Max(0.05f, musicVolume) * 2f;
            yield return null;
        }
        musicSource.clip = clip;
        musicSource.Play();
        while (musicSource.volume < TargetMusicVolume)
        {
            musicSource.volume = Mathf.Min(TargetMusicVolume, musicSource.volume + Time.unscaledDeltaTime * musicVolume);
            yield return null;
        }
        fadeCo = null;
    }

    public void SetSound(bool on)
    {
        SoundOn = on;
        SaveSystem.SoundOn = on;
        ApplyMute();
    }

    void ApplyMute()
    {
        musicSource.mute = !SoundOn;
        sfxSource.mute = !SoundOn;
    }
}
