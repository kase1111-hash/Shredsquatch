# Shredsquatch

A 3D first-person snowboarding infinite runner game built in Unity - a spiritual successor to SkiFree with modern 3D graphics.

## Quick Reference

- **Engine**: Unity 2023.2 LTS with URP
- **Language**: C# 9+
- **Primary Platform**: WebGL/HTML5
- **Version**: 0.1.0-alpha

## Project Structure

```
Assets/
├── Scripts/           # C# source code
│   ├── Core/          # GameManager, state, settings, constants, error handling
│   ├── Player/        # PlayerController, physics, input, camera
│   ├── Tricks/        # TrickController, RailGrindController
│   ├── Terrain/       # TerrainGenerator, procedural generation
│   ├── Sasquatch/     # SasquatchAI, chase mechanics
│   ├── Powerups/      # Collectibles, power-ups, spawning
│   ├── Modes/         # Avalanche and Storm: engine-free cores + directors
│   ├── UI/            # HUDController, GameFlowUI (menus), UiFactory
│   │   └── Layout/    # Engine-free screen layouts and their solver
│   ├── Audio/         # AudioManager, GameAudioDirector
│   │   └── Synth/     # Engine-free synthesis of every sound
│   ├── Progression/   # Achievements, leaderboards, saves
│   ├── Configuration/ # PrefabRegistry, configs
│   ├── Art/           # Engine-free low-poly models (ModelBuilder, ArtLibrary, SasquatchArt, GroundScatter)
│   ├── Procedural/    # ArtMeshFactory, ModelArt, GroundDetail, ProceduralAssetFactory, mesh generation
│   ├── Rendering/     # EnvironmentController, SkyModel, SkyDome, SkyBackdrop, ShaderManager
│   └── Editor/        # Editor tools, validators
├── Shaders/           # 10 custom URP shaders
├── Prefabs/           # Game object prefabs
├── Materials/         # Material assets
├── Scenes/            # GameScene.unity (main scene)
├── Input/             # ShredsquatchControls.inputactions
└── Tests/             # PlayMode and EditMode tests
Tools/
└── LogicTests/        # .NET project that runs the engine-free EditMode tests without Unity
```

## Building & Testing

### Running in Editor
1. Open Unity 2023.2 LTS
2. Open `Assets/Scenes/GameScene.unity`
3. Press Play

### Building
- **WebGL**: Build Settings → Switch to WebGL → Build
- **Standalone**: Build Settings → PC, Mac & Linux Standalone → Build

### Running Tests
- Open Window → Testing → Test Runner
- Select the Play Mode or Edit Mode tab
- Run all tests

Or from a shell (`Unity` is the Editor binary; both suites pass in 2023.2.20f1):
```bash
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults editmode.xml
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults playmode.xml
```
On a machine with no GPU, run under Xvfb with Mesa's software renderer
(`LIBGL_ALWAYS_SOFTWARE=1`) and add `-force-glcore`; do not use `-nographics` for
anything that renders.

### Things Unity Is Strict About
- `Assets/csc.rsp` holds compiler options only. Unity hands every word in it to the
  compiler, so a comment there becomes a list of missing source files and nothing builds.
- Keep shader `[Header(...)]` text to plain words: a hyphen in it is a parse error.
- A URP shadow pass that includes `Shadows.hlsl` needs `CommonMaterial.hlsl` before it.
- Let Unity write `ProjectSettings/TagManager.asset`. Hand-written, it can load with no
  custom layers, and then `LayerMask.NameToLayer("Ground")` is -1 everywhere.

### Running Tests Without Unity
```bash
dotnet test Tools/LogicTests
```
Runs the Edit Mode tests that use no Unity types (marked "engine-free" below) on plain
.NET; CI does the same. A new engine-free class or test file has to be added to
`Tools/LogicTests/LogicTests.csproj` by hand.

Key test files:
- `UiLayoutTests.cs` (Edit Mode, engine-free) - HUD and menu layouts: on-canvas, no overlap, ids the controllers use
- `UiTextTests.cs` (Edit Mode, engine-free) - How numbers are written on screen: rounding, region-independence
- `SkyModelTests.cs` (Edit Mode, engine-free) - Day/night curve: phase visibility, continuity, fog density, the sun actually lighting the slope without clipping it
- `SkyDomeTests.cs` (Edit Mode, engine-free) - The sky: fog colour at the horizon, the disc where the light comes from, stars only at night, ridges standing clear of the haze, a storm closing it all
- `ArtLibraryTests.cs` (Edit Mode, engine-free) - Every model and variant: sound triangles facing outward, sizes that match the prefab's collider, grind lines kept, pickups inside their triggers, the pinned `ArtKind` order
- `GroundScatterTests.cs` (Edit Mode, engine-free) - Ground cover: the same chunk is the same every time, everything sits on the snow, reserved ground is left bare, triangle budget per chunk
- `GameModeSimTests.cs` (Edit Mode, engine-free) - Avalanche boulders and Storm gusts: fairness, warnings, determinism
- `ProgressTests.cs` (Edit Mode, engine-free) - Bests, totals and unlocks recorded for a run
- `RunScoreTests.cs` (Edit Mode, engine-free) - Total run score and its multipliers: no-crash streak, average speed, ten coins
- `CosmeticsTests.cs` (Edit Mode, engine-free) - Sasquatch skins and board trails: unlock distances, stepping through the unlocked ones, fallback for a locked choice
- `AudioSynthTests.cs` (Edit Mode, engine-free) - Every synthesized sound: level, length, clean ends, seamless loops
- `PitchLadderTests.cs` (Edit Mode, engine-free) - Coin and combo pitch steps stay in key, and match the notes the synth plays
- `TerrainStreamingTests.cs` - Chunk loading/unloading, and the mountain being rebuilt for a new run
- `ErrorRecoveryTests.cs` - Safe execution and recovery
- `MenuReturnTests.cs` - Going back to the title resets the rider to the start line without starting or re-recording a run
- `CosmeticsApplyTests.cs` - The skin and trail picked in Settings reach the Sasquatch and the board; a locked choice shows as the default
- `SasquatchChaseTests.cs` - Chase AI behavior
- `PlayerTrickScoringTests.cs` - Trick and combo system
- `TerrainFeaturesTests.cs` (Edit Mode, engine-free) - Terrain feature math: spawn area, determinism, slopes, drop/chute footprints stay inside their cell/lane
- `ParkFeatureBuilderTests.cs` (Edit Mode) - Kicker/box builders, grind surface math, reservations

### Validation
- Run `Tools → Shredsquatch → Project Setup Validator` in Unity

## Coding Conventions

### Naming (enforced by .editorconfig)
- Private fields: `_camelCase` (underscore prefix)
- Public members/properties: `PascalCase`
- Constants: `PascalCase`
- Interfaces: `IPascalCase`
- Local variables/parameters: `camelCase`

### Style
- 4 spaces indentation (no tabs)
- LF line endings
- Allman brace style (opening brace on new line)
- No unsafe code

## Architecture

### Assembly Definitions
The codebase uses a small set of assemblies:
- `Shredsquatch` - All runtime code (namespaces still separate the modules:
  Core, Player, Tricks, Terrain, Sasquatch, Powerups, UI, Audio,
  Configuration, Procedural, Progression, Rendering)
- `Shredsquatch.Editor` - Editor-only tools, depends on Shredsquatch
- `Shredsquatch.Tests.PlayMode` / `Shredsquatch.Tests.Editor` - Tests

Runtime code is deliberately one assembly because the gameplay systems are
mutually dependent (GameFeedback <-> Player/Tricks/Powerups, Player <->
Tricks), which per-feature assemblies cannot express.

### Key Systems
| Class | Purpose |
|-------|---------|
| `GameManager` | Central state machine, run statistics, run recording |
| `SceneInitializer` | Wires the scene and creates the code-built systems (audio, HUD, menus, progression, environment, modes) |
| `PlayerController` | Orchestrates physics, input, jumping, crashing |
| `SnowboardPhysics` | Gravity-driven descent, carving, momentum |
| `TrickController` | Trick execution, combo tracking |
| `RiderAnimator` | Builds the rider's body and poses it every frame (owns the board's pose) |
| `RiderPoseSolver` | Pure pose math for every movement and trick (`RiderPose.cs`) |
| `SasquatchAI` | NavMesh pathfinding, rubber-band chase |
| `SasquatchAnimator` / `SasquatchGait` | Sasquatch body, run cycle, roar, lunge |
| `SasquatchArt` | Engine-free models the Sasquatch's body wears: head and face, mane, claws |
| `ModelBuilder` / `ArtLibrary` | Engine-free low-poly model building / the models for every prefab kind |
| `ArtMeshFactory` / `ModelArt` | Turn a model into shared meshes and materials / swap a prefab's placeholder shapes for its model |
| `GroundScatter` / `GroundDetail` | Where drifts, grass, pebbles and twigs go in a chunk / the objects that show them near the camera |
| `Cosmetics` | Engine-free table of Sasquatch skins and board trails: colours, unlock distances, stepping through the unlocked ones |
| `SasquatchSkinManager` | Recolours the Sasquatch's fur and eyes to the skin chosen in Settings |
| `BoardTrail` | The chosen trail: a glowing ribbon behind the board while it is on the snow (added to the rider by `SceneInitializer`) |
| `TerrainGenerator` | Infinite procedural terrain with chunk streaming |
| `TerrainFeatures` | Pure world-space terrain shape terms (rollers, chutes, drops) |
| `ParkFeatureBuilder` | Runtime kickers, boxes and ramp zones |
| `RailGrindController` | Rail and park-box grinding with balance mechanics |
| `ErrorRecoveryManager` | Safe execution wrappers |
| `HUDController` | The in-run HUD, built at runtime from `HudLayout` |
| `GameFlowUI` | Title, pause, results and settings pages; owns the pause key |
| `UiFactory` / `UiLayoutSolver` | Build uGUI from layout data / solve the same data without Unity |
| `AudioManager` | Synthesizes clips over several frames, one-shots, loop mix, music crossfade |
| `GameAudioDirector` | Turns gameplay events into sound and picks the music |
| `SoundSynth` / `MusicRenderer` | Engine-free synthesis of every effect, loop and music track |
| `EnvironmentController` / `SkyModel` | Day/night light, fog, headlamp and snowfall / the curves behind them |
| `SkyDome` / `SkyBackdrop` | The sky's shapes and colours (gradient, sun and moon, stars, ridges) / the camera-following meshes that draw them |
| `AvalancheDirector` / `AvalancheSim` | Avalanche Mode's boulders / their rules |
| `StormDirector` / `WindModel` | Storm Mode's gusts / their rules |
| `ShaderManager` | Runtime shader property management (not in the scene yet) |

### Design Patterns
- **Singleton**: GameManager, ErrorRecoveryManager, AudioManager
- **Observer**: Events (OnStateChanged, OnDistanceChanged, OnGameOver). Anything that resets
  the world for a new run on `OnRunStarted` should do the same on `OnReturnedToMenu`, so the
  title screen shows the top of the mountain
- **State Machine**: GameState enum (MainMenu, Playing, Paused, GameOver)
- **Object Pooling**: For powerups and obstacles
- **Component**: MonoBehaviour-based composition

### Engine-Free Cores
Rules that do not need the engine live in classes with no `using UnityEngine`
(`TerrainFeatures`, `UI/Layout`, `SkyModel`, `SkyDome`, `Art/`, `AvalancheSim`, `WindModel`,
`Audio/Synth`, `GameState.cs`, `Cosmetics.cs`), with a thin MonoBehaviour applying them. That is what makes them
testable outside Unity; keep it that way when extending them.

### Code-Built Systems
The HUD, the menus, audio, the environment and the game modes are created by
`SceneInitializer.EnsureSystems` and build their own objects; nothing for them is wired
in `GameScene.unity`. One MonoBehaviour per file, named after the class (several in one
file can break player builds).

### Error Handling
- `ErrorRecoveryManager` counts every logged error and resets the run after 5 in 10 s,
  so nothing may throw or `Debug.LogError` every frame
- Use `ErrorRecoveryManager.SafeExecute()` for critical operations
- Implement `IRecoverable` interface for components that can recover from errors
- Try-catch patterns in critical systems

## Key Configuration

### Constants
All tunable game values are in `Assets/Scripts/Core/Constants.cs`:
- Physics settings (gravity, carving, momentum)
- Trick scoring and combo multipliers
- Terrain generation parameters
- Sasquatch AI behavior

### Input
Control mappings in `Assets/Input/ShredsquatchControls.inputactions`:
- Keyboard: A/D steer, W accelerate, Space jump, Q/E spin
- Xbox controller: Full gamepad support
- Generic gamepad support included

## Performance Guidelines

- Use object pooling for frequently spawned objects
- Cache GetComponent calls in Awake/Start
- Use PropertyToID for shader property access
- Avoid FindObjectOfType in gameplay code
- Target 60 FPS for WebGL builds
- Terrain chunks: load 512 m, unload 768 m, one chunk built per frame
- Planting is set per hectare in `TerrainGenerator` (`TreesPerHectare`, `RocksPerHectare`,
  scaled by the zone's density). Each tree is its own object with a collider: the forest
  zone holds about 770 trees in the loaded area and the Editor reports about 1,300 draw
  calls a frame there. Raise the numbers with that in mind

## Common Tasks

### Adding a New Trick
1. Add trick definition in `TrickController.cs`
2. Update scoring in `Constants.cs`
3. Add input mapping if needed in `.inputactions`
4. Give it a pose in `RiderPoseSolver` (`Player/RiderPose.cs`; grabs are a
   `GrabStyle` entry) and cover it in `Tests/Editor/ProceduralAnimationTests.cs`

### Adding a HUD Element or Menu Row
1. Declare the node in `HudLayout` / `MenuLayout` (ids are constants there; menu rows
   also go in the page's item list)
2. Drive it from `HUDController` / `GameFlowUI` through the `UiView` setters
3. Run `dotnet test Tools/LogicTests`: `UiLayoutTests` fails if it leaves the canvas or
   overlaps another top-level HUD element at any tested aspect ratio

### Adding a Sound
1. Add the id to `SoundId` and render it in `SoundSynth` (loops must be seamless)
2. Add its row to the table in `AudioSynthTests`
3. Play it from `GameAudioDirector` (`AudioManager.Play`, `PlayPitched`, `PlayUi`, or
   `SetLoop` for a bed)

### Animation
Characters are animated procedurally; there are no Animator controllers or clips.
`RiderAnimator` and `SasquatchAnimator` build primitive bodies at runtime (the Sasquatch's
is then dressed with the `SasquatchArt` models, parented to its bones) and pose
them from pure solvers (`RiderPoseSolver`, `SasquatchGait`) using the shared
two-bone IK and damping in `Procedural/ProceduralAnimation.cs`. Keep the solvers
free of scene access so they stay unit-testable.

### Creating a New Obstacle
1. Create prefab in `Assets/Prefabs/Obstacles/`
2. Register in `PrefabRegistry.cs`
3. Add spawn logic in `TerrainGenerator.SpawnObstacles`

### Adding or Changing a Model
Models are code, not assets. `ArtLibrary.Build(kind, variant)` returns an `ArtModel` made
with `ModelBuilder`; a prefab shows one through its `ModelArt` component.
1. Add the kind at the END of `ArtKind` (prefabs store the number) and its variant count
2. Build it in metres, origin where the prefab's origin is, inside the prefab's collider.
   Triangles face outward when the normal is `cross(b - a, c - a)`; transform calls nest
   like a hierarchy (`Translate` then `Rotate` then `Scale`, then the shape)
3. Give parts that should be recoloured or glow their own part name and finish
4. Put `ModelArt` on the prefab root with that kind; leave the placeholder renderers in
   place (they are the fallback and are hidden at runtime)
5. `ArtLibraryTests` checks every kind and variant; pin the new kind's number there

### Adding a Park Feature
1. Terrain shapes go in `TerrainFeatures.HeightOffset`: world XZ only (no chunk
   indices or RNG state), exactly zero outside a footprint that stays inside
   its cell or lane, and faces under 40°
2. Rideable solids go on layer `Ground` with root rotation pitch/yaw only and
   unit scale; parent them with `TerrainChunk.AdoptObject`, not `SpawnObject`
3. Launch volumes are trigger BoxColliders on `Ignore Raycast` with a `RampZone`
4. Grindable boxes get a `GrindSurface` and a `RailType` value appended at the
   END of the enum
5. Never tag them Tree or Rock
6. Add no `_seededRandom` draws; use `TerrainFeatures.Hash`

### Adding a New Shader
1. Create shader in `Assets/Shaders/`
2. Include `ShredsquatchCommon.hlsl` for shared utilities
3. Register in `ShaderManager.cs`

## CI/CD

GitHub Actions workflow in `.github/workflows/ci.yml`:
- Engine-free logic tests (`dotnet test Tools/LogicTests`)
- EditorConfig compliance checking
- Unity project structure validation
- Code analysis and pattern detection
- Security scanning
