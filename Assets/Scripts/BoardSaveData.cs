using System;
using System.Collections.Generic;
using UnityEngine;

// Everything needed to put a half-finished puzzle back exactly as it was.
// Get it with PuzzleBoard.GetSaveData(), restore it with PuzzleBoard.LoadFromSave().
// Example for the save system:
//   PlayerPrefs.SetString("board", board.GetSaveData().ToJson());
//   board.LoadFromSave(BoardSaveData.FromJson(PlayerPrefs.GetString("board")));
[Serializable]
public class PieceSaveData
{
    public int id;
    public bool locked;
    public float x;
    public float y;
    public int rotation; // 0..3 steps of 90 degrees
}

[Serializable]
public class BoardSaveData
{
    public int levelIndex;
    public string levelName;
    public List<PieceSaveData> pieces = new List<PieceSaveData>();

    public string ToJson() => JsonUtility.ToJson(this);

    public static BoardSaveData FromJson(string json) =>
        string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<BoardSaveData>(json);
}
