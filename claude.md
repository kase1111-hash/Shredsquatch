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
│   ├── Player/        # PlayerController, physics, input, camera, rider body and outfits, CrevasseWatcher
│   │   └── Logic/     # Engine-free ice grip, crevasse warning and fall to black, chase-view slope
│   ├── Tricks/        # TrickController, RailGrindController
│   ├── Terrain/       # TerrainGenerator (+ .Props, .Runs, .Glacier partials), procedural generation
│   │   └── Logic/     # Engine-free ski runs, cliffs, glacier layout and mesh, neighbours' prop squares
│   ├── Sasquatch/     # SasquatchAI, chase mechanics
│   ├── Powerups/      # Collectibles, power-ups, spawning
│   ├── Modes/         # Avalanche and Storm: engine-free cores + directors
│   ├── Toys/          # Toy-box contracts: IShotTarget, ShotInfo, ToyEvents
│   ├── Throwing/      # ProjectileThrower: snowballs and toy pellets
│   │   └── Logic/     # Engine-free ballistics, fire timing, stun window, ThrowTuning
│   ├── Props/         # PropDirector, PropFactory, snowmen, signs, balloons, Christmas trees
│   │   └── Logic/     # Engine-free prop layout and knock-about motion
│   ├── Npc/           # NpcDirector, NpcRider: the other skiers and boarders
│   │   └── Logic/     # Engine-free archetypes, lines, spawn rules, steering, pose
│   ├── UI/            # HUDController, GameFlowUI (menus), UiFactory, WorldLabels
│   │   ├── Layout/    # Engine-free screen layouts and their solver
│   │   └── Logic/     # Engine-free world-label rules; toy hints, settings and results wording
│   ├── Audio/         # AudioManager, GameAudioDirector, ToyAudio
│   │   ├── Logic/     # Engine-free toy cues, rider and NPC voices, RiderMood
│   │   └── Synth/     # Engine-free synthesis of every sound
│   ├── Progression/   # Achievements, leaderboards, saves
│   ├── Configuration/ # PrefabRegistry, configs
│   ├── Art/           # Engine-free low-poly models (ModelBuilder, ArtLibrary, SasquatchArt, GroundScatter,
│   │                  # RiderGearArt, PropArt, NpcArt, ProjectileArt, RunLiningArt, CliffArt, CrevasseArt)
│   ├── Procedural/    # ArtMeshFactory, ModelArt, GroundDetail, ProceduralAssetFactory, mesh generation
│   ├── Rendering/     # EnvironmentController, SkyModel, SkyDome, SkyBackdrop, ShaderManager
│   └── Editor/        # Editor tools, validators
├── Shaders/           # 9 custom URP shaders and their ShredsquatchCommon.hlsl
├── Prefabs/           # Game object prefabs
├── Materials/         # Material assets
├── Scenes/            # GameScene.unity (main scene)
├── Input/             # ShredsquatchControls.inputactions (not assigned; see Input)
└── Tests/             # PlayMode and EditMode tests
    └── Editor/Logic/  # Engine-free tests, compiled by Tools/LogicTests without listing them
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
- Every file and folder under `Assets/` needs its `.meta` committed with it, a new `Logic/`
  folder included; CI lists any that are missing.

### Running Tests Without Unity
```bash
dotnet test Tools/LogicTests
```
Runs the Edit Mode tests that use no Unity types (marked "engine-free" below) on plain
.NET; CI does the same. `Tools/LogicTests/LogicTests.csproj` compiles every `Logic/` folder
under `Assets/Scripts`, all of `Art/`, `Audio/Synth/` and `UI/Layout/`, and every test in
`Assets/Tests/Editor/Logic/`; an engine-free class or test file anywhere else has to be
added to it by hand.

Key test files:
- `UiLayoutTests.cs` (Edit Mode, engine-free) - HUD, menu and world-label layouts: on-canvas, no overlap, ids the controllers use
- `UiTextTests.cs` (Edit Mode, engine-free) - How numbers are written on screen: rounding, region-independence
- `SkyModelTests.cs` (Edit Mode, engine-free) - Day/night curve: phase visibility, continuity, fog density, the sun actually lighting the slope without clipping it
- `SkyDomeTests.cs` (Edit Mode, engine-free) - The sky: fog colour at the horizon, the disc where the light comes from, stars only at night, ridges standing clear of the haze, a storm closing it all
- `ArtLibraryTests.cs` (Edit Mode, engine-free) - Every model and variant: sound triangles facing outward, sizes that match the prefab's collider, grind lines kept, pickups inside their triggers, the pinned `ArtKind` order
- `GroundScatterTests.cs` (Edit Mode, engine-free) - Ground cover: the same chunk is the same every time, everything sits on the snow, reserved ground is left bare, triangle budget per chunk
- `GameModeSimTests.cs` (Edit Mode, engine-free) - Avalanche boulders and Storm gusts: fairness, warnings, determinism
- `ProgressTests.cs` (Edit Mode, engine-free) - Bests, totals and unlocks recorded for a run
- `RunScoreTests.cs` (Edit Mode, engine-free) - Total run score and its multipliers: no-crash streak, average speed, ten coins
- `CosmeticsTests.cs` (Edit Mode, engine-free) - Sasquatch skins, board trails, rider outfits and toy colours: unlock distances, stepping through the unlocked ones, fallback for a locked or unknown choice
- `AudioSynthTests.cs` (Edit Mode, engine-free) - Every synthesized sound: level, length, clean ends, seamless loops
- `PitchLadderTests.cs` (Edit Mode, engine-free) - Coin and combo pitch steps stay in key, and match the notes the synth plays
- `TerrainStreamingTests.cs` - Chunk loading/unloading, and the mountain being rebuilt for a new run
- `ErrorRecoveryTests.cs` - Safe execution and recovery
- `MenuReturnTests.cs` - Going back to the title resets the rider to the start line without starting or re-recording a run
- `CosmeticsApplyTests.cs` - The skin and trail picked in Settings reach the Sasquatch and the board; a locked choice shows as the default
- `ThrowProjectileTests.cs` - A snowball thrown at a target in the physics scene reaches it, calls `OnShot` once and is reported once as a hit; a target moved by its transform is met where it is
- `ShotPaidTests.cs` - A landed shot reports whether the target it hit paid, whatever else paid in the same frame
- `ChaseViewTests.cs` - The chase boom pulls in before a solid trunk on Default but not for a trigger or the rider; the head and torso hide exactly while the camera is at the head, through each glide
- `HudHazardTests.cs` - A crevasse warning keeps its side of the HUD against a gust called after it, takes the side from a gust, and gives it up once it lapses
- `RiderPreviewLightingTests.cs` - At night the settings turntable is lit by its own stage, and around its draw the world's lighting is exactly as it was
- `SasquatchBreathTests.cs` - The Sasquatch's breathing fades out once the rider drops into a crevasse
- `SasquatchChaseTests.cs` - Chase AI behavior
- `PlayerTrickScoringTests.cs` - Trick and combo system
- `TerrainFeaturesTests.cs` (Edit Mode, engine-free) - Terrain feature math: spawn area, determinism, slopes, drop/chute footprints stay inside their cell/lane
- `ParkFeatureBuilderTests.cs` (Edit Mode) - Kicker/box builders, grind surface math, reservations
- `ToyEventsTests.cs` (Edit Mode) - Every listener hears a landed shot even when one before it throws, one that unsubscribed hears no more, and raising `ShotLandedAt` and `Shouted` makes no garbage
- `Logic/` (Edit Mode, engine-free) - The toy-box rules, by area: outfits (`RiderGearTests`, `VoiceOutfitTests`), throwing and target points (`Throw*Tests`, `TargetScoringTests`), props and the neighbouring chunks' prop squares (`Prop*Tests`, `NeighbourPropSquaresTests`), NPC riders (`Npc*Tests`), runs, cliffs and the glacier (`Run*Tests`, `Cliff*Tests`, `Glacier*Tests`, `Crevasse*Tests`), the chase view's slope (`ChaseSlopeTests`), voices (`Voice*Tests`), toy sounds (`AudioToyCueTests`), world labels, toy sprites and wording (`UiLabel*Tests`, `UiToy*Tests`)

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
  Core, Player, Tricks, Terrain, Sasquatch, Powerups, Modes, UI, Audio,
  Configuration, Procedural, Progression, Rendering, Art, Toys, Throwing, Props, Npc;
  a `Logic/` folder shares its parent's namespace)
- `Shredsquatch.Editor` - Editor-only tools, depends on Shredsquatch
- `Shredsquatch.Tests.PlayMode` / `Shredsquatch.Tests.Editor` - Tests

Runtime code is deliberately one assembly because the gameplay systems are
mutually dependent (GameFeedback <-> Player/Tricks/Powerups, Player <->
Tricks), which per-feature assemblies cannot express.

### Key Systems
| Class | Purpose |
|-------|---------|
| `GameManager` | Central state machine, run statistics, run recording |
| `SceneInitializer` | Wires the scene and creates the code-built systems (audio, HUD, menus, progression, environment, modes, world labels, NPC riders, props, rider preview); adds `ProjectileThrower` and `CrevasseWatcher` to the player |
| `PlayerController` | Orchestrates physics, input, jumping, crashing |
| `SnowboardPhysics` | Gravity-driven descent, carving, momentum |
| `TrickController` | Trick execution, combo tracking |
| `RiderAnimator` | Builds the rider's body, dresses it in the chosen outfit (again on `GameSettings.Changed`) and poses it every frame, aiming and throwing included (owns the board's pose); while the camera is in or right by the head (`FirstPersonCamera.CameraAtHead`), the head and torso only cast shadows |
| `RiderPoseSolver` | Pure pose math for every movement and trick (`RiderPose.cs`) |
| `RiderBody` / `RiderOutfit` | Plain classes: the rider's primitive body with a socket for each piece of gear / dresses it in a `RiderGearArt` outfit; shared by `RiderAnimator` and `RiderPreview` |
| `RiderGearArt` | Engine-free outfits, one per `RiderLook` (the same names and order as `RiderSkinType`): body colours and gear models |
| `RiderPreview` | The settings page's turntable of the chosen outfit, rendered to a texture only while the page shows it; its stage is lit by its own lamps alone at any hour, with a key light that every quality level draws |
| `FirstPersonCamera` | The rider's view: from their eyes, or the chase view behind them (the view key; kept in `GameSettings.ThirdPerson`); aiming narrows it, and in the chase view moves it over the right shoulder. The chase view leans with the slope of the line ridden (`ChaseSlope`), and its boom keeps out of the snow, trees, rocks and ramps |
| `ProjectileThrower` / `ThrowTuning` | The rider's throwing arm (snowballs, or pellets in the toy soldier's colour that keep firing while held): aim (leading the Sasquatch or an NPC rider when the view is on one), crosshair, a fixed pool of throws swept with sphere casts / its numbers |
| `IShotTarget` / `ShotInfo` / `ToyEvents` | The toy-box contracts in `Toys/`: what a thing that reacts to hits implements, what a hit carries, and the static `Shouted` and `ShotLandedAt` events |
| `SasquatchAI` | NavMesh pathfinding, rubber-band chase; a throw's hit stuns it for 1 s ("DAZED!", 500), then hits do nothing for 3 s (`Stun`, `StunWindow`, `Constants.Targets`) |
| `SasquatchAnimator` / `SasquatchGait` | Sasquatch body, run cycle, roar, lunge |
| `SasquatchArt` | Engine-free models the Sasquatch's body wears: head and face, mane, claws |
| `ModelBuilder` / `ArtLibrary` | Engine-free low-poly model building / the models for every prefab kind |
| `ArtMeshFactory` / `ModelArt` | Turn a model into shared meshes and materials / swap a prefab's placeholder shapes for its model |
| `GroundScatter` / `GroundDetail` | Where drifts, grass, pebbles and twigs go in a chunk / the objects that show them near the camera |
| `Cosmetics` | Engine-free table of Sasquatch skins, board trails, rider outfits and toy colours: names, colours, unlock distances (outfits and toy colours are free), stepping through the unlocked ones |
| `SasquatchSkinManager` | Recolours the Sasquatch's fur and eyes to the skin chosen in Settings |
| `BoardTrail` | The chosen trail: a glowing ribbon behind the board while it is on the snow (added to the rider by `SceneInitializer`) |
| `TerrainGenerator` | Infinite procedural terrain with chunk streaming |
| `TerrainFeatures` | Pure world-space terrain shape terms (rollers, chutes, drops, cliffs: 10 m from 2 km, 13 m from about 5 km) |
| `ParkFeatureBuilder` | Runtime kickers, boxes and ramp zones |
| `RunLayout` / `TerrainGenerator.Runs` | Ski runs as pure functions of world position: 32 m groomed runs (open, fenced or lit) and 10 m tree runs, in 384 m segments / the tree-run edge trees (planted after their chunk is built, by `PlantEdgeTrees`), the run lining and the cliffs' rock (solid above the lip, tagged `Rock`) |
| `GlacierLayout` / `GlacierMesh` / `CrevasseWatcher` | The glacier from 9000 m: ice fields, and crevasses on a 4 m grid / which cells of a chunk's mesh are snow, ice or a hole / the crevasse warning (it holds its side of the HUD over a gust's or a boulder's), then the fall that ends the run: the view darkens, keeps some light for the squash and goes black (`CrevasseDark`; `RunEndReason.Crevasse`; the results say "SQUASHED!", from `RunEndText`) |
| `PropDirector` / `PropLayout` | Wakes props near the rider, hides them far off and flies their hit bits / where snowmen, signs, balloons and Christmas trees stand (pure function of seed and position) |
| `PropBehaviour` / `PropFactory` | What every prop shares (an `IShotTarget` that pays once, only during a run) / builds a prop's model, colliders and behaviour from its `PropPlan` |
| `SnowmanProp` / `SignProp` / `BalloonProp` / `ChristmasTreeProp` | The props and their points (`Constants.Targets`), added to the trick score: a snowman topples ("TIMBER!", 250), a warning sign clangs ("CLANG!", 150), a trail or info sign knocks ("BONK!", 200) and a balloon pops ("POP!", 100) when shot or ridden into; a shot puts a Christmas tree's lights out ("LIGHTS OUT!", 300) |
| `NpcDirector` / `NpcSpawnRules` | Up to 4 pooled NPC skiers and boarders, all moved from the director's `Update`; their bodies are built ahead, one a frame, while no rider is due (`NpcSpawnRules.CanWarmUp`) / where, when and how fast they join and leave |
| `NpcRider` / `NpcArchetypes` | One NPC rider: carves, steers round trees, rocks and park pieces, flees the Sasquatch, cheers tricks, shouts lines, and swerves and yells when hit, with a hit sound and a puff of snow or plastic (an `IShotTarget` worth no points) / the seven characters (Neon Hot-Dogger, Powder Bro, Ski Instructor, Lodge Snob, Team Rival, Old-Timer, Ski Bunny) |
| `RailGrindController` | Rail and park-box grinding with balance mechanics |
| `ErrorRecoveryManager` | Safe execution wrappers |
| `HUDController` | The in-run HUD, built at runtime from `HudLayout` |
| `GameFlowUI` | Title, pause, results and settings pages; owns the pause key |
| `UiFactory` / `UiLayoutSolver` | Build uGUI from layout data / solve the same data without Unity |
| `WorldLabels` | Points popups over hit targets and speech bubbles over riders who shout; pooled, shown only while riding |
| `AudioManager` | Synthesizes clips over several frames, one-shots, loop mix, music crossfade |
| `GameAudioDirector` | Turns gameplay events into sound and picks the music |
| `SoundSynth` / `MusicRenderer` | Engine-free synthesis of every effect, loop and music track |
| `ToyAudio` / `ToyCue` / `ToySounds` | Plays the toy-box sounds by what happened (`Play`, `PlayAt`, `Shout`; does nothing without an `AudioManager`) / the cues / each cue's clip, level, pitch spread and reach |
| `RiderVoices` / `RiderMood` / `NpcVoices` | Each outfit's voice (clips and pitch; the toy colour tunes the soldier's) / when the rider speaks (gasp, yelp, cheer, oof, phew, the crevasse scream), one line at a time by priority, fed by `GameAudioDirector` / the NPC babble: 8 voices, then the numbers wrap |
| `EnvironmentController` / `SkyModel` | Day/night light, fog, headlamp and snowfall / the curves behind them |
| `SkyDome` / `SkyBackdrop` | The sky's shapes and colours (gradient, sun and moon, stars, ridges) / the camera-following meshes that draw them |
| `AvalancheDirector` / `AvalancheSim` | Avalanche Mode's boulders / their rules |
| `StormDirector` / `WindModel` | Storm Mode's gusts / their rules |
| `ShaderManager` | Runtime shader property management (not in the scene yet) |

### Design Patterns
- **Singleton**: GameManager, ErrorRecoveryManager, AudioManager
- **Observer**: Events (OnStateChanged, OnDistanceChanged, OnGameOver, OnTargetScored; the
  static `ToyEvents` for shouts and landed throws). Anything that resets the world for a new
  run on `OnRunStarted` should do the same on `OnReturnedToMenu`, so the title screen shows
  the top of the mountain (`ProjectileThrower`, `NpcDirector`, `PropDirector`,
  `CrevasseWatcher` and `WorldLabels` all do)
- **Static reset**: new code clears its static `Instance`, caches and events in a
  `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` method:
  with domain reload off in the editor, statics outlive the objects they point at. The older
  singletons (`GameManager`, `AudioManager`, `HUDController` and others) do not do this yet.
  A component that subscribes to a static event (`ToyEvents`, `GameSettings.Changed`)
  unsubscribes in `OnDestroy`
- **State Machine**: GameState enum (MainMenu, Playing, Paused, GameOver)
- **Object Pooling**: For powerups and obstacles, throws and their splats, NPC riders, prop
  bits and world labels
- **Component**: MonoBehaviour-based composition

### Engine-Free Cores
Rules that do not need the engine live in classes with no `using UnityEngine`
(`TerrainFeatures`, `UI/Layout`, `SkyModel`, `SkyDome`, `Art/`, `AvalancheSim`, `WindModel`,
`Audio/Synth`, `GameState.cs`, `Cosmetics.cs`, every `Logic/` folder), with a thin
MonoBehaviour applying them. That is what makes them testable outside Unity; keep it that
way when extending them.

The toy-box rules (throwing, props, NPC riders, voices, runs, cliffs and the glacier) sit in
a `Logic/` folder beside the code that applies them, in the same namespace; the outfits are
in `Cosmetics.cs` and `Art/RiderGearArt.cs`:
- `Terrain/Logic` - `RunLayout`, the cliffs (`TerrainFeatures.Cliffs.cs`), `GlacierLayout`, `GlacierMesh`, `NeighbourPropSquares`
- `Props/Logic` - `PropLayout`, `PropMotion`
- `Npc/Logic` - `NpcArchetypes`, `NpcLines`, `NpcLineGate`, `NpcSpawnRules`, `NpcSteering`, `NpcPose`, `NpcRig`
- `Throwing/Logic` - `Ballistics` (with its own `Float3`), `ThrowTrigger`, `StunWindow`, `ThrowTuning`
- `Audio/Logic` - `ToyCue`, `ToySounds`, `RiderVoices`, `NpcVoices`, `RiderMood`
- `Player/Logic` - `IceGrip`, `CrevasseAhead`, `CrevasseDark`, `ChaseSlope`
- `UI/Logic` - world-label placement, motion, slots and style; toy sprites; hint, settings and results wording

`Tools/LogicTests` compiles every file in a `Logic/` folder without listing it, so nothing
there may use the engine.

### Deterministic Placement
A chunk must come out the same however often it is rebuilt, and neighbouring chunks must agree:
- Place things from `TerrainFeatures.Hash` / `U01(seed, a, b, salt)` of the seed and a world
  cell, with salts of their own, named as constants. Taken: chute lanes 21-24, drops 31-33,
  cliffs 41-49, runs 51-59, glacier 61-69, props 71-79, NPC riders 81-89, and 0xB0 and
  0x5A17-0x5A1C
- Never draw from `_seededRandom` in new code: the trees, rocks, ramps, coins and rails share
  that one stream, so one more draw moves everything drawn after it
- A thing belongs to the chunk (or cell) its position is in, so neighbours never both build it
- `SpawnObstacles` places park features, then props (`SpawnChunkProps`), then trees, rocks,
  ramps, coins and rails, and `SpawnRunFeatures` last; ground detail, run lining and glacier
  detail follow while the chunk's reservations are still in place. `SpawnRunFeatures` settles
  where the tree-run edge trees stand, and `PlantEdgeTrees` plants them later: 16 in each frame
  that builds no chunk, or all at once in `GenerateInitialChunks`
- Props reserve their ground: each adds a chunk-local `ParkReservation` square of side
  2 × `PropLayout.ReserveRadius` to `_reservations`, so the trees, rocks, coins and rails keep
  off it; props in turn keep off the park features' reservations (`PropBlocked`)
- Each rail reserves its ground too (`ReserveRail`), and no edge tree stands within 3 m of a
  coin (`ReserveCoin`). Coins and rails come from `_seededRandom`, so what keeps off them can
  differ where a rebuilt chunk's coins and rails do. The edge trees and the run lining reach
  over the chunk's edges, so they also keep off the neighbouring chunks' prop squares
  (`NeighbourPropSquares`)

### Code-Built Systems
The HUD, the menus, audio, the environment, the game modes, the world labels, the NPC
riders, the prop director and the rider preview are created by
`SceneInitializer.EnsureSystems` and build their own objects; `ProjectileThrower` and
`CrevasseWatcher` are added to the player in `WirePlayerInstance`. Nothing for them is wired
in `GameScene.unity`. One MonoBehaviour per file, named after the class (several in one
file can break player builds); a large one is split into `partial` files
(`TerrainGenerator.Props.cs`, `.Runs.cs`, `.Glacier.cs`), and helpers that need no Unity
callbacks are plain classes (`RiderBody`, `RiderOutfit`).

### Error Handling
- `ErrorRecoveryManager` counts every logged error and resets the run after 5 in 10 s,
  so nothing may throw or `Debug.LogError` every frame
- Use `ErrorRecoveryManager.SafeExecute()` for critical operations
- Implement `IRecoverable` interface for components that can recover from errors
- Try-catch patterns in critical systems
- Optional systems (props, run lining, cliff rock, crevasse walls, NPC riders, throws) catch
  their own failure, log one `Debug.LogWarning` (warnings are not counted) and switch
  themselves off with a latch such as `_propsFailed`; the run goes on without them. An
  outfit that fails to build falls back to the classic one, which throws snowballs
  (`RiderAnimator.OutfitFailed`)

## Key Configuration

### Constants
Most tunable game values are in `Assets/Scripts/Core/Constants.cs`:
- Physics settings (gravity, carving, momentum)
- Trick scoring and combo multipliers
- Terrain generation parameters
- Sasquatch AI behavior
- Target points and the Sasquatch's stun (`Constants.Targets`)

The toy-box systems keep their numbers beside their rules: `ThrowTuning`, `NpcSpawnRules`,
`PropLayout`, `RunLayout`, `GlacierLayout`, `RiderMood`.

### Input
`PlayerInput` builds its actions in code (`CreateDefaultInputActions`). The asset
`Assets/Input/ShredsquatchControls.inputactions` is assigned nowhere and lacks the newer
actions (Throw, Aim, Crosshair, View, SpinMouse, LookStick); if it is ever assigned, its
`Gameplay` map replaces the built-in actions and any action missing from it does nothing.
- Keyboard and mouse: A/D steer, W tuck, S brake, Space jump, Q/E spin (so does the mouse,
  except while aiming), W/S flip in the air, 1-4 grab, Esc or P pause, the mouse looks around
- Throwing: F or left click throws (pellets keep firing while held), hold right click to aim,
  C toggles the crosshair, V toggles the chase view (saved in settings)
- Gamepad: left stick steers and flips, right stick looks, right/left trigger tuck/brake,
  south button jumps, bumpers spin, d-pad grabs, Start pauses; west button throws, hold north
  to aim, right stick press toggles the crosshair, Select toggles the chase view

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
- Allocate nothing per frame while riding: throws and their splats, prop bits, NPC riders and
  world labels come from fixed pools, and physics queries that return several hits use the
  `NonAlloc` calls with buffers made once
- Physics auto-sync is off, so a ray or sweep meets what moves by its transform (the
  Sasquatch, NPC riders) where the last physics step left it. A query that must hit them
  calls `Physics.SyncTransforms` first, once a frame (`ProjectileThrower.SyncPhysics`)
- Model meshes and materials come from `ArtMeshFactory` (NPC bodies from `NpcBodyCache`),
  built once and shared. What is only looked at (ground detail, run lining, crevasse walls)
  is one collider-free object per chunk; cliff rock is one object per chunk too, with a box
  collider (tagged `Rock`, on `Obstacles`) for each solid piece
- Glow comes from emissive parts (run bulbs, Christmas tree lights, crevasse wand tips), not
  `Light` components; the code adds only the headlamp and the settings preview's two lamps
- Props animate from 250 m of the rider until they are 270 m away, and are hidden past 430 m
  until they are back within 400 m (`PropDirector`); each NPC rider is one skinned renderer
  (`NpcBodyCache`)

## Common Tasks

### Adding a New Trick
1. Add trick definition in `TrickController.cs`
2. Update scoring in `Constants.cs`
3. Add input mapping if needed in `PlayerInput.CreateDefaultInputActions`
4. Give it a pose in `RiderPoseSolver` (`Player/RiderPose.cs`; grabs are a
   `GrabStyle` entry) and cover it in `Tests/Editor/ProceduralAnimationTests.cs`

### Adding a HUD Element or Menu Row
1. Declare the node in `HudLayout` / `MenuLayout` (ids are constants there; menu rows
   also go in the page's item list)
2. Drive it from `HUDController` / `GameFlowUI` through the `UiView` setters
3. Run `dotnet test Tools/LogicTests`: `UiLayoutTests` fails if it leaves the canvas or
   overlaps another top-level HUD element at any tested aspect ratio

### Adding a Sound
1. Add the id to `SoundId` (one-shots before the loops, a new loop just before `StormLoop`)
   and render it in `SoundSynth` (loops must be seamless)
2. Add its row to the table in `AudioSynthTests`
3. Play it from `GameAudioDirector` (`AudioManager.Play`, `PlayPitched`, `PlayUi`, or
   `SetLoop` for a bed)

### Animation
Characters are animated procedurally; there are no Animator controllers or clips.
`RiderAnimator` and `SasquatchAnimator` build primitive bodies at runtime (the Sasquatch's
is then dressed with the `SasquatchArt` models, parented to its bones) and pose
them from pure solvers (`RiderPoseSolver`, `SasquatchGait`) using the shared
two-bone IK and damping in `Procedural/ProceduralAnimation.cs`. NPC riders are posed by
the engine-free `NpcPose` (`Npc/Logic`), with its own two-bone IK (`NpcMath` in
`NpcRig.cs`), onto one skinned mesh per archetype (`NpcBodyCache`).
Keep the solvers free of scene access so they stay unit-testable.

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

### Adding a Shootable Target
1. Implement `IShotTarget` (`Toys/IShotTarget.cs`) on the object with the collider or on a
   parent: the thrower finds it with `GetComponentInParent`. Use a trigger collider on
   `Default`; throws pass through `Player`, `Ignore Raycast` and `UI`
2. Return true from `OnShot` only when the target reacted (it shows the hit marker), false
   when it ignores the shot (already knocked down, already popped). On true the thrower leaves
   no splat and plays no hit sound, so the target shows and sounds its own hit
3. Pay points with `GameManager.ScoreTarget(kind, points, position, label)` and count the
   object as paid only when it returns true (it returns false outside a run), so each object
   pays once (`PropBehaviour.PayOnce` does this). Pay for a shot inside `OnShot`: the hit
   marker turns gold only when the target paid while the shot landed (`ShotLanded.Paid`), and
   white when it reacted without paying. The points go into the trick score through
   the same path as every target, and `OnTargetScored` brings the popup and the score sound:
   play only the hit's own `ToyCue`, and do not also call `HUDController.ShowBonus`
4. A new kind goes at the END of `ScoreTargetKind` (`Core/GameState.cs`), with its points in
   `Constants.Targets` and a popup colour of its own in `LabelStyle.KindColor`
   (`UiLabelStyleTests`)
5. A prop derives from `PropBehaviour` (it registers with `PropDirector` and reacts only
   during a run); give its `PropKind` a place in `PropLayout`, a `ReserveRadius` no larger
   than `NeighbourPropSquares.Reach` (4 m; `NeighbourPropSquaresTests`) and a build in
   `PropFactory`

### Adding an Outfit or Toy Colour
The outfits are Classic, Toy Soldier, Spiky Merc, Snow Bunny, Lost Hiker and Neon Rad; the
toy colours (the toy soldier's plastic and pellets) are Green, Tan, Blue, Grey, Red and Black.
Outfits and toy colours are saved by number, so their enums only grow at the END.
1. Append the outfit to `RiderSkinType` (`Core/Cosmetics.cs`) and to `RiderLook`
   (`Art/RiderGearArt.cs`) under the same name (`RiderOutfit.LookOf` matches them by
   number), and add its row to `Cosmetics.RiderSkins`: free (`UnlockKm` 0), a one-line
   blurb, and only the toy soldier shoots pellets. Names in the game are original: the
   homages are in the look, never in the words
2. Build its look in `RiderGearArt.Outfit`: a colour for every `RiderSlot`, gear on the
   sockets within `TriangleBudget` (1500), and for a thrower a snowball
   (`RiderGearShow.Snowball`) on `HandRight`. A pellet shooter's rifle is `RiderGearShow.Drawn`
   gear on `Weapon`: the rider poses by the rifle it wears (`RiderOutfit.HasRifle`), while the
   thrower picks pellets by `ShootsPellets`
3. Give it a voice: a `RiderVoices.Profiles` row in outfit order (pitch, small and big
   cheer); a cheer of its own is a new `SoundId` rendered in `SoundSynth.Voices.cs` (see
   Adding a Sound). Its pitch must sit at least a semitone from every other outfit's, whatever
   the toy colour, above the toy soldier's and below the snow bunny's
4. A toy colour goes at the end of `ToyColor`, with its plastic and shade in
   `Cosmetics.ToyColors` and a pitch in `RiderVoices.ColorPitches` more than 1% from every
   other that still keeps the toy soldier a semitone from every other outfit
5. `CosmeticsTests`, `RiderGearTests` and `VoiceOutfitTests` check the order, the slots, the
   budget and the voices

### Adding an NPC Archetype
1. Append it to `NpcArchetype` (the order is the voice number and the table order), raise
   `NpcArchetypes.Count` and the count pinned in `NpcArchetypesTests`, and add its
   `NpcArchetypeInfo` row: a plain descriptive title (never a real person's or a film's
   name), skier or boarder, voice = its index, bubble colour, pace, swing and crouch
2. Add its lines to `NpcLines` in the same place: at least 2 for each mood (Chatter, Cheer,
   Angry, Scared), 8 to 12 in all, at most 40 characters each, original and family-friendly
   (`NpcLinesTests`)
3. Dress it in `NpcArt.OutfitFor` with at most `NpcArt.MaxParts` (8) surfaces (`NpcArtTests`)
4. `NpcVoices` has 8 voices; voice numbers past 7 wrap round onto them

### Adding a Toy Sound Cue
1. Append the cue to `ToyCue` (`Audio/Logic/ToyCue.cs`)
2. Add a one-shot `SoundId` of the same name before the loops, render it in `SoundSynth` (a
   case in `Render`, the recipe in `SoundSynth.Toys.cs`) and add its row to `AudioSynthTests`.
   The one cue that plays a sound of another name is `PelletShot` (`ToyGunPop`)
3. Add its `CueSound` at the same place in `ToySounds`: clip, level, pitch spread, near and
   far distance, and the gap before it may restart
4. Play it with `ToyAudio.PlayAt` where it happens, or `ToyAudio.Play` at the listener
5. `AudioToyCueTests` checks that every cue plays the one-shot named after it (`PelletShot`
   excepted) and that its level, pitch spread and reach are in range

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
