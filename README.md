# Vincent's Canvas

A calm 2D jigsaw puzzle game in Unity. The player is the Restorer, putting three Van Gogh paintings back together one piece at a time: Sunflowers, The Bedroom and The Starry Night. Each finished painting unlocks a memory from Vincent's life. There is no timer and no losing.

## Download and play
| Platform | Download |
|---|---|
| Android (8.0 or newer) | [**VincentsCanvas-Android.apk**](https://github.com/Haidermushtaq/vincents-canvas/releases/latest/download/VincentsCanvas-Android.apk) |
| Mac | [**VincentsCanvas-Mac.zip**](https://github.com/Haidermushtaq/vincents-canvas/releases/latest/download/VincentsCanvas-Mac.zip) |

All versions are on the [Releases page](https://github.com/Haidermushtaq/vincents-canvas/releases).

- **Android:** open the link on your phone, then tap the downloaded file. Allow "Install unknown apps" for your browser or files app when Android asks. On a phone: drag pieces with one finger, tap a piece to select it, and use the Rotate button to turn it.
- **Mac:** unzip, move **Vincents Canvas.app** to Applications, then right-click it and choose **Open** the first time (the app is not notarized by Apple).

## Screenshots
![Main menu](Docs/Screenshots/01_main_menu.jpg)

| Choose a room | Restoring Sunflowers |
|---|---|
| ![Choose a room](Docs/Screenshots/02_choose_room.jpg) | ![Level 1 in progress, with a paint drop to collect](Docs/Screenshots/03_level1_playing.jpg) |
| **Painting restored** | **The Bedroom: pieces arrive turned** |
| ![Level complete with stars and a fact about the painting](Docs/Screenshots/04_level1_complete.jpg) | ![Level 2 with rotated pieces](Docs/Screenshots/05_level2_rotation.jpg) |

## Required Unity version
**6000.6.7f1** (Unity 6). Install this exact editor version through Unity Hub.

## Opening the project
1. Install Git LFS once: `brew install git-lfs`, then `git lfs install`. If you skip this, images and audio files will download as small text placeholders instead of the real files.
2. Clone the repo:
   ```bash
   git clone https://github.com/Haidermushtaq/vincents-canvas.git
   ```
3. Open Unity Hub, click **Add**, then **Add project from disk**, and select the `vincents-canvas` folder.

## Playing
Open `Assets/Scenes/Game` and press **Play**. The game starts on the main menu.

| Input | Action |
|---|---|
| Left mouse drag | Pick up and move a piece |
| Click a piece | Select it (white outline) |
| R, right-click, mouse wheel or the Rotate button | Rotate only the selected piece (Levels 2 and 3) |
| Click a paint drop | Collect it into the palette |
| H or click the palette | Spend a paint drop on a hint |
| Esc | Pause menu |
| F9 | Reset all saved progress (handy before a demo) |
| F10 | Editor only: lock one piece (for testing) |

## Levels
| Level | Painting | Grid | Twist |
|---|---|---|---|
| 1 | Sunflowers (1888) | 3 x 3 | Tutorial, edge pieces glow |
| 2 | The Bedroom (1888) | 4 x 4 | Pieces arrive turned, rotation |
| 3 | The Starry Night (1889) | 5 x 5 | Rotation and the Swirl obstacle |

Stars: 3 with no hints, 2 with one or two hints, 1 with more. Progress, stars and half-finished puzzles save automatically.

## Building
- **Vincent's Canvas > Build Mac App** makes `Builds/Mac/Vincents Canvas.app`.
- **Vincent's Canvas > Build WebGL** makes a browser version in `Builds/WebGL`.
- **Vincent's Canvas > Build Android APK** makes `Builds/Android/VincentsCanvas.apk`. Needs the "Android Build Support" module (with SDK & NDK Tools and OpenJDK), added in Unity Hub under Installs.
- A Windows build needs the "Windows Build Support (Mono)" module, added in Unity Hub under Installs.

The `Builds` folder is not committed to git.

## How the project is organised
| Folder | What is in it |
|---|---|
| `Assets/Scripts` | All game code (see below) |
| `Assets/Editor` | Editor menus that build the scenes and the app |
| `Assets/Levels` | `Level_1`, `Level_2`, `Level_3` data (painting, grid size, twists, fact text) |
| `Assets/Paintings` | The three Van Gogh paintings |
| `Assets/Art` | Gallery rooms, gold frame, UI panels, buttons, icons, effects |
| `Assets/Audio` | Two music loops and the sound effects |
| `Assets/Fonts` | Caveat and Patrick Hand (SIL Open Font License) |
| `Assets/Scenes` | `Game`, the only scene |
| `Docs/Screenshots` | Screenshots used in this README |

### Scripts
| Script | Job |
|---|---|
| `PuzzleBoard` | Loads levels, checks placements, locks pieces, the Swirl, win check, hints, save data |
| `PieceSpawner` | Cuts the painting into pieces and scatters them in the tray |
| `PuzzlePiece` | One piece: shadow, glow, rotation, animations |
| `PieceInteraction` | Mouse, keyboard and touch controls (new Input System) |
| `GameManager` | Screens, starting and finishing levels, unlocking rooms, stars, autosave |
| `UIManager` | All menus and the HUD (objects under `Canvas` in the Game scene) |
| `HintSystem` | Paint drops, the palette counter and the Peek hint |
| `AudioManager` | Music and sound effects |
| `RoomBackground` | The painted gallery wall for each room |
| `BoardDressing` | Gold frame, Swirl ribbon and the end-of-level reveal |
| `SaveSystem` | PlayerPrefs saving |
| `LevelData` | ScriptableObject with each level's settings |

To rebuild the Game scene from scratch, use **Vincent's Canvas > Build Game Scene**. This replaces any hand edits made to `Game.unity`.

## Credits
Paintings by Vincent van Gogh (public domain), images from Wikimedia Commons. Fonts: Caveat and Patrick Hand (SIL Open Font License). Gallery art, music and sound effects were made for this project.

## Team rules
- Always commit `.meta` files together with their assets.
- Only one person edits a scene at a time.
