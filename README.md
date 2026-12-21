<div align="center">

<img src="Assets/Art/Icon/app_icon.png" width="128" alt="Vincent's Canvas icon">

# Vincent's Canvas

**A calm jigsaw puzzle journey through the paintings of Vincent van Gogh.**

[![Latest release](https://img.shields.io/github/v/release/Haidermushtaq/vincents-canvas?label=release&color=e8c46a)](https://github.com/Haidermushtaq/vincents-canvas/releases/latest)
![Platforms](https://img.shields.io/badge/platforms-Windows%20%7C%20Android%20%7C%20macOS-23395b)
![Unity](https://img.shields.io/badge/Unity-6000.6.7f1-222?logo=unity)
![C#](https://img.shields.io/badge/C%23-.NET-512bd4)
[![License: MIT](https://img.shields.io/badge/license-MIT-2e7d32)](LICENSE)

[**Download for Windows**](https://github.com/Haidermushtaq/vincents-canvas/releases/latest/download/VincentsCanvas-Windows.zip) · [**Download for Android**](https://github.com/Haidermushtaq/vincents-canvas/releases/latest/download/VincentsCanvas-Android.apk) · [**Download for Mac**](https://github.com/Haidermushtaq/vincents-canvas/releases/latest/download/VincentsCanvas-Mac.zip) · [All releases](https://github.com/Haidermushtaq/vincents-canvas/releases) · [Project report (PDF)](Docs/Final_Project_Report.pdf)

<img src="Docs/Screenshots/01_main_menu_v1.1.jpg" width="820" alt="Main menu">

</div>

## About

A storm has scattered Van Gogh's paintings into hundreds of fragments. As the Restorer, a young apprentice in a gallery inside Vincent's imagination, you put them back together piece by piece. Every painting you restore unlocks a memory from his life: the sunflowers of Arles, his bedroom in the Yellow House, and the night sky he painted from his window at Saint-Rémy.

There is no timer and no way to lose. Play at your own pace; progress is saved automatically.

## Features

- **Three famous paintings**: *Sunflowers*, *The Bedroom* and *The Starry Night*, each in its own gallery room.
- **Gentle difficulty curve**: grids grow from 3×3 to 5×5, and each level adds one new idea.
- **Rotation**: from level 2, pieces arrive turned and must be rotated before they lock.
- **The Swirl**: in *The Starry Night*, painted wind twists loose pieces in the tray.
- **Paint-drop hints**: every third placed piece leaves a paint drop to spend on a Peek hint.
- **Star rating and fact cards**: earn up to three stars and learn about each artwork.
- **Hand-painted look**: gold frames, brushstroke effects, handwritten fonts and a calm soundtrack.
- **Mouse, keyboard and touch** controls.

## Screenshots

| Choose a room | Restoring *Sunflowers* |
|---|---|
| ![Choose a room](Docs/Screenshots/02_choose_room.jpg) | ![Level 1 in progress, with a paint drop to collect](Docs/Screenshots/03_level1_playing.jpg) |
| **Painting restored** | ***The Bedroom*: pieces arrive turned** |
| ![Level complete with stars and a fact about the painting](Docs/Screenshots/04_level1_complete.jpg) | ![Level 2 with rotated pieces](Docs/Screenshots/05_level2_rotation.jpg) |

## Levels

| | Painting | Pieces | New idea |
|---|---|---|---|
| 1 | *Sunflowers* (1888) | 3 × 3 | Tutorial: edge pieces glow |
| 2 | *The Bedroom* (1888) | 4 × 4 | Rotation: pieces arrive turned |
| 3 | *The Starry Night* (1889) | 5 × 5 | Rotation and the Swirl |

Stars depend only on hints: three for none, two for one or two, one for more.

## Controls

| Action | Mouse and keyboard | Touch |
|---|---|---|
| Move a piece | Drag with the left mouse button | Drag with one finger |
| Select a piece | Click it | Tap it |
| Rotate the selected piece | R, right-click, mouse wheel or **Rotate** | **Rotate** button |
| Collect a paint drop | Click it | Tap it |
| Use a hint | H or click the palette | Tap the palette |
| Pause | Esc | Pause button |

## Install

| Platform | Steps |
|---|---|
| **Windows** 10/11 (64-bit) | Download [`VincentsCanvas-Windows.zip`](https://github.com/Haidermushtaq/vincents-canvas/releases/latest/download/VincentsCanvas-Windows.zip), extract it and run `VincentsCanvas.exe`. If Windows SmartScreen appears, choose **More info → Run anyway** (the game is not code-signed). |
| **Android** 8.0+ (64-bit) | Download [`VincentsCanvas-Android.apk`](https://github.com/Haidermushtaq/vincents-canvas/releases/latest/download/VincentsCanvas-Android.apk) on your phone and open it. Allow *Install unknown apps* when Android asks. |
| **macOS** | Download [`VincentsCanvas-Mac.zip`](https://github.com/Haidermushtaq/vincents-canvas/releases/latest/download/VincentsCanvas-Mac.zip), unzip it and move the app to Applications. The app is not notarized, so the first time right-click it and choose **Open**. |

## Building from source

Requirements: [Unity 6000.6.7f1](https://unity.com/releases/editor/archive) and [Git LFS](https://git-lfs.com) (art and audio are stored with LFS).

```bash
git lfs install
git clone https://github.com/Haidermushtaq/vincents-canvas.git
```

Open the folder in Unity Hub and open `Assets/Scenes/Game.unity`. Builds are made from the **Vincent's Canvas** menu:

| Menu item | Output | Unity module needed |
|---|---|---|
| Build Windows App | `Builds/Windows/VincentsCanvas.exe` | Windows Build Support (Mono) |
| Build Mac App | `Builds/Mac/Vincents Canvas.app` | Mac Build Support |
| Build Android APK | `Builds/Android/VincentsCanvas.apk` | Android Build Support (with SDK, NDK and OpenJDK) |
| Build WebGL | `Builds/WebGL` | WebGL Build Support |

## Architecture

The game runs in a single scene. Each level is a `LevelData` ScriptableObject, so new paintings and difficulty settings are data, not code.

| Component | Responsibility |
|---|---|
| `GameManager` | Game states (menu, playing, paused, level complete), level progression, unlocking, stars |
| `PuzzleBoard` | Builds the grid, validates placements, locks pieces, runs the Swirl, detects completion |
| `PieceSpawner` | Slices the painting into pieces and scatters them in the tray |
| `PuzzlePiece` | A single piece: shadow, glow, rotation and animations |
| `PieceInteraction` | Mouse, keyboard and touch input (Unity Input System) |
| `HintSystem` | Paint drops, palette counter and Peek hints |
| `UIManager` | Menus, HUD, fact cards and star display |
| `AudioManager` | Music and sound effects |
| `RoomBackground`, `BoardDressing` | Gallery rooms, gold frame, brushstroke effects and the final reveal |
| `SaveSystem` | Saves progress, stars and unfinished puzzles |
| `LevelData` | Per-level settings: painting, grid size, rotation, Swirl, story text |

```
Assets/
├── Art/          Gallery rooms, UI sprites, effects, app icon
├── Audio/        Music and sound effects
├── Editor/       Build menu and scene builder
├── Fonts/        Caveat, Patrick Hand
├── Levels/       Level_1 – Level_3 data
├── Paintings/    Source paintings
├── Scenes/       Game.unity
└── Scripts/      Game code
```

## Team

| | Role |
|---|---|
| **Ayesha Liaquat** ([@ayesha11liaqat-arch](https://github.com/ayesha11liaqat-arch)) | Game and level design, balancing |
| **Haider Mushtaq** ([@Haidermushtaq](https://github.com/Haidermushtaq)) | Lead programmer: puzzle board and pieces |
| **Muhammad Zohaib** ([@Zohaibq112](https://github.com/Zohaibq112)) | Programmer: game manager, UI, saving and hints |
| **Fariha** ([@fariha16](https://github.com/fariha16)) | Art and UI design |
| **Muhammad Hammad** ([@muhammad-hammad-saleem](https://github.com/muhammad-hammad-saleem)) | Audio, testing and documentation |

## Credits

- Paintings by **Vincent van Gogh**, in the public domain; images from Wikimedia Commons. *Sunflowers* (National Gallery, London), *The Bedroom* (Van Gogh Museum, Amsterdam), *The Starry Night* (Museum of Modern Art, New York).
- Fonts: **Caveat** and **Patrick Hand**, under the SIL Open Font License (license files in `Assets/Fonts`).
- Gallery art, music and sound effects were made for this project.
- Built with [Unity](https://unity.com).

## License

The game's code and original assets are released under the [MIT License](LICENSE). Third-party material keeps its own terms: the Van Gogh paintings are in the public domain, and the fonts are under the SIL Open Font License.
