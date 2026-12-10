# 🏁 Pit Stop Panic! 🏁

**A first-person 3D pit-crew time-management game made in Unity with C#.**

You're a pit-crew member for the fictional **Volta Racing** team. Car **#27** has just pulled into the box. Inspect it, work out what's wrong, grab the right tools and tyres, fix everything in the right order, and send it back out before the clock runs out. Rush it and you'll make mistakes that cost more time than they save.

> Term project for CMIS 3150 / CSC 4820 (Fall 2026) by **Mariam Kerzazi**.

<!-- Add a screenshot: create a docs/ folder, put an image in it, and uncomment the line below -->
<!-- ![Pit Stop Panic gameplay](docs/screenshot-garage.png) -->

---

## 🎮 Gameplay

The core loop is **observe → diagnose → decide → act → evaluate**.

1. **Briefing.** The strategy call tells you which tyre compound to fit, and the driver gives a report (which is often vague).
2. **Inspect.** Hold **F** on components to check them. Yellow markers show what you haven't inspected yet. Inspection reveals worn tyres, wing damage, low fuel and sidepod debris.
3. **Grab the right gear.** Take a tool from the workbench (Wheel Gun, Car Jack, Fuel Rig, Wing Kit, Air Blower or Coolant Spray) and a tyre from the stacks (🔴 Soft, 🟡 Medium, ⚪ Hard).
4. **Work in order.** For a tyre change: jack the car up → remove the wheel → fit the new tyre → tighten it.
5. **Release.** Lower the car and pull the release lever on the pit wall.

### Mistakes and failure
A wrong tool, the wrong compound, changing a healthy tyre, working before the car is raised, or dropping the car onto an empty hub or loose nut each counts as a **mistake (−3 s)**.

The stop **fails** if:
- the timer reaches zero,
- you make **5 mistakes** ("the crew chief pulls you off the car"), or
- you make an **unsafe release** (unfinished work, a loose wheel, or the car still on the jack).

### Levels

| Stop | Time limit | Jobs | Surprise events |
|---|---|---|---|
| 1 – Routine Stop (tutorial) | 300 s | 4 tyres to Medium, with step-by-step NEXT STEP hints | none |
| 2 – Contact! | 200 s | Hidden: 2 rear tyres to Soft, damaged front wing, low fuel | debris in the left sidepod at 22 s |
| 3 – Chaos in the Pit Lane | 260 s | 4 tyres to Hard, front wing, fuel, hidden right-sidepod debris | rear-right brake overheats at 20 s; rear wing comes loose at 45 s |

### Scoring
`score = 1000 + 25 × seconds left − 150 × mistakes + 200 × accuracy`

Each stop earns a **Gold**, **Silver** or **Bronze** medal, and your best score and medal for each stop are saved.

---

## ⌨️ Controls

| Key | Action |
|---|---|
| **W A S D** | Move |
| **Mouse** | Look around |
| **Shift** | Sprint |
| **E** (hold) | Use / perform an action |
| **F** (hold) | Inspect a component |
| **Q** | Put down what you're holding |
| **M** | Music on/off |
| **Esc** | Pause |

---

## ▶️ How to play

### Option 1: Play the built game
Download the latest build from the [Releases](https://github.com/mariam-kerzazi/Pit-Stop-Panic/releases) page, unzip it, and run:
- **Windows:** `PitStopPanic.exe`
- **macOS:** `PitStopPanic.app` (if macOS blocks it, right-click the app → **Open**)

### Option 2: Open the project in Unity
1. Install **Unity 6.6 (6000.6.8f1)** with Unity Hub. The project uses the **Universal Render Pipeline (URP)**.
2. Clone the repo:
   ```bash
   git clone https://github.com/mariam-kerzazi/Pit-Stop-Panic.git
   ```
3. In Unity Hub, click **Add → Add project from disk** and choose the cloned folder.
4. Open the scene `Assets/PitStopPanic/Scenes/PitStopPanic.unity`.
   If the scene is missing, use the menu **Pit Stop Panic → 1. Create Game Scene**.
5. Press **Play**.

### Building a standalone player
Use the **Pit Stop Panic** menu in the Unity editor:
- **2. Build Windows Player** → `Builds/Windows/PitStopPanic.exe`
- **3. Build macOS Player** → `Builds/macOS/PitStopPanic.app`

The build menu automatically prepares the base material the game needs, so builds don't render pink.

---

## 🛠️ How it's built

The whole game is written in **C#**, and almost everything is built **from code at runtime**: there are no imported 3D models or textures. The only outside assets are the licensed audio files.

| System | Script(s) | What it does |
|---|---|---|
| Game flow | `GameManager.cs`, `Levels.cs` | State machine (menu → briefing → playing → releasing → results), countdown, timed faults, mistakes, scoring, medals, saved best scores; levels defined as data |
| Procedural 3D models | `MeshKit.cs`, `Models.cs`, `RaceCar.cs` | Meshes built in code: lofted car body and sidepods, lathed tyres, airfoil wings, swept tubes for the halo, suspension and hoses |
| Environment | `PitEnvironment.cs`, `CrewMember.cs`, `FlagWave.cs`, `BlockFont.cs` | Garage, pit lane, track, grandstand, animated crew, a waving flag, and 3D lettering for signs and livery |
| Materials and rendering | `Shapes.cs`, `RenderPolish.cs`, `ProbeRefresher.cs` | Procedural textures; URP post-processing (bloom, ACES tonemapping, colour grading, vignette, SMAA); reflection probes |
| Player and interaction | `PlayerController.cs`, `GameInput.cs`, `Interactable.cs` | First-person movement, raycast targeting, hold-to-perform and hold-to-inspect; works with both Unity input systems |
| Car components | `WheelHub.cs`, `CarPart.cs`, `JackPoint.cs`, `ToolPickup.cs`, `TyreStack.cs`, `ReleaseLever.cs` | Per-wheel state machine (Original → Removed → FittedLoose → Secured), compound checks, wings, fuel, sidepods, brakes, the jack and the release safety check |
| HUD and menus | `Hud.cs` | Main menu with a cinematic camera orbit, briefing, timer, task list, tutorial hints, team radio, inspection reports, pause and results |
| Audio | `AudioSynth.cs` | Music and sound effects loaded from `Resources/PitStopAudio`; music fades between states, ducks when paused, and speeds up in the last 20 s |
| Effects | `Fx.cs` | Particles for sparks, smoke, overheating brakes, debris and win confetti |
| Lighting | `PitLightingRig.cs`, `PitStopLightingTools.cs` (editor) | Real light fixtures in the scene that react to the game: red/green pit status light, spinning amber beacons, floodlights, a mistake flash and brake glow |

---

## 📁 Project structure

```
Assets/PitStopPanic/
├── Editor/        # Menu tools: create scene, add lighting rig, build players
├── Materials/     # Lighting materials created by the editor tools
├── Resources/     # Base material and audio, always included in builds
├── Scenes/        # PitStopPanic.unity
└── Scripts/
    ├── Core/      # GameManager, Levels
    ├── Gameplay/  # Car parts, tools, tyres, lighting rig
    ├── UI/        # Hud
    └── Utility/   # Input, audio, meshes, materials
```

---

## 🎵 Credits

- **Design, code and testing:** Mariam Kerzazi
- **Music and sound effects:** [Epidemic Sound](https://www.epidemicsound.com/)
- **Engine:** Unity 6.6, Universal Render Pipeline
- **AI assistance:** Claude was used to help write and debug parts of the code (lighting rig, HUD fixes and build setup).

Made for CMIS 3150 / CSC 4820, Fall 2026.
