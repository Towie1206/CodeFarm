# 🌱 CodeFarm

<div align="center">

![Unity](https://img.shields.io/badge/Unity-6000.5.6f1-black?style=for-the-badge&logo=unity)
![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=c-sharp&logoColor=white)
![Platform](https://img.shields.io/badge/Platform-WebGL-blue?style=for-the-badge)
![Award](https://img.shields.io/badge/Vietfuture%20Awards%202026-3rd%20Prize%20Univ.%20%7C%20National%20Qualifier-gold?style=for-the-badge)

**A 2D educational programming-based farming automation game built in Unity 6 (WebGL), where players write Python-like scripts to control autonomous drones, grow crops, solve mazes, and learn CS/OOP fundamentals.**

</div>

---

## 🏆 Award & Development Context

* **Vietfuture Awards 2026:** Won **Third Prize (University Round)** and advanced to the **National Round**.
* **Development Workflow:** Built via **AI-assisted rapid prototyping** for competition delivery — led product vision, game design, CS/OOP level curriculum, core gameplay loop, playtesting, and submission.

---

## 🎮 Gameplay Overview

Instead of manually clicking tiles, players write Python-inspired code inside an in-game code editor (`move`, `harvest`, `plant`, `till`, `use_item`, `swap`, `clear`, queries like `can_harvest()`, `can_move()`, loops, functions, and variables) to automate a farm drone across a structured **9-level CS curriculum** plus an unlocked **Sandbox** mode.

### Curriculum Progression (`LevelData.cs`)
| Level | Concept Tag | Learning Focus |
| :--- | :--- | :--- |
| **Tutorial (Lv 0)** | `SEQUENCE` | Basic sequential Drone commands |
| **Level 1** | `LOOP` | Loops & conditions to eliminate repetitive code |
| **Level 2** | `FUNCTION` | Encapsulating reusable logic with `def` |
| **Level 3** | `VARIABLE` | Storing and updating state with variables |
| **Level 4** | `POLYMORPHISM` | One command adapting across multiple crop types |
| **Level 5** | `INHERITANCE` | Shared crop behaviors extending `PlantBase` |
| **Level 6** | `OOP DESIGN` | Combining Grid, Inventory, and Drone systems |
| **Levels 7–8 (Bonus)** | `NAVIGATION` & `PATHFINDING` | Bitmask wall mazes & reactive `can_move()` solvers |
| **Sandbox Mode** | *Freeplay* | Unlocked after completing the core curriculum with isolated save storage |

---

## ✨ Key Features

* **In-Game Python-Like Scripting Engine (`Assets/Scripts/Scripting/`):** Custom 3-stage coroutine-based pipeline (`ScriptLexer` → recursive-descent `ScriptParser` → `ScriptAST` → `ScriptInterpreter` + `ScriptingEngine`) supporting indentation blocks, `if/elif/else`, `while`/`for`, `def` functions, live line tracing, and infinite-loop safety guards.
* **In-Game Code Editor & HUD:** Draggable code window with syntax highlighting (`CodeSyntaxHighlighter`), print/error log with line highlighting, reactive objective tracking (`LevelManager`, `ObjectiveUI`), and a research/unlock tree (`ResearchUI`, `UnlockSystem`).
* **Grid, Crops, Economy & Maze Systems:** Dynamic tile grid (`GridManager`, `GridTile`), multiple crop definitions & visualizers (`PlantBase`, `CropDefinition`, `PlantVisualizer`), multi-drone workers (`Drone`, `DroneManager`), trading (`TradeSystem`), and maze challenges (`MazeManager`).
* **WebGL-Compatible Persistence (`SaveSystem`):** JSON serialization via `JsonUtility` + `PlayerPrefs` with delta-encoded grid tiles and isolated save keys separating Campaign progress from Sandbox experimentation.

---

## 📁 Project Structure

```text
Assets/
├── Scenes/
│   ├── MainMenu.unity
│   ├── LevelSelect.unity
│   ├── Tutorial.unity
│   ├── GameScene.unity
│   ├── Sandbox.unity
│   └── Book.unity
└── Scripts/
    ├── Scripting/              # ScriptLexer, ScriptParser, ScriptAST, ScriptInterpreter, ScriptingEngine
    ├── Core/                   # GameManager, GameTypes, InventorySystem, TradeSystem, UnlockSystem
    ├── Drone/                  # Drone, DroneManager, DinosaurManager
    ├── Grid/                   # GridManager, GridTile, MazeManager
    ├── Plants/                 # PlantBase, Plants, CropDefinition
    ├── Level/                  # LevelData, LevelManager, TutorialManager
    ├── Manager/                # SaveSystem, SceneLoader, SoundManager, ConfirmDialog
    ├── Visualizer/             # DroneVisualizer, PlantVisualizer, PlantVisualCatalog
    └── UI/                     # GameUI, CodeSyntaxHighlighter, ObjectiveUI, ResearchUI, LevelSelectUI, MainMenu
```

---

## 🚀 Getting Started

1. Clone this repository:
   ```bash
   git clone https://github.com/Towie1206/CodeFarm.git
   ```
2. Open the project folder in **Unity Hub** using **Unity 6 (`6000.5.6f1`)** or newer.
3. Open `Assets/Scenes/MainMenu.unity` and press **Play**.

---

## 👤 Author

**Nguyen Cong Bang** — Team Lead & Game Designer  
GitHub: [@Towie1206](https://github.com/Towie1206) • Itch.io: [towie1206.itch.io](https://towie1206.itch.io)
