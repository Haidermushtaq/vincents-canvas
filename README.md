# Vincent's Canvas

A Unity 2D puzzle game.

## Required Unity version
**6000.6.7f1** (Unity 6). Install this exact editor version through Unity Hub.

## Opening the project
1. Install Git LFS once: `brew install git-lfs`, then `git lfs install`. If you skip this, images and audio files will download as small text placeholders instead of the real files.
2. Clone the repo:
   ```bash
   git clone https://github.com/Haidermushtaq/vincents-canvas.git
   ```
3. Open Unity Hub, click **Add**, then **Add project from disk**, and select the `vincents-canvas` folder.

## Testing the puzzle
Open `Assets/Scenes/PuzzleTest` and press **Play**.

Dev keys:

| Key | Action |
|---|---|
| H | Hint |
| P | Peek |
| L | Lock one piece |
| G | Swirl |
| Backspace | Restart |
| 1 / 2 / 3 | Load level 1, 2 or 3 |
| N | Next level |

## Team rules
- Always commit `.meta` files together with their assets.
- Only one person edits a scene at a time.
- Each person tests in their own scene.

## Folder owners
- `Assets/Scripts/Puzzle*` and `Assets/Scripts/Piece*`: Haider
