using System;
using UnityEngine;

// Everything the game remembers between sessions, stored in PlayerPrefs:
// which rooms are unlocked, the best star rating per room, the half-finished puzzle and the sound setting.
public static class SaveSystem
{
    const string UnlockedKey = "vc_unlocked";
    const string StarsKey = "vc_stars_";
    const string ProgressKey = "vc_progress";
    const string SoundKey = "vc_sound";

    // A puzzle in progress: the board plus the paint drops and hints used so far
    [Serializable]
    public class Progress
    {
        public BoardSaveData board;
        public int drops;
        public int hintsUsed;
    }

    // Highest level index the player may open (0 = only Level 1)
    public static int UnlockedLevel
    {
        get => PlayerPrefs.GetInt(UnlockedKey, 0);
        set { PlayerPrefs.SetInt(UnlockedKey, value); PlayerPrefs.Save(); }
    }

    public static int GetStars(int level) => PlayerPrefs.GetInt(StarsKey + level, 0);

    // Keeps the best rating only
    public static void SetStars(int level, int stars)
    {
        if (stars > GetStars(level)) PlayerPrefs.SetInt(StarsKey + level, stars);
        PlayerPrefs.Save();
    }

    public static bool SoundOn
    {
        get => PlayerPrefs.GetInt(SoundKey, 1) == 1;
        set { PlayerPrefs.SetInt(SoundKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static void SaveProgress(Progress p)
    {
        PlayerPrefs.SetString(ProgressKey, JsonUtility.ToJson(p));
        PlayerPrefs.Save();
    }

    public static Progress LoadProgress()
    {
        string json = PlayerPrefs.GetString(ProgressKey, "");
        return string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<Progress>(json);
    }

    public static void ClearProgress()
    {
        PlayerPrefs.DeleteKey(ProgressKey);
        PlayerPrefs.Save();
    }

    // Wipes everything (used by the F9 key, handy before a demo)
    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(UnlockedKey);
        for (int i = 0; i < 10; i++) PlayerPrefs.DeleteKey(StarsKey + i);
        PlayerPrefs.DeleteKey(ProgressKey);
        PlayerPrefs.Save();
    }
}
